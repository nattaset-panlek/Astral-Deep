using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Everything the shaders need to draw one planet or moon, decided once from its seed by <see cref="PlanetLookGenerator"/>.
    /// Plain data: the shaders get these values only through PlanetModel.
    /// </summary>
    public struct PlanetLook
    {
        /// <summary>Surface type, which picks the shader mode and palette set.</summary>
        public PlanetBiome Biome { get; set; }
        /// <summary>Which palette of the biome (an index into the first N palettes of the set, N fixed per LookVersion).</summary>
        public int PaletteIndex { get; set; }
        /// <summary>Hue shift in turns (-0.04..0.04).</summary>
        public float HueJitter { get; set; }
        /// <summary>Saturation multiplier offset (-0.15..0.15).</summary>
        public float SatJitter { get; set; }
        /// <summary>Value multiplier offset (-0.15..0.15).</summary>
        public float ValJitter { get; set; }

        /// <summary>Where in noise space this planet sits, so two planets with the same biome differ. Each axis within +-64.</summary>
        public Vector3 NoiseOffset { get; set; }
        public float NoiseScale { get; set; }
        public float WarpStrength { get; set; }
        public float Lacunarity { get; set; }
        public float Gain { get; set; }
        public float RidgeOffset { get; set; }
        public float Roughness { get; set; }
        public float Contrast { get; set; }
        /// <summary>Gas giants: how many bands run pole to pole.</summary>
        public float BandFrequency { get; set; }
        /// <summary>Gas giants: how strongly the bands are swirled.</summary>
        public float Distortion { get; set; }

        public float LavaEmissiveThreshold { get; set; }
        public float LavaEmissiveBoost { get; set; }
        public float IceSpecular { get; set; }

        /// <summary>Axis tilt: pitch and roll in degrees.</summary>
        public Vector2 AxialTiltDegrees { get; set; }

        public Color AtmoColor { get; set; }
        public Color AtmoSunsetColor { get; set; }
        /// <summary>0 means no atmosphere at all.</summary>
        public float AtmoDensity { get; set; }
        /// <summary>Atmosphere shell size relative to the surface (1.03..1.08).</summary>
        public float AtmoScale { get; set; }
        public float MieStrength { get; set; }

        public bool HasWater { get; set; }
        public bool HasRing { get; set; }
        public int RingPaletteIndex { get; set; }
        /// <summary>Inner and outer ring edge as a multiple of the planet radius.</summary>
        public float RingInnerRadius { get; set; }
        public float RingOuterRadius { get; set; }
        public float RingOpacity { get; set; }
        public float RingNoiseScale { get; set; }
    }
}
