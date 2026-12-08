namespace AstralDeep.SystemView
{
    /// <summary>
    /// What one body should draw this frame: the detail tier (0 hero .. 3 dot), how many noise octaves, and how
    /// visible its atmosphere and ring are. Plain data from <see cref="PlanetRenderRange"/>; PlanetModel applies it.
    /// </summary>
    public readonly struct PlanetLodState
    {
        public PlanetLodState(int detailLevel, float maxOctaves, float detailBlend, float focusWeight, float screenPixels, float atmoFade, float ringFade)
        {
            DetailLevel = detailLevel;
            MaxOctaves = maxOctaves;
            DetailBlend = detailBlend;
            FocusWeight = focusWeight;
            ScreenPixels = screenPixels;
            AtmoFade = atmoFade;
            RingFade = ringFade;
        }

        /// <summary>0 hero, 1 mid, 2 far, 3 dot.</summary>
        public int DetailLevel { get; }
        public float MaxOctaves { get; }
        /// <summary>0..1 position inside tier 0/1, so detail can ease in rather than step.</summary>
        public float DetailBlend { get; }
        public float FocusWeight { get; }
        /// <summary>Effective on-screen diameter in pixels, after focus and quality scaling.</summary>
        public float ScreenPixels { get; }
        public float AtmoFade { get; }
        public float RingFade { get; }

        public bool ShouldRenderAtmosphere => AtmoFade > 0.01f;
        public bool ShouldRenderRing => RingFade > 0.01f;
    }
}
