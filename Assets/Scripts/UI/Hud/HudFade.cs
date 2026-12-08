using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>Keeps a flight readout visible briefly after the last input.</summary>
    public sealed class HudFade
    {
        private const float HoldSeconds = 2f;
        private const float FadeSeconds = 0.4f;
        private float _until = float.NegativeInfinity;

        /// <summary>Restarts the hold at the given unscaled time.</summary>
        public void Ping(float now) => _until = now + HoldSeconds;

        /// <summary>Returns the opacity at the given unscaled time.</summary>
        public float Alpha(float now) => Mathf.Clamp01(1f - (now - _until) / FadeSeconds);

        /// <summary>Hides the readout until the next input.</summary>
        public void Reset() => _until = float.NegativeInfinity;
    }
}

