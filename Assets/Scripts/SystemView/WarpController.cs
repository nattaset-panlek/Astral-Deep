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
        public const float AlignTolerance = 1f;
        #endregion

        #region State
        private readonly SystemSpace _space;
        private Ship _ship;
        private string _targetName;
        private double3 _targetPosition;
        private bool _isAligning;
        private bool _isWarping;
        private bool _isExiting;
        private double _peakSpeed;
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
        /// <summary>Slowing down to leave the warp early.</summary>
        public bool IsExiting => _isExiting;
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
                if (!_isWarping || _atPeak || _peakSpeed <= WarpProfile.ExitSpeed)
                    return -1f;
                return Intensity;
            }
        }

        /// <summary>Current speed from 0 (leaving) to 1 (peak), on a log scale so it moves evenly in time. 0 when not flying.</summary>
        public float Intensity
        {
            get
            {
                if (!_isWarping || _peakSpeed <= WarpProfile.ExitSpeed)
                    return 0f;
                double speed = math.max(_profile.SpeedAt(_time), WarpProfile.ExitSpeed);
                return (float)math.saturate(math.log(speed / WarpProfile.ExitSpeed) / math.log(_peakSpeed / WarpProfile.ExitSpeed));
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
            _isAligning = true;
            // It lines up under its own power, still moving, and is only flown from here once the warp starts.
            _ship.StopCruise();
            _ship.ClearDestination();
            _ship.SpeedLimit = float.PositiveInfinity;
            return true;
        }

        /// <summary>Returns to normal flight: at once while lining up, otherwise by slowing down out of the warp first.</summary>
        public bool Cancel()
        {
            if (!IsActive)
                return false;

            if (_isAligning)
            {
                _isAligning = false;
                _ship.SteerOverride = null;
            }
            else if (!_isExiting)
            {
                _isExiting = true;
                _atPeak = true;
                _start += _direction * _profile.DistanceAt(_time);
                _profile = WarpProfile.Exit(_profile.SpeedAt(_time), _ship.Stats.WarpDeceleration);
                _time = 0d;
            }
            return true;
        }

        /// <summary>Advances the align or the warp. Call once a frame.</summary>
        public void Tick(float deltaTime)
        {
            if (_isAligning)
                Align();
            else if (_isWarping)
                Fly(deltaTime);
        }
        #endregion

        #region Private Methods
        // shortcut: lining up beside a station can fly through it; steer clear here too if players notice.
        private void Align()
        {
            Transform ship = _ship.transform;
            _start = _space.ToSystem(ship.position);
            _direction = math.normalize(_targetPosition - _start);
            Vector3 direction = ToVector(_direction);
            _ship.SteerOverride = direction;
            if (Vector3.Angle(ship.forward, direction) > AlignTolerance)
                return;

            ship.rotation = Quaternion.LookRotation(direction, ship.up);
            _ship.SteerOverride = null;
            _ship.enabled = false;
            double distance = math.length(_targetPosition - _start) - _landingDistance;
            ShipStats stats = _ship.Stats;
            _profile = new WarpProfile(distance, stats.WarpSpeed * DistanceUnits.MetresPerAU, stats.WarpAcceleration, stats.WarpDeceleration);
            _peakSpeed = _profile.PeakSpeed;
            _time = 0d;
            _isExiting = false;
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
            _isExiting = false;
            _ship.enabled = true;
            // Flies on at the speed the warp leaves it with; only the player stops it.
            _ship.Resume(Mathf.Min((float)WarpProfile.ExitSpeed, _ship.Stats.MaxSpeed));
        }

        private static Vector3 ToVector(double3 value) => new Vector3((float)value.x, (float)value.y, (float)value.z);
        #endregion
    }
}
