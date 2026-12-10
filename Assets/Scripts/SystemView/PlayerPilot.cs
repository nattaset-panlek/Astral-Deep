using System;
using AstralDeep.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// The player's link to whichever ship they fly. Turns input into move orders:
    /// A starts an order, the mouse sets the radius on the ship's level, a click locks it,
    /// the point then follows the pointer all round the vertical circle, and a second click sends the ship there.
    /// Tab switches the ship between flying through the point and orbiting it. W/S raise and lower the throttle.
    /// Plug into another ship with <see cref="Possess"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerPilot : MonoBehaviour
    {
        #region Constants
        private const int ElevationSteps = 1440;
        // Seen edge-on, many tilts point the same way on screen: how near the point is to the pointer then decides,
        // and between two points under the pointer the one nearer the current tilt wins.
        private const float NearPointerWeight = 0.05f;
        private const float SameSideBias = 0.000003f;
        private const float MinRadius = 1f;
        #endregion

        #region Inspector
        [SerializeField, Tooltip("Optional. Draws the order in the world while it is being placed.")]
        private MoveOrderGizmo _gizmo;
        [SerializeField, Tooltip("Optional. Screen labels for distance, angle and arrival mode.")]
        private MoveOrderHud _hud;
        [SerializeField, Min(0.01f), Tooltip("Throttle change per second while W or S is held (1 = stop to full in one second).")]
        private float _throttleRate = 0.5f;
        #endregion

        #region State
        // NonSerialized: a script recompile during Play must not bring back a half-placed order.
        [NonSerialized] private Ship _ship;
        [NonSerialized] private SystemSpace _space;
        [NonSerialized] private double3? _systemDestination;
        [NonSerialized] private MoveOrderPhase _phase;
        [NonSerialized] private Vector3 _direction;
        [NonSerialized] private float _radius;
        [NonSerialized] private float _elevation;
        // What the player chose with Tab; orders from menus change the ship's own mode only for themselves.
        [NonSerialized] private ArrivalMode _moveMode;
        #endregion

        #region Events
        /// <summary>Raised with the system-space point when the player locks a move order.</summary>
        public event Action<double3> OrderLocked;
        #endregion

        #region Properties
        public Ship Ship => _ship;
        public MoveOrderPhase Phase => _phase;
        /// <summary>System-space point of the last order, if any.</summary>
        public double3? Destination => _systemDestination;
        public bool IsOrdering => _phase != MoveOrderPhase.None;
        public float Radius => _radius;
        public float Elevation => _elevation;
        #endregion

        #region Public API
        /// <summary>Takes control of a ship, dropping any order in progress.</summary>
        public void Possess(Ship ship, SystemSpace space = null)
        {
            CancelOrder();
            if (_ship != ship || _space != space)
                _systemDestination = null;
            _ship = ship;
            _space = space;
            if (_hud != null && ship != null)
                _hud.ShowArrivalMode(ship.ArrivalMode, false);
        }

        /// <summary>Lets go of the current ship.</summary>
        public void Release()
        {
            CancelOrder();
            _ship = null;
            _space = null;
            _systemDestination = null;
        }

        /// <summary>Applies one frame of input.</summary>
        public void Tick(in PlayerPilotCommand command, float deltaTime)
        {
            if (_ship == null)
            {
                CancelOrder();
                return;
            }

            if (command.IsToggleArrivalPressed)
                ToggleArrivalMode();

            if (command.Throttle != 0f)
                _ship.Throttle += command.Throttle * _throttleRate * deltaTime;
            if (_hud != null)
                _hud.ShowSpeed(_ship.CurrentSpeed, _ship.TargetSpeed, _ship.TopSpeed, command.Throttle != 0f || _ship.IsCruiseOn);

            if (command.IsCancelPressed)
            {
                CancelOrder();
                return;
            }

            Vector3 origin = _ship.transform.position;
            switch (_phase)
            {
                case MoveOrderPhase.None:
                    if (command.IsOrderPressed)
                        BeginOrder();
                    break;

                case MoveOrderPhase.Radius:
                    UpdateRadius(origin, command.PointerRay);
                    if (command.IsConfirmPressed)
                        _phase = MoveOrderPhase.Height;
                    break;

                case MoveOrderPhase.Height:
                    // A ray starting at the ship means there is no pointer to follow.
                    if (command.PointerRay.origin != origin)
                        _elevation = ElevationAt(command.PointerRay, origin, _direction, _radius, _elevation);
                    if (command.IsConfirmPressed)
                    {
                        _ship.ArrivalMode = _moveMode;
                        _hud?.ShowArrivalMode(_moveMode, false);
                        MoveLocal(GetOrderPoint(origin, _direction, _radius, _elevation));
                        if (_systemDestination.HasValue)
                            OrderLocked?.Invoke(_systemDestination.Value);
                        CancelOrder();
                        return;
                    }
                    break;
            }

            DrawOrder(origin);
        }

        /// <summary>Redraws an order being placed. Call after the ship and camera have moved, or it trails a fast ship.</summary>
        public void RefreshOrder()
        {
            if (_ship != null && IsOrdering)
                DrawOrder(_ship.transform.position);
        }

        /// <summary>Issues an approach order to a context target, stopping short of its centre.</summary>
        public void Approach(Vector3 target)
        {
            if (_ship == null)
                return;

            CancelOrder();
            Vector3 fromShip = target - _ship.transform.position;
            float radius = Mathf.Max(0, fromShip.magnitude - 15);
            _ship.ArrivalMode = ArrivalMode.FlyThrough;
            MoveLocal(_ship.transform.position + fromShip.normalized * radius, stopOnArrival: true);
        }

        /// <summary>Orders normal-speed flight to a position in the system.</summary>
        public void NavigateTo(double3 destination, bool orbit, float orbitRadius)
        {
            CancelOrder();
            _systemDestination = destination;
            _ship.ArrivalMode = orbit ? ArrivalMode.Orbit : ArrivalMode.FlyThrough;
            _ship.Move(_space.ToLocal(destination), stopOnArrival: !orbit, orbitRadius: orbitRadius);
            OpenThrottle();
            _hud?.ShowArrivalMode(_ship.ArrivalMode, orbit);
        }

        /// <summary>Remaps outstanding astronomical destinations after an origin shift.</summary>
        public void OnOriginShift()
        {
            if (_ship.HasDestination && _systemDestination.HasValue)
                _ship.ReprojectDestination(_space.ToLocal(_systemDestination.Value));
        }

        /// <summary>Clears an unfinished order from the HUD.</summary>
        public void CancelPlacement() => CancelOrder();

        /// <summary>The point at a radius from origin, along a level direction tilted up or down by elevation degrees.</summary>
        public static Vector3 GetOrderPoint(Vector3 origin, Vector3 levelDirection, float radius, float elevation)
        {
            float tilt = elevation * Mathf.Deg2Rad;
            return origin + (levelDirection * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt)) * radius;
        }

        /// <summary>The tilt, -180..180, whose line from origin points at the pointer on screen. current breaks ties.</summary>
        public static float ElevationAt(Ray pointer, Vector3 origin, Vector3 levelDirection, float radius, float current)
        {
            float best = current;
            Vector3 toOrigin = origin - pointer.origin;
            // The plane through the camera, origin and pointer: its normal is the pointer's screen direction from origin.
            Vector3 pointerSide = Vector3.Cross(toOrigin, pointer.direction).normalized;
            float bestMiss = float.MaxValue;
            for (int i = 1; i <= ElevationSteps; i++)
            {
                float elevation = i * (360f / ElevationSteps) - 180f;
                Vector3 toPoint = GetOrderPoint(origin, levelDirection, radius, elevation) - pointer.origin;
                // Chord between unit vectors, not Vector3.Angle: acos is too coarse for small angles.
                float miss = (Vector3.Cross(toOrigin, toPoint).normalized - pointerSide).magnitude +
                    NearPointerWeight * (toPoint.normalized - pointer.direction).magnitude +
                    SameSideBias * Mathf.Abs(Mathf.DeltaAngle(current, elevation));
                if (miss >= bestMiss)
                    continue;
                best = elevation;
                bestMiss = miss;
            }
            return best;
        }
        #endregion

        #region Private Methods
        private void MoveLocal(Vector3 destination, bool stopOnArrival = false)
        {
            _systemDestination = _space?.ToSystem(destination);
            _ship.Move(destination, stopOnArrival);
            OpenThrottle();
        }

        // Arriving, docking, a warp or Stop leaves the throttle at zero; an order to go somewhere must move the ship.
        private void OpenThrottle()
        {
            if (_ship.Throttle <= 0f)
                _ship.Throttle = 1f;
        }

        private void BeginOrder()
        {
            _phase = MoveOrderPhase.Radius;
            _direction = LevelForward(_ship.transform.forward, _direction);
            _radius = _ship.Stats.MaxOrderRadius * 0.5f;
            _elevation = 0f;
        }

        private void ToggleArrivalMode()
        {
            _moveMode = _ship.ArrivalMode == ArrivalMode.Orbit ? ArrivalMode.FlyThrough : ArrivalMode.Orbit;
            _ship.ArrivalMode = _moveMode;
            if (_hud != null)
                _hud.ShowArrivalMode(_ship.ArrivalMode, true);
        }

        private void UpdateRadius(Vector3 origin, Ray pointerRay)
        {
            var plane = new Plane(Vector3.up, origin);
            // Edge-on or pointing away: keep the last radius.
            if (!plane.Raycast(pointerRay, out float enter))
                return;

            Vector3 offset = pointerRay.GetPoint(enter) - origin;
            offset.y = 0f;
            if (offset.sqrMagnitude > 0.0001f)
                _direction = offset.normalized;
            float radius = new Vector2(offset.x, offset.z).magnitude;
            if (float.IsFinite(radius))
                _radius = Mathf.Max(radius, MinRadius);
        }

        private void DrawOrder(Vector3 origin)
        {
            if (!IsOrdering)
            {
                HideOrder();
                return;
            }

            bool isHeightPhase = _phase == MoveOrderPhase.Height;
            Vector3 target = GetOrderPoint(origin, _direction, _radius, _elevation);
            if (_gizmo != null)
                _gizmo.Show(origin, _radius, _direction, target, isHeightPhase);
            if (_hud != null)
                _hud.ShowOrder(target, _radius, false, _elevation, isHeightPhase);
        }

        private void CancelOrder()
        {
            _phase = MoveOrderPhase.None;
            HideOrder();
        }

        private void HideOrder()
        {
            if (_gizmo != null)
                _gizmo.Hide();
            if (_hud != null)
                _hud.HideOrder();
        }

        private static Vector3 LevelForward(Vector3 forward, Vector3 fallback)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f)
                return forward.normalized;
            return fallback.sqrMagnitude > 0.0001f ? fallback : Vector3.forward;
        }
        #endregion
    }
}
