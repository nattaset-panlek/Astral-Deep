using System;
using System.Linq;
using AstralDeep.Core;
using AstralDeep.UI;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>Docking at a station and leaving it. While busy with a station the ship takes no flight orders.</summary>
    public sealed partial class SystemViewMode
    {
        #region Constants
        /// <summary>Metres from a station's outer sphere that docking is offered.</summary>
        public const double DockRange = 5000d;
        #endregion

        #region Inspector
        [Header("Docking")]
        [SerializeField, Tooltip("The docked station page, under Content.")]
        private StationScreen _stationScreen;
        #endregion

        #region State
        private enum DockPhase { None, Docking, Docked, Undocking }

        [NonSerialized] private DockPhase _dockPhase;
        // The key, not the object: previewing another system rebuilds the targets.
        [NonSerialized] private string _dockKey;
        [NonSerialized] private int _dockBay;
        [NonSerialized] private DockingRun _dockRun;
        #endregion

        #region Properties
        public bool IsDocked => _dockPhase == DockPhase.Docked;
        private bool IsDockBusy => _dockPhase != DockPhase.None;
        private Station DockStation => _targets.OfType<Station>().FirstOrDefault(station => station.Key == _dockKey);
        #endregion

        #region Public API
        /// <summary>Starts the autopilot into the best free bay of a station in range. False: nothing to do.</summary>
        public bool TryDock()
        {
            Station station = StationInRange();
            if (!_isActive || _isPreview || IsDockBusy || station == null)
                return false;

            int bay = StationDocking.Pick(station.Bays, _shipData.DockSize, station.OccupiedBays);
            if (bay < 0)
            {
                ShowMessage(_refusal = $"No free bay at {station.Name}");
                return false;
            }

            CancelWarp();
            EndOrbitOrder();
            _commandMenu.Hide();
            _pilot.CancelPlacement();
            _dockKey = station.Key;
            _dockBay = bay;
            _dockPhase = DockPhase.Docking;
            float speed = _ship.CurrentSpeed;
            HoldShip();
            Vector3 from = FromStation(station);
            _dockRun = new DockingRun(from, _ship.transform.rotation,
                DockingRun.RouteTo(station.Hull, from, station.Bays[bay], RestPoint(station.Bays[bay])), station.Bays[bay].Pose.rotation,
                speed, UnityEngine.Random.Range(0, int.MaxValue));
            return true;
        }

        public void Undock()
        {
            Station station = DockStation;
            if (_dockPhase != DockPhase.Docked || station == null)
                return;

            DockBay bay = station.Bays[_dockBay];
            _dockPhase = DockPhase.Undocking;
            _manager.Session.Player.Route.CurrentStationKey = null;
            _ui.Close<InventoryWindow>();
            ShowStationScreen();
            _dockRun = new DockingRun(FromStation(station), _ship.transform.rotation,
                DockingRun.RouteOut(station.Hull, bay, RestPoint(bay)), _ship.transform.rotation,
                seed: UnityEngine.Random.Range(0, int.MaxValue), isLanding: false);
        }
        #endregion

        #region Private Methods
        private void TickDocking(bool isCancelPressed)
        {
            Station station = DockStation;
            if (station == null)
            {
                ReleaseShip();
                return;
            }

            if (_dockPhase == DockPhase.Docked)
            {
                if (isCancelPressed)
                    OpenGameMenu();
                else if (_input.Interact.WasPressedThisFrame())
                    Undock();
                return;
            }

            if (isCancelPressed && _dockPhase == DockPhase.Docking)
            {
                ReleaseShip();
                ShowMessage("Docking cancelled");
                return;
            }

            _dockRun.Tick(Time.deltaTime);
            _ship.DrivenPower = _dockRun.Power;
            _ship.transform.SetPositionAndRotation(
                _space.ToLocal(station.Position + new double3(_dockRun.Position.x, _dockRun.Position.y, _dockRun.Position.z)), _dockRun.Rotation);
            if (!_dockRun.IsDone)
                return;

            if (_dockPhase == DockPhase.Docking)
                SetDocked(station);
            else
                ReleaseShip();
        }

        private void SetDocked(Station station)
        {
            _dockPhase = DockPhase.Docked;
            _ship.DrivenPower = 0f;
            _manager.Session.Player.Route.CurrentStationKey = station.Key;
            ShowStationScreen();
            // An inventory opened in flight gains the station's storage.
            if (_ui.IsOpen<InventoryWindow>())
                _ui.Open<InventoryWindow>(DockedInventory(), this);
        }

        private void HoldShip()
        {
            _ship.Halt();
            _ship.SpeedLimit = float.PositiveInfinity;
            _ship.SteerOverride = null;
            _ship.DrivenPower = 0f;
            // The autopilot places it; its own Update must not.
            _ship.enabled = false;
        }

        private void ReleaseShip()
        {
            _dockPhase = DockPhase.None;
            _ship.enabled = true;
            _ship.DrivenPower = 1f;
            _ship.Halt();
            _ship.Resume(Mathf.Min(_dockRun?.ForwardSpeed ?? 0f, _ship.Stats.MaxSpeed));
            _dockRun = null;
            _manager.Session.Player.Route.CurrentStationKey = null;
            ShowStationScreen();
        }

        /// <summary>A pilot who saved while docked starts in a bay of that station again.</summary>
        private void RestoreDock()
        {
            _dockPhase = DockPhase.None;
            _dockKey = _manager.Session.Player.Route.CurrentStationKey;
            Station station = DockStation;
            int bay = station == null ? -1 : StationDocking.Pick(station.Bays, _shipData.DockSize, station.OccupiedBays);
            if (bay < 0)
                return;

            _dockBay = bay;
            HoldShip();
            Vector3 rest = RestPoint(station.Bays[bay]);
            _space.Origin = station.Position + new double3(rest.x, rest.y, rest.z);
            _ship.transform.SetPositionAndRotation(Vector3.zero, station.Bays[bay].Pose.rotation);
            _dockPhase = DockPhase.Docked;
        }

        private void ShowStationScreen()
        {
            Station station = DockStation;
            if (_dockPhase == DockPhase.Docked && !_isPreview && station != null)
                _stationScreen.Show(station.Name, station.Key, station.Technology, GameData.Player, Undock);
            else
                _stationScreen.Hide();
        }

        private void ToggleInventory() => _ui.Toggle<InventoryWindow>(DockedInventory(), this);

        private InventoryData DockedInventory()
        {
            Station station = IsDocked ? DockStation : null;
            return new InventoryData(GameData.Player, station?.Name, station?.Key);
        }

        private Vector3 FromStation(Station station)
        {
            double3 from = _space.ToSystem(_ship.transform.position) - station.Position;
            return new Vector3((float)from.x, (float)from.y, (float)from.z);
        }

        // The ship's pivot is its middle; lift it so the belly rests on the dock.
        private Vector3 RestPoint(DockBay bay) => bay.Pose.position + bay.Pose.rotation * Vector3.up * Mathf.Max(0f, -_shipMesh.bounds.min.y);

        private Station StationInRange()
        {
            double3 ship = _space.ToSystem(_ship.transform.position);
            return _targets.OfType<Station>().Where(station => math.distance(ship, station.Position) - station.Radius <= DockRange)
                .OrderBy(station => math.distance(ship, station.Position)).FirstOrDefault();
        }

        private FlightStatus? DescribeDockOffer()
        {
            if (_contextHud.IsPreviewActive || _warp.IsActive)
                return null;
            Station station = StationInRange();
            return station == null ? (FlightStatus?)null : new FlightStatus(station.Name) { Primary = (KeyName("Interact"), "Dock") };
        }

        private FlightStatus? DescribeDocking() => _dockPhase switch
        {
            DockPhase.Docking => new FlightStatus(DockStation?.Name) { Verb = "Docking", Primary = ("Esc", "Cancel") },
            DockPhase.Undocking => new FlightStatus(DockStation?.Name) { Verb = "Undocking" },
            _ => null,
        };
        #endregion
    }
}
