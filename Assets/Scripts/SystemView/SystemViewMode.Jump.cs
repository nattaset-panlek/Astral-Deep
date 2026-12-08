using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.UI;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Jumping to the next system of the route (J): the Lacuna Drive warps to the jump point when it is far,
    /// opens the rift there and, when the clip closes it, puts the ship in the other system, where a second rift lets it out.
    /// While a rift is open no order is read; the camera can still be turned and zoomed.
    /// </summary>
    public sealed partial class SystemViewMode
    {
        #region Constants
        /// <summary>This close to the jump point the rift opens straight ahead, with no turn or warp; metres.</summary>
        private const double JumpReach = 1_000d;
        private const float JumpViewDistance = 65f;
        private const float JumpViewPitch = 14f;
        /// <summary>Degrees the camera starts off the ship's heading, so the ship does not hide the hole.</summary>
        private const float JumpViewTurn = 35f;
        /// <summary>Past 90 degrees, so the ship coming out is nearer the camera than the hole and not drawn behind it.</summary>
        private const float ArrivalViewTurn = 115f;
        private const float ArrivalViewDistance = 90f;
        #endregion

        #region Inspector
        [Header("Jump")]
        [SerializeField, Tooltip("The black hole; its clip carries the ship in and says when the jump is over.")]
        private JumpRift _jumpRiftPrefab;
        #endregion

        #region State
        [System.NonSerialized] private JumpPoint _jumpPoint;
        [System.NonSerialized] private bool _isJumpPending;
        [System.NonSerialized] private JumpRift _rift;
        [System.NonSerialized] private int _jumpTo;
        [System.NonSerialized] private bool _isArriving;
        [System.NonSerialized] private int _arrivedFrom = ModeContext.NoGalaxy;
        [System.NonSerialized] private Vector3 _jumpPivot;
        [System.NonSerialized] private (double3 position, Quaternion rotation, float distance, float pitch) _beforeJump;
        #endregion

        #region Properties
        private bool IsJumpPointSelected => _isTracking && !_lockedPoint.HasValue && _jumpPoint != null
            && _targetIndex < _targets.Count && _targets[_targetIndex] == _jumpPoint;
        #endregion

        #region Private Methods
        /// <summary>Keeps one jump point in the targets: the next hop of the route, seen from the ship's own system.</summary>
        private void RefreshJumpPoint()
        {
            _targets.Remove(_jumpPoint);
            if (_isPreview)
                return;

            int next = _manager.Session.Navigation.NextHop;
            JumpPoint point = null;
            if (next >= 0)
            {
                GalaxyData toward = _manager.Database.Get(next);
                point = new JumpPoint($"Jump to {toward.Name}", JumpPoint.Place(_manager.Database.Get(_shownGalaxy), toward, _boundaryRadius));
            }
            if (_isJumpPending && (point == null || !point.Position.Equals(_jumpPoint.Position)))
            {
                CancelWarp();
                ShowMessage("Jump cancelled: destination changed");
            }
            _jumpPoint = point;
            if (point != null)
                _targets.Add(point);
        }

        private void TryJump()
        {
            if (_warp.IsActive)
            {
                if (!_isJumpPending)
                    Refuse("Already warping");
                return;
            }
            if (_jumpPoint == null)
            {
                Refuse("Set a destination on the map first");
                return;
            }
            if (!CanStillJump())
                return;

            _pilot.CancelPlacement();
            EndOrbitOrder();
            _commandMenu.Hide();
            _ship.StopCruise();
            SelectTarget(_targets.IndexOf(_jumpPoint));
            if (math.distance(_space.ToSystem(_ship.transform.position), _jumpPoint.Position) <= JumpReach)
            {
                BeginJump();
                return;
            }
            _isJumpPending = _warp.TryBegin(_ship, _jumpPoint.Position, _jumpPoint.Name, _jumpPoint.LandingRadius, out _refusal, 0d);
            _warpTarget = _isJumpPending ? _jumpPoint : null;
            _warpMessage = _refusal;
            _showStatusUntil = Time.unscaledTime + 2f;
        }

        /// <summary>The ship may be heavier, or another one, than when the route was set: plans again, or says why not.</summary>
        private bool CanStillJump()
        {
            NavCommands navigation = _manager.Session.Navigation;
            if (navigation.CanJump)
                return true;

            if (navigation.NextHop >= 0 && navigation.SetDestination(navigation.Destination))
            {
                RefreshJumpPoint();
                return true;
            }
            Refuse("Next system is out of jump range");
            return false;
        }

        private void BeginJump()
        {
            _isJumpPending = false;
            if (!CanStillJump())
                return;

            _pilot.CancelPlacement();
            EndOrbitOrder();
            _commandMenu.Hide();
            _contextHud.ClearPreview();
            _ship.Halt();
            // The clip moves the ship from here on.
            _ship.enabled = false;
            _jumpTo = _manager.Session.Navigation.NextHop;

            Transform ship = _ship.transform;
            float distance = _freeFocus.HasValue ? _followDistance : _camera.TargetDistance;
            _beforeJump = (_space.ToSystem(ship.position), ship.rotation, distance, _camera.Pitch);
            if (_freeFocus.HasValue)
                SetFocus(null);
            _targets.Remove(_jumpPoint);
            _targetIndex = 0;
            _isTracking = false;
            _lockedPoint = null;
            _warpMessage = null;

            _jumpPivot = ship.position + ship.forward * 10f;
            GlidePivot(ship.position, _jumpPivot);
            _camera.GlideTo(JumpViewDistance, JumpViewPitch);
            _camera.TurnTo(ship.eulerAngles.y - JumpViewTurn);
            OpenRift(1f, false);
        }

        // Both clips are authored with the ship 18 units from the hole: ahead of it going in, behind it coming out.
        private void OpenRift(float side, bool isArriving)
        {
            Transform ship = _ship.transform;
            float reach = side * 18f * _jumpRiftPrefab.transform.localScale.x;
            _rift = Instantiate(_jumpRiftPrefab, ship.position + ship.forward * reach, ship.rotation, _content.transform);
            _isArriving = isArriving;
            _rift.Play(ship, isArriving);
        }

        private void FinishJump()
        {
            int from = _shownGalaxy;
            EndRift();
            _arrivedFrom = from;
            _homeView = null;
            _turnBackPoint = null;
            _heldAt = null;
            _warpTarget = null;
            _isReturning = false;
            // Enters this mode again, for the other system.
            _manager.CompleteJump(_jumpTo);
        }

        private void FinishArrival()
        {
            EndRift();
            GlidePivot(_jumpPivot, _ship.transform.position);
            _camera.GlideTo(_beforeJump.distance, _beforeJump.pitch);
            ShowMessage($"Arrived at {_manager.Database.Get(_shownGalaxy).Name}");
        }

        // The camera looks at the new pivot from now on; the offset left over eases away, so the view does not pop.
        private void GlidePivot(Vector3 from, Vector3 to)
        {
            Vector3 offset = from - to;
            _focusOffset += new double3(offset.x, offset.y, offset.z);
        }

        /// <summary>Closes the rift and gives the ship its own pose and movement back.</summary>
        private void EndRift()
        {
            // Switching it off puts the ship back where the clip took it from.
            _rift.gameObject.SetActive(false);
            Destroy(_rift.gameObject);
            _rift = null;
            _ship.enabled = true;
            _ship.Halt();
        }

        /// <summary>Puts the ship at the far end of the lane it came by, facing the star, and lets it out of a rift.</summary>
        private void PlaceArrival()
        {
            double3 position = JumpPoint.Place(_manager.Database.Get(_shownGalaxy), _manager.Database.Get(_arrivedFrom), _boundaryRadius);
            _arrivedFrom = ModeContext.NoGalaxy;
            _space.Origin = position;
            var facing = Quaternion.LookRotation(new Vector3((float)-position.x, (float)-position.y, (float)-position.z), Vector3.up);
            _ship.transform.SetPositionAndRotation(Vector3.zero, facing);
            _ship.Halt();
            _targetIndex = 0;
            // A save made while the ship is still coming out puts it here, not where the clip has it.
            _beforeJump.position = position;
            _beforeJump.rotation = facing;
            _ship.enabled = false;
            OpenRift(-1f, true);
            _jumpPivot = _ship.transform.position - _ship.transform.forward * 20f;
            _camera.JumpTo(ArrivalViewDistance, JumpViewPitch, facing.eulerAngles.y - ArrivalViewTurn);
        }

        /// <summary>Leaves any warp, and with it a jump that was waiting for it. False when there was none.</summary>
        private bool CancelWarp()
        {
            _isJumpPending = false;
            return _warp.Cancel();
        }

        private void Refuse(string reason) => ShowMessage(_refusal = reason);

        private FlightStatus DescribeJumpPoint() => new FlightStatus(_jumpPoint.Name)
        {
            Primary = (KeyName("Jump"), "Jump"), Secondary = (KeyName("Warp"), "Warp"),
        };
        #endregion
    }
}
