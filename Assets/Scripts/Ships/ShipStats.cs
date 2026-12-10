using System;
using UnityEngine;

namespace AstralDeep.Ships
{
    /// <summary>
    /// The attributes every ship type has. Each ship prefab sets its own values in the Inspector.
    /// Distances are Unity units, and 1 unit = 1 metre (see AstralDeep.Core.DistanceUnits).
    /// </summary>
    [Serializable]
    public sealed class ShipStats
    {
        [SerializeField, Min(0.1f), Tooltip("Top speed at full throttle, in metres per second.")]
        private float _maxSpeed = 300f;

        [SerializeField, Min(0.01f), Tooltip("How fast speed changes toward the throttle's speed, in metres per second squared.")]
        private float _acceleration = 30f;

        [SerializeField, Min(1f), Tooltip("Degrees per second.")]
        private float _turnRate = 20f;

        [SerializeField, Min(0.1f), Tooltip("Agility: how fast a turn speeds up and slows down, in degrees per second squared. Also how quickly it lines up for a warp.")]
        private float _turnAcceleration = 8f;

        [SerializeField, Min(1f), Tooltip("Furthest a single move order can reach, in metres.")]
        private float _maxOrderRadius = 10000f;

        [SerializeField, Min(1f), Tooltip("Distance kept from the point when orbiting it, in metres. Raised to fit the turn radius if too small.")]
        private float _orbitRadius = 1000f;

        [Header("Cruise")]
        [SerializeField, Min(1f), Tooltip("Top speed in cruise at full throttle, in metres per second.")]
        private float _cruiseSpeed = 20000f;

        [SerializeField, Min(1f), Tooltip("How fast speed changes in cruise, and how hard the ship brakes out of it, in metres per second squared.")]
        private float _cruiseAcceleration = 2000f;

        [SerializeField, Min(0.1f), Tooltip("Degrees per second while faster than Max Speed.")]
        private float _cruiseTurnRate = 5f;

        [SerializeField, Min(0f), Tooltip("Seconds of charging before cruise starts.")]
        private float _cruiseChargeTime = 3f;

        [Header("Warp")]
        [SerializeField, Min(0.01f), Tooltip("Top warp speed, in astronomical units per second.")]
        private float _warpSpeed = 3f;

        [SerializeField, Min(0.1f), Tooltip("Rate the warp speed grows at (e^(rate * t)). Higher reaches top speed sooner.")]
        private float _warpAcceleration = 4f;

        [SerializeField, Min(0.1f), Tooltip("Rate the warp speed falls at near the end. Higher brakes later and harder.")]
        private float _warpDeceleration = 2f;

        public ShipStats()
        {
        }

        /// <summary>The stats of a ship built from data; same units as the fields above.</summary>
        public ShipStats(float maxSpeed, float acceleration, float turnRate, float turnAcceleration, float maxOrderRadius, float orbitRadius,
            float cruiseSpeed, float cruiseAcceleration, float cruiseTurnRate, float cruiseChargeTime,
            float warpSpeed, float warpAcceleration, float warpDeceleration)
        {
            _maxSpeed = maxSpeed;
            _acceleration = acceleration;
            _turnRate = turnRate;
            _turnAcceleration = turnAcceleration;
            _maxOrderRadius = maxOrderRadius;
            _orbitRadius = orbitRadius;
            _cruiseSpeed = cruiseSpeed;
            _cruiseAcceleration = cruiseAcceleration;
            _cruiseTurnRate = cruiseTurnRate;
            _cruiseChargeTime = cruiseChargeTime;
            _warpSpeed = warpSpeed;
            _warpAcceleration = warpAcceleration;
            _warpDeceleration = warpDeceleration;
        }

        /// <summary>Metres per second.</summary>
        public float MaxSpeed => _maxSpeed;

        /// <summary>Metres per second squared.</summary>
        public float Acceleration => _acceleration;

        /// <summary>Degrees per second.</summary>
        public float TurnRate => _turnRate;

        /// <summary>Agility: degrees per second squared a turn speeds up and slows down by.</summary>
        public float TurnAcceleration => _turnAcceleration;

        /// <summary>Furthest a single move order can reach, in metres.</summary>
        public float MaxOrderRadius => _maxOrderRadius;

        /// <summary>Requested orbit distance, in metres.</summary>
        public float OrbitRadius => _orbitRadius;

        /// <summary>Metres per second.</summary>
        public float CruiseSpeed => _cruiseSpeed;

        /// <summary>Metres per second squared.</summary>
        public float CruiseAcceleration => _cruiseAcceleration;

        /// <summary>Degrees per second while faster than <see cref="MaxSpeed"/>.</summary>
        public float CruiseTurnRate => _cruiseTurnRate;

        /// <summary>Seconds of charging before cruise starts.</summary>
        public float CruiseChargeTime => _cruiseChargeTime;

        /// <summary>Astronomical units per second.</summary>
        public float WarpSpeed => _warpSpeed;

        /// <summary>Exponential rate, per second, of the warp's speed-up.</summary>
        public float WarpAcceleration => _warpAcceleration;

        /// <summary>Exponential rate, per second, of the warp's slow-down.</summary>
        public float WarpDeceleration => _warpDeceleration;
    }
}
