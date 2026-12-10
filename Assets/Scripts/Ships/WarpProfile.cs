using System;

namespace AstralDeep.Ships
{
    /// <summary>
    /// Distance and speed over time of one warp, in closed form so it lands exactly on its distance at any frame rate.
    /// Speed grows as e^(a·t) from <see cref="ExitSpeed"/>, holds at its peak, then falls as e^(-b·t) back to <see cref="ExitSpeed"/>.
    /// A warp too short to reach top speed peaks lower. Units: metres, seconds.
    /// </summary>
    public readonly struct WarpProfile
    {
        /// <summary>Speed at which a warp starts and ends, in metres per second.</summary>
        public const double ExitSpeed = 100d;

        private readonly double _acceleration;
        private readonly double _deceleration;
        private readonly double _accelTime;
        private readonly double _cruiseTime;
        private readonly double _accelDistance;
        private readonly double _cruiseDistance;

        public WarpProfile(double distance, double maxSpeed, double acceleration, double deceleration)
        {
            if (acceleration <= 0d || deceleration <= 0d)
                throw new ArgumentOutOfRangeException(nameof(acceleration), "Warp rates must be positive.");

            Distance = Math.Max(0d, distance);
            _acceleration = acceleration;
            _deceleration = deceleration;

            double peak = Math.Max(ExitSpeed, maxSpeed);
            if ((peak - ExitSpeed) / acceleration + (peak - ExitSpeed) / deceleration > Distance)
                peak = (Distance + ExitSpeed / acceleration + ExitSpeed / deceleration) / (1d / acceleration + 1d / deceleration);

            PeakSpeed = peak;
            _accelDistance = (peak - ExitSpeed) / acceleration;
            _cruiseDistance = Math.Max(0d, Distance - _accelDistance - (peak - ExitSpeed) / deceleration);
            _accelTime = Math.Log(peak / ExitSpeed) / acceleration;
            _cruiseTime = _cruiseDistance / peak;
            TotalTime = _accelTime + _cruiseTime + Math.Log(peak / ExitSpeed) / deceleration;
        }

        private WarpProfile(double speed, double deceleration)
        {
            PeakSpeed = Math.Max(ExitSpeed, speed);
            Distance = (PeakSpeed - ExitSpeed) / deceleration;
            TotalTime = Math.Log(PeakSpeed / ExitSpeed) / deceleration;
            _acceleration = _deceleration = deceleration;
            _accelTime = _cruiseTime = _accelDistance = _cruiseDistance = 0d;
        }

        /// <summary>Dropping out of a warp early: only the slow-down, from the speed it has.</summary>
        public static WarpProfile Exit(double speed, double deceleration) => new WarpProfile(speed, deceleration);

        /// <summary>Metres from start to landing.</summary>
        public double Distance { get; }

        /// <summary>Highest speed reached, in metres per second.</summary>
        public double PeakSpeed { get; }

        /// <summary>Seconds from start to landing.</summary>
        public double TotalTime { get; }

        /// <summary>Metres covered after time seconds; Distance once the warp is over.</summary>
        public double DistanceAt(double time)
        {
            if (time <= 0d)
                return 0d;
            if (time < _accelTime)
                return ExitSpeed / _acceleration * (Math.Exp(_acceleration * time) - 1d);
            time -= _accelTime;
            if (time < _cruiseTime)
                return _accelDistance + PeakSpeed * time;
            time -= _cruiseTime;
            if (time >= TotalTime - _accelTime - _cruiseTime)
                return Distance;
            return _accelDistance + _cruiseDistance + PeakSpeed / _deceleration * (1d - Math.Exp(-_deceleration * time));
        }

        /// <summary>Metres per second after time seconds; zero outside the warp.</summary>
        public double SpeedAt(double time)
        {
            if (time < 0d || time >= TotalTime)
                return 0d;
            if (time < _accelTime)
                return ExitSpeed * Math.Exp(_acceleration * time);
            time -= _accelTime;
            if (time < _cruiseTime)
                return PeakSpeed;
            return PeakSpeed * Math.Exp(-_deceleration * (time - _cruiseTime));
        }
    }
}
