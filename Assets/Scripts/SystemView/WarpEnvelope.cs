using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// How strong the warp visuals are over time: they build with the spool-up, hold while the ship brakes and fade
    /// out on the approach, dropping out short of the destination. A cancelled warp snaps back with one thud.
    /// Picture only; the ship is not touched.
    /// </summary>
    public sealed class WarpEnvelope
    {
        #region Constants
        private const float BrakeFloor = 0.4f;
        private const float ReleaseTime = 0.28f;
        private const float FlashTime = 0.35f;
        private const float ThudTime = 0.9f;
        private const float PunchTime = 0.6f;
        private const float DropOutKick = 0.35f;
        #endregion

        #region State
        private bool _wasFlying;
        private float _highest;
        private float _released;
        private float _kick;
        private float _sinceRelease = ThudTime;
        private bool _wasSpooling;
        private float _sincePunch = PunchTime;
        #endregion

        #region Properties
        /// <summary>0 to 1: length of the streaks and the stretch.</summary>
        public float Strength { get; private set; }
        /// <summary>Steady camera shake, about 0 to 1.2.</summary>
        public float Rumble { get; private set; }
        /// <summary>The kick of dropping out, swinging between -1 and 1.</summary>
        public float Thud { get; private set; }
        public float Flash { get; private set; }
        #endregion

        #region Public API
        /// <summary>
        /// spoolUp and intensity are the <see cref="WarpController"/> values; approach is 1 far from the destination,
        /// falling to 0 where the ship drops out of warp. time drives the cruise kicks.
        /// </summary>
        public void Tick(bool isFlying, float spoolUp, float intensity, float approach, float deltaTime, float time)
        {
            Rumble = Thud = Flash = 0f;
            if (isFlying && approach > 0f)
            {
                bool isSpooling = spoolUp >= 0f;
                float drive = isSpooling ? spoolUp : Mathf.Max(intensity, Mathf.Min(BrakeFloor, _highest));
                _highest = Mathf.Max(_highest, drive);
                Strength = drive * approach;
                // Breaking into warp speed: one kick as the spool-up ends.
                _sincePunch = _wasSpooling && !isSpooling ? 0f : _sincePunch + deltaTime;
                _wasSpooling = isSpooling;
                float punch = Mathf.Clamp01(1f - _sincePunch / PunchTime) * approach;
                Flash = 0.4f * punch * punch;
                Thud = -0.5f * punch * Mathf.Sin(_sincePunch * 24f);
                if (isSpooling)
                    Rumble = 0.35f + 0.85f * Strength;
                else if (intensity > 0.999f)
                    Rumble = 0.45f + 1.8f * Mathf.Max(0f, Mathf.Sin(time * 1.7f) * Mathf.Sin(time * 2.9f) - 0.45f);
                else
                    Rumble = 0.5f * Strength;
                Rumble *= approach;
                _wasFlying = true;
                _sinceRelease = ThudTime;
                return;
            }

            _wasSpooling = false;
            _sincePunch = PunchTime;
            if (_wasFlying)
            {
                _wasFlying = false;
                _released = Strength;
                // Dropping out on the approach has already faded the light, so it gets its own soft kick.
                _kick = isFlying ? DropOutKick : _released;
                _highest = 0f;
                _sinceRelease = 0f;
            }
            else
            {
                _sinceRelease += deltaTime;
            }

            if (_sinceRelease >= ThudTime)
            {
                Strength = 0f;
                return;
            }
            Strength = _released * Mathf.Clamp01(1f - _sinceRelease / ReleaseTime);
            Flash = 0.55f * _kick * Mathf.Clamp01(1f - _sinceRelease / FlashTime);
            Thud = Mathf.Exp(-7f * _sinceRelease) * Mathf.Cos(26f * _sinceRelease) * Mathf.Clamp01(_kick * 2f);
        }

        /// <summary>Everything off at once, with no thud: the view went somewhere else.</summary>
        public void Reset()
        {
            _wasFlying = _wasSpooling = false;
            _highest = 0f;
            _sinceRelease = ThudTime;
            _sincePunch = PunchTime;
            Strength = Rumble = Thud = Flash = 0f;
        }
        #endregion
    }
}
