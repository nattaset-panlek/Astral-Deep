using UnityEngine;

namespace AstralDeep.Ships
{
    /// <summary>
    /// Base class of every ship. A ship flies forward at the speed its <see cref="Throttle"/> sets and, when given a destination, turns toward it.
    /// On arrival it either flies on or orbits the point, depending on <see cref="ArrivalMode"/>.
    /// Cruise is the gear between normal flight and warp: it charges, then flies far faster but turns slowly,
    /// only speeds up when facing the destination, and ends by itself on reaching it.
    /// It knows nothing about input or who flies it: a pilot (player or AI) calls <see cref="Move"/>.
    /// </summary>
    public abstract class Ship : MonoBehaviour
    {
        #region Constants
        /// <summary>A destination closer than this counts as reached.</summary>
        public const float ArriveDistance = 1f;

        // Slightly under 1 so a point the ship is already curving onto is not dropped by rounding.
        private const float UnreachableTolerance = 0.95f;
        // An orbit tighter than the turn circle cannot be flown at constant speed.
        private const float OrbitTurnMargin = 1.2f;
        // Turning onto a point also loses some way while the turn gathers speed.
        private const float TurnStartMargin = 1.5f;
        // How hard the orbit pulls back onto its circle; higher snaps faster but wobbles.
        private const float OrbitCorrection = 2f;
        private const float OrbitCorrectionTurns = 5f;
        private const float OrbitPrecision = 1e-4f;
        // Degrees off the destination at which cruise holds normal speed until the ship has turned.
        private const float CruiseAlignAngle = 5f;
        // Part of the turn acceleration spent braking a turn, so it settles without swinging past.
        private const float TurnBraking = 0.7f;
        // This close to where it stops, a ship keeps the attitude it came in with.
        private const float HoldAttitudeDistance = 3f;
        #endregion

        #region Inspector
        [SerializeField] private ShipStats _stats = new ShipStats();
        #endregion

        #region State
        private float _throttle = 1f;
        // NaN until the first tick, so a new ship starts at its throttle's speed instead of from a standstill.
        private float _currentSpeed = float.NaN;
        private ArrivalMode _arrivalMode;
        private Vector3 _destination;
        private bool _stopOnArrival;
        private float _orderOrbitRadius;
        private bool _hasDestination;
        private bool _isOrbiting;
        private float _orbitDirection = 1f;
        private bool _isCruiseOn;
        private float _cruiseCharge;
        // World axis times degrees per second.
        private Vector3 _turn;
        #endregion

        #region Properties
        public ShipStats Stats => _stats;
        public Vector3 Destination => _destination;
        public bool HasDestination => _hasDestination;
        public bool IsOrbiting => _isOrbiting;

        /// <summary>0 (stop) .. 1 (max speed). The ship accelerates or slows toward it at its Acceleration.</summary>
        public float Throttle
        {
            get => _throttle;
            set => _throttle = Mathf.Clamp01(value);
        }

        /// <summary>Ceiling on the speed whatever the throttle and orders say, in metres per second. Whoever flies near obstacles sets it.</summary>
        public float SpeedLimit { get; set; } = float.PositiveInfinity;

        /// <summary>How hard the engines burn, 0 to 1, while something else flies the ship. A warp burns at full.</summary>
        public float DrivenPower { get; set; } = 1f;

        /// <summary>A direction to turn to instead of following orders, to keep clear of something or line up for a warp.</summary>
        public Vector3? SteerOverride { get; set; }

        /// <summary>The speed the throttle asks for, in metres per second.</summary>
        public float TargetSpeed => _throttle * TopSpeed;

        /// <summary>Full-throttle speed in the current gear, in metres per second.</summary>
        public float TopSpeed => IsCruising ? _stats.CruiseSpeed : _stats.MaxSpeed;

        /// <summary>Cruise is charging or running.</summary>
        public bool IsCruiseOn => _isCruiseOn;

        /// <summary>Cruise has charged and is driving the ship.</summary>
        public bool IsCruising => _isCruiseOn && _cruiseCharge >= _stats.CruiseChargeTime;

        /// <summary>0 to 1 while cruise charges, otherwise -1.</summary>
        public float CruiseCharge => _isCruiseOn && !IsCruising ? _cruiseCharge / _stats.CruiseChargeTime : -1f;

        /// <summary>Cruise hands over to normal flight this far out: twice the normal braking distance, so there is room to line up and stop.</summary>
        public float CruiseEndDistance => _stats.MaxSpeed * _stats.MaxSpeed / _stats.Acceleration;

