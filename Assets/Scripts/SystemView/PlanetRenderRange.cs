using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Decides how much detail a planet gets from how big it is on screen. Pure maths (no scene access) so it can be
    /// tested. The tier is one value per body, so the shader branches on a uniform and the whole planet takes the same path.
    /// </summary>
    public static class PlanetRenderRange
    {
        #region Constants
        /// <summary>Tier boundaries in effective pixels of diameter: hero from 180, mid from 40, far from 8, dot below.</summary>
        public const float HeroPixels = 180f;
        public const float MidPixels = 40f;
        public const float FarPixels = 8f;
        /// <summary>A body must pass a boundary by this fraction to change tier, so it does not flicker on the edge.</summary>
        public const float Hysteresis = 0.10f;
        private static readonly float[] TierOctaves = { 10f, 6f, 3f, 0f };
        #endregion

        #region Public API
        /// <summary>Diameter on screen in pixels for a sphere of radius <paramref name="radius"/> at <paramref name="distance"/>.</summary>
        public static float ScreenPixels(float radius, float distance, float fovDegrees, float screenHeight)
        {
            float pixelsPerRadian = screenHeight / (2f * Mathf.Tan(fovDegrees * 0.5f * Mathf.Deg2Rad));
            return 2f * radius / Mathf.Max(distance, radius) * pixelsPerRadian;
        }

        /// <summary>1 for the body being focused or at screen centre, falling to 0 near the edge of the view.</summary>
        public static float FocusWeight(float ndcRadiusFromCenter, bool isFocusTarget)
        {
            return isFocusTarget ? 1f : 1f - Smoothstep(0.25f, 0.85f, ndcRadiusFromCenter);
        }

        /// <summary>Which tier a size falls in. <paramref name="previousTier"/> (or -1) adds hysteresis.</summary>
        public static int TierFor(float effectivePixels, int previousTier = -1)
        {
            int tier = Raw(effectivePixels);
            if (previousTier < 0 || tier == previousTier)
                return tier;

            // Moving to a coarser tier: must be clearly below the old tier's floor. Finer: clearly above its ceiling.
            float floor = previousTier == 0 ? HeroPixels : previousTier == 1 ? MidPixels : previousTier == 2 ? FarPixels : 0f;
            float ceiling = previousTier == 3 ? FarPixels : previousTier == 2 ? MidPixels : previousTier == 1 ? HeroPixels : float.MaxValue;
            if (tier > previousTier)
                return effectivePixels < floor * (1f - Hysteresis) ? tier : previousTier;
            return effectivePixels > ceiling * (1f + Hysteresis) ? tier : previousTier;
        }

        public static PlanetLodState Evaluate(float radius, float distance, float fovDegrees, float screenHeight,
            float ndcRadiusFromCenter, bool isFocusTarget, float rangeScale, float maxOctavesCap, int previousTier = -1)
        {
            float screenPixels = ScreenPixels(radius, distance, fovDegrees, screenHeight);
            float focus = FocusWeight(ndcRadiusFromCenter, isFocusTarget);
            float effective = screenPixels * Mathf.Lerp(0.65f, 1f, focus) * rangeScale;
            int tier = TierFor(effective, previousTier);
            float octaves = Mathf.Min(TierOctaves[tier], maxOctavesCap);
            float blend = tier <= 1 ? Smoothstep(MidPixels, HeroPixels, effective) : 0f;
            float atmo = Smoothstep(70f, 240f, effective);
            float ring = Smoothstep(12f, 25f, effective);
            return new PlanetLodState(tier, octaves, blend, focus, effective, atmo, ring);
        }
        #endregion

        #region Private Methods
        private static int Raw(float px) => px >= HeroPixels ? 0 : px >= MidPixels ? 1 : px >= FarPixels ? 2 : 3;

        private static float Smoothstep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
        #endregion
    }
}
