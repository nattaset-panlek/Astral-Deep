using AstralDeep.Core;
using AstralDeep.Ships;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Warps a ship to a celestial body: turn to face it, then fly the <see cref="WarpProfile"/> in a straight line
    /// (through anything in the way, as in EVE) and stop short of its surface. The ship stays at its scene position
    /// while <see cref="SystemSpace.Origin"/> moves under it, so floats stay small at any warp speed.
    /// </summary>
    public sealed class WarpController
    {
        #region Constants
        /// <summary>Shortest warp, in metres; anything closer is flown at normal speed.</summary>
        public const double MinDistance = 150_000d;

        /// <summary>Degrees off the target at which the warp may start.</summary>
        public const float AlignTolerance = 5f;
        #endregion

        #region State
        private readonly SystemSpace _space;
        private Ship _ship;
        private string _targetName;
        private double3 _targetPosition;
        private bool _isAligning;
        private bool _isWarping;
        private bool _atPeak;
        private double _lastSpeed;
        private double3 _start;
        private double3 _direction;
        private double _landingDistance;
        private WarpProfile _profile;
        private double _time;
        #endregion

        public WarpController(SystemSpace space)
        {
            _space = space;
        }

        #region Properties
        public bool IsActive => _isAligning || _isWarping;
        public bool IsAligning => _isAligning;
        public string TargetName => _targetName;

        /// <summary>Metres per second; zero while aligning or idle.</summary>
        public double Speed => _isWarping ? _profile.SpeedAt(_time) : 0d;

        /// <summary>Metres left to the landing point.</summary>
        public double Remaining => _isWarping ? _profile.Distance - _profile.DistanceAt(_time) : 0d;

        /// <summary>
        /// Spool-up into warp state: 0 while aligning, then 0 to 1 while accelerating to peak warp speed
        /// (log of speed, so it fills evenly in time). -1 once at peak speed, or when not warping.
        /// </summary>
        public float SpoolUp
        {
            get
            {
                if (_isAligning)
                    return 0f;
                double peak = _profile.PeakSpeed;
                if (!_isWarping || _atPeak || peak <= WarpProfile.ExitSpeed)
                    return -1f;
                return Intensity;
            }
        }

        /// <summary>Current speed from 0 (leaving) to 1 (peak), on a log scale so it moves evenly in time. 0 when not flying.</summary>
        public float Intensity
        {
            get
            {
                if (!_isWarping || _profile.PeakSpeed <= WarpProfile.ExitSpeed)
                    return 0f;
                double speed = math.max(_profile.SpeedAt(_time), WarpProfile.ExitSpeed);
                return (float)math.saturate(math.log(speed / WarpProfile.ExitSpeed) / math.log(_profile.PeakSpeed / WarpProfile.ExitSpeed));
            }
        }
        #endregion

        #region Public API
        /// <summary>Starts aligning the ship toward target. False, with a reason, if it is already busy or too close.</summary>
        public bool TryBegin(Ship ship, SpaceObject target, double extra, out string reason) =>
            TryBegin(ship, target.Position, target.Name, target.LandingRadius + extra, out reason);

        /// <summary>Warps to a point in space, stopping landing metres short of it.</summary>
        public bool TryBegin(Ship ship, double3 point, string name, double landing, out string reason, double minDistance = MinDistance)
        {
            reason = null;
            if (IsActive)
            {
                reason = "Already warping";
                return false;
            }

            double3 shipPosition = _space.ToSystem(ship.transform.position);
            double toCentre = math.length(point - shipPosition);
            if (toCentre - landing < minDistance)
            {
                reason = $"Too close to warp (min {DistanceUnits.Format(minDistance)})";
                return false;
            }

            _ship = ship;
            _targetName = name;
            _targetPosition = point;
            _landingDistance = landing;
            _direction = (point - shipPosition) / toCentre;
            _isAligning = true;
            // The ship is flown here until it lands, so its own movement must not fight the warp.
            _ship.enabled = false;
            return true;
        }

        /// <summary>Returns to normal flight at the current position.</summary>
        public bool Cancel()
        {
            if (!IsActive)
                return false;

            Finish();
            return true;
        }

        /// <summary>Advances the align or the warp. Call once a frame.</summary>
        public void Tick(float deltaTime)
        {
            if (_isAligning)
                Align(deltaTime);
            else if (_isWarping)
                Fly(deltaTime);
        }
        #endregion

        #region Private Methods
        private void Align(float deltaTime)
        {
            var goal = Quaternion.LookRotation(ToVector(_direction), Vector3.up);
            Transform ship = _ship.transform;
            ship.rotation = Quaternion.RotateTowards(ship.rotation, goal, _ship.Stats.TurnRate * deltaTime);
            if (Quaternion.Angle(ship.rotation, goal) > AlignTolerance)
                return;

            ship.rotation = goal;
            _start = _space.ToSystem(ship.position);
            double distance = math.length(_targetPosition - _start) - _landingDistance;
            ShipStats stats = _ship.Stats;
            _profile = new WarpProfile(distance, stats.WarpSpeed * DistanceUnits.MetresPerAU, stats.WarpAcceleration, stats.WarpDeceleration);
            _time = 0d;
            _atPeak = false;
            _lastSpeed = 0d;
            _isAligning = false;
            _isWarping = true;
        }

        private void Fly(float deltaTime)
        {
            _time += deltaTime;
            // Latched: speed falls again while decelerating, but the spool-up is over. A short warp has no cruise,
            // so a frame can step past the peak; slowing down also ends it.
            double speed = _profile.SpeedAt(_time);
            _atPeak |= speed >= _profile.PeakSpeed * 0.999d || speed < _lastSpeed;
            _lastSpeed = speed;
            double3 position = _start + _direction * _profile.DistanceAt(_time);
            _space.Origin = position - new double3(_ship.transform.position.x, _ship.transform.position.y, _ship.transform.position.z);
            if (_time < _profile.TotalTime)
                return;

            Finish();
        }

        private void Finish()
        {
            _isAligning = false;
            _isWarping = false;
            _ship.enabled = true;
            _ship.Halt();
        }

        private static Vector3 ToVector(double3 value) => new Vector3((float)value.x, (float)value.y, (float)value.z);
        #endregion
    }
}