        /// <summary>Speed right now, in metres per second.</summary>
        public float CurrentSpeed => float.IsNaN(_currentSpeed) ? TargetSpeed : _currentSpeed;

        /// <summary>Radius of the tightest circle the ship can fly at its current speed.</summary>
        public float TurnRadius => CurrentSpeed / (TurnRate * Mathf.Deg2Rad);

        /// <summary>Distance actually kept when orbiting: the stat, raised to fit the turn radius. Orbits are flown at normal speed, never in cruise.</summary>
        public float OrbitRadius => Mathf.Max(_orderOrbitRadius > 0f ? _orderOrbitRadius : _stats.OrbitRadius,
            NormalTurnRadius * OrbitTurnMargin);

        /// <summary>The closest orbit the ship can hold at full normal speed. A tighter one slows it down.</summary>
        public float MinOrbitRadius => _stats.MaxSpeed / (_stats.TurnRate * Mathf.Deg2Rad) * OrbitTurnMargin;

        /// <summary>Turn radius out of cruise: at the current speed, up to the normal top speed.</summary>
        public float NormalTurnRadius => Mathf.Min(CurrentSpeed, _stats.MaxSpeed) / (_stats.TurnRate * Mathf.Deg2Rad);

        /// <summary>What to do on reaching the destination. Switching to FlyThrough while orbiting flies straight on.</summary>
        public ArrivalMode ArrivalMode
        {
            get => _arrivalMode;
            set
            {
                _arrivalMode = value;
                if (value == ArrivalMode.FlyThrough && _isOrbiting)
                    ClearDestination();
            }
        }

        private bool IsFasterThanNormal => CurrentSpeed > _stats.MaxSpeed;
        private float TurnRate => IsFasterThanNormal ? _stats.CruiseTurnRate : _stats.TurnRate;

        /// <summary>Metres left to the destination, or to the circle when the order is to orbit it.</summary>
        private float DistanceLeft => Vector3.Distance(Goal, transform.position);

        /// <summary>The point to steer at: the destination, or the nearest point of the circle around it.</summary>
        // shortcut: the straight line from high above a planet to its level circle can cut through it; needs a curved path if that matters.
        private Vector3 Goal => _arrivalMode == ArrivalMode.Orbit ? _destination + LevelOutward() * OrbitRadius : _destination;
        #endregion

        #region Unity Lifecycle
        private void Update()
        {
            Tick(Time.deltaTime);
        }
        #endregion

        #region Public API
        /// <summary>Sets the stats of a ship built at run time, before its first tick.</summary>
        public void Configure(ShipStats stats) => _stats = stats ?? throw new System.ArgumentNullException(nameof(stats));

        /// <summary>Flies to a world point; what happens there depends on <see cref="ArrivalMode"/>.</summary>
        public void Move(Vector3 destination, bool stopOnArrival = false, float orbitRadius = 0f)
        {
            _destination = destination;
            _hasDestination = true;
            _isOrbiting = false;
            _stopOnArrival = stopOnArrival;
            _orderOrbitRadius = orbitRadius;
        }

        /// <summary>Refreshes a destination's local position after the coordinate origin moves.</summary>
        public void ReprojectDestination(Vector3 destination) => _destination = destination;

        /// <summary>Drops the current destination or orbit and keeps flying straight.</summary>
        public void ClearDestination()
        {
            _hasDestination = false;
            _isOrbiting = false;
            _stopOnArrival = false;
            _orderOrbitRadius = 0f;
        }

        /// <summary>
        /// Starts charging cruise at full throttle, leaving any orbit. False if already on, or if the destination is too close for it.
        /// </summary>
        public bool StartCruise()
        {
            if (_isCruiseOn || _hasDestination && !_isOrbiting && DistanceLeft <= CruiseEndDistance)
                return false;

            if (_isOrbiting)
                ClearDestination();
            _isCruiseOn = true;
            _cruiseCharge = 0f;
            _throttle = 1f;
            return true;
        }

        /// <summary>Ends cruise. The ship keeps its destination and brakes to normal speed at its CruiseAcceleration.</summary>
        public void StopCruise() => _isCruiseOn = false;

        /// <summary>Closes the throttle and drops all orders; the ship slows to a stop at its own acceleration.</summary>
        public void Stop()
        {
            StopCruise();
            _throttle = 0f;
            ClearDestination();
        }

        /// <summary>Stops dead, for a ship that has arrived or is about to be moved by something else.</summary>
        public void Halt()
        {
            Stop();
            _currentSpeed = 0f;
            _turn = Vector3.zero;
        }

        /// <summary>Takes over at a speed after something else moved the ship; from there it eases to its throttle's.</summary>
        public void Resume(float speed) => _currentSpeed = speed;

