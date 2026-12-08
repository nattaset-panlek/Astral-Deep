using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>The moving part of the Loading icon: the ping grows out of the dot and fades at the outline.</summary>
    public sealed class LoadingPulse : MonoBehaviour
    {
        #region Constants
        private const float LoopSeconds = 1.6f;
        private const float GrowSeconds = 1.2f;
        private const float StartScale = 0.3f;
        private const float EndScale = 2f;
        #endregion

        #region Inspector
        // A CanvasGroup, because PaletteTint owns the graphic's colour.
        [SerializeField] private CanvasGroup _ping;
        #endregion

        #region Unity Lifecycle
        private void Update()
        {
            // Unscaled: the icon also moves while the game is paused.
            Sample(Time.unscaledTime, out float scale, out float alpha);
            _ping.transform.localScale = new Vector3(scale, scale, 1f);
            _ping.alpha = alpha;
        }
        #endregion

        #region Public API
        /// <summary>Scale and opacity of the ping at this time.</summary>
        public static void Sample(float seconds, out float scale, out float alpha)
        {
            float t = Mathf.Clamp01(Mathf.Repeat(seconds, LoopSeconds) / GrowSeconds);
            float eased = 1f - (1f - t) * (1f - t);
            scale = Mathf.Lerp(StartScale, EndScale, eased);
            alpha = 1f - t;
        }
        #endregion
    }
}