        /// <summary>Moves the ship and its destination by the same offset, for a floating-origin shift. Nothing changes relative to the ship.</summary>
        public void ShiftOrigin(Vector3 offset)
        {
            transform.position += offset;
            _destination += offset;
        }

        /// <summary>Advances the ship by one step. Called by Update; public so tests can drive it.</summary>
        public virtual void Tick(float deltaTime)
        {
            // Read the starting speed before the gear changes, so a new ship starts at its normal speed.
            _currentSpeed = CurrentSpeed;
            if (_isCruiseOn)
                TickCruise(deltaTime);

            float speedGoal = TargetSpeed;
            if (IsCruising && _hasDestination)
                speedGoal = Mathf.Min(speedGoal, CruiseSpeedLimit());
            else if (_hasDestination && _stopOnArrival)
            {
                Vector3 toTarget = _destination - transform.position;
                float brakingSpeed = Mathf.Sqrt(2f * _stats.Acceleration * Mathf.Max(0f, toTarget.magnitude - ArriveDistance * 0.5f));
                speedGoal = Mathf.Min(speedGoal, brakingSpeed, TurnSpeedLimit());
            }
            else if (_hasDestination && _arrivalMode == ArrivalMode.Orbit && _orderOrbitRadius > 0f)
                speedGoal = Mathf.Min(speedGoal, OrbitSpeedLimit());
            else if (_hasDestination && _arrivalMode == ArrivalMode.FlyThrough)
                speedGoal = Mathf.Min(speedGoal, TurnSpeedLimit());
            speedGoal = Mathf.Min(speedGoal, SpeedLimit);
            float acceleration = IsFasterThanNormal || speedGoal > _stats.MaxSpeed ? _stats.CruiseAcceleration : _stats.Acceleration;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, speedGoal, acceleration * deltaTime);

            if (SteerOverride.HasValue)
                Turn(Quaternion.LookRotation(SteerOverride.Value, transform.up), Vector3.zero, deltaTime);
            else if (_isOrbiting)
                SteerOrbit(deltaTime);
            else if (_hasDestination)
                SteerToDestination(deltaTime);
            else
                Turn(transform.rotation, Vector3.zero, deltaTime);

            transform.position += transform.forward * (_currentSpeed * deltaTime);
        }
        #endregion

        #region Private Methods
        /// <summary>Turns toward an attitude, gathering and losing turn speed. lead is a turn it has to keep up with, as in an orbit.</summary>
        private void Turn(Quaternion goal, Vector3 lead, float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            Quaternion difference = goal * Quaternion.Inverse(transform.rotation);
            if (difference.w < 0f)
                difference = new Quaternion(-difference.x, -difference.y, -difference.z, -difference.w);
            difference.ToAngleAxis(out float angle, out Vector3 axis);
            float speed = Mathf.Min(TurnRate, angle / deltaTime, Mathf.Sqrt(2f * TurnBraking * _stats.TurnAcceleration * angle));
            Vector3 wanted = Vector3.ClampMagnitude(axis * speed + lead, TurnRate);
            _turn = Vector3.MoveTowards(_turn, wanted, _stats.TurnAcceleration * deltaTime);
            transform.rotation = Quaternion.AngleAxis(_turn.magnitude * deltaTime, _turn) * transform.rotation;
        }

        private void TickCruise(float deltaTime)
        {
            _cruiseCharge += deltaTime;
            // Only at normal speed: an order given behind or right beside a fast ship brakes first, then cruises back.
            if (IsCruising && _hasDestination && !IsFasterThanNormal && DistanceLeft <= CruiseEndDistance)
                StopCruise();
        }

        /// <summary>Normal speed until the ship faces the destination, then fast enough to still brake to normal speed in time.</summary>
        private float CruiseSpeedLimit()
        {
            if (Vector3.Angle(transform.forward, Goal - transform.position) > CruiseAlignAngle)
                return _stats.MaxSpeed;
            float room = Mathf.Max(0f, DistanceLeft - CruiseEndDistance);
            return Mathf.Sqrt(_stats.MaxSpeed * _stats.MaxSpeed + 2f * _stats.CruiseAcceleration * room);
        }

        /// <summary>Fast enough to still be slow enough for the ordered circle on reaching it.</summary>
        private float OrbitSpeedLimit()
        {
            float circleSpeed = _orderOrbitRadius / OrbitTurnMargin * _stats.TurnRate * Mathf.Deg2Rad;
            if (_isOrbiting)
                return circleSpeed;
            float room = Mathf.Max(0f, Vector3.Distance(_destination, transform.position) - _orderOrbitRadius);
            return Mathf.Sqrt(circleSpeed * circleSpeed + 2f * _stats.Acceleration * room);
        }

        /// <summary>Slow enough to turn onto a destination beside the ship; unlimited once it is straight ahead.</summary>
        private float TurnSpeedLimit()
        {
            Vector3 toTarget = _destination - transform.position;
            float angle = Mathf.Min(90f, Vector3.Angle(transform.forward, toTarget)) * Mathf.Deg2Rad;
            // The circle that leaves along the ship's nose and meets the point has radius distance / (2 sin angle).
            return angle < 0.001f ? float.PositiveInfinity
                : toTarget.magnitude / (2f * Mathf.Sin(angle)) / TurnStartMargin * _stats.TurnRate * Mathf.Deg2Rad;
        }

        private void SteerToDestination(float deltaTime)
        {
            Vector3 toTarget = Goal - transform.position;
            bool isUnreachable = IsInsideTurningCircle(toTarget);

            if (_arrivalMode == ArrivalMode.Orbit && (toTarget.magnitude <= NormalTurnRadius * OrbitTurnMargin || isUnreachable))
            {
                StartOrbit();
                SteerOrbit(deltaTime);
                return;
            }

            bool isHolding = _stopOnArrival && toTarget.magnitude <= HoldAttitudeDistance;
            if (isHolding && (toTarget.magnitude <= ArriveDistance || Vector3.Dot(toTarget, transform.forward) <= 0f))
            {
                Halt();
                return;
            }

            // Flying through, one step can jump over ArriveDistance, so a point within a step counts as reached.
            if (!_stopOnArrival && toTarget.magnitude <= Mathf.Max(ArriveDistance, _currentSpeed * deltaTime))
            {
                ClearDestination();
                return;
            }

            Turn(isHolding ? transform.rotation : Quaternion.LookRotation(toTarget, transform.up), Vector3.zero, deltaTime);
        }

        private void StartOrbit()
        {
            _isOrbiting = true;
            // Keep turning the way the ship already faces, so entering the orbit needs no U-turn.
            Vector3 outward = LevelOutward();
            _orbitDirection = Vector3.Dot(Vector3.Cross(Vector3.up, outward), transform.forward) >= 0f ? 1f : -1f;
        }

        /// <summary>Flies a level circle around the destination: along the tangent, pulled back toward the radius and height.</summary>
        private void SteerOrbit(float deltaTime)
        {
            Vector3 offset = transform.position - _destination;
            Vector3 outward = LevelOutward();
            Vector3 tangent = Vector3.Cross(Vector3.up, outward) * _orbitDirection;

            float radius = OrbitRadius;
            float levelDistance = new Vector3(offset.x, 0f, offset.z).magnitude;
            // Errors are relative to a few turn radii, so a planet-sized orbit closes on its circle too, but never so
            // tightly that float rounding of a far centre makes the ship wobble.
            float scale = Mathf.Max(Mathf.Min(radius, NormalTurnRadius * OrbitCorrectionTurns), radius * OrbitPrecision, 1f);
            float radialError = Mathf.Clamp((levelDistance - radius) / scale * OrbitCorrection, -1f, 1f);
            float heightError = Mathf.Clamp(offset.y / scale * OrbitCorrection, -1f, 1f);

            Vector3 desired = tangent - outward * radialError - Vector3.up * heightError;
            Vector3 lead = Vector3.up * (_orbitDirection * _currentSpeed / Mathf.Max(levelDistance, 1f) * Mathf.Rad2Deg);
            Turn(Quaternion.LookRotation(desired, Vector3.up), lead, deltaTime);
        }

        private Vector3 LevelOutward()
        {
            Vector3 offset = transform.position - _destination;
            offset.y = 0f;
            if (offset.sqrMagnitude > 0.0001f)
                return offset.normalized;

            Vector3 side = transform.right;
            side.y = 0f;
            return side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.right;
        }

        /// <summary>At constant speed the ship can never reach a point inside the circle it turns on.</summary>
        private bool IsInsideTurningCircle(Vector3 toTarget)
        {
            if (IsFasterThanNormal)
                return false; // still braking out of cruise: the circle shrinks before it matters

            Vector3 side = Vector3.ProjectOnPlane(toTarget, transform.forward);
            if (side.sqrMagnitude < 0.0001f)
                return false; // straight ahead or straight behind: turning will open up a side

            float radius = TurnRadius;
            Vector3 center = side.normalized * radius;
            return (toTarget - center).magnitude < radius * UnreachableTolerance;
        }
        #endregion
    }
}
