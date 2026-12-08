using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>Everything the star shaders need for one star, decided from its seed and spectral class by <see cref="PlanetLookGenerator"/>.</summary>
    public struct StarLook
    {
        /// <summary>0..6 for O B A F G K M, an index into the star palettes.</summary>
        public int ClassIndex { get; set; }
        /// <summary>The star's own colour from the data, tinting the palette.</summary>
        public Color Tint { get; set; }
        public Vector3 NoiseOffset { get; set; }
        public float GranulationScale { get; set; }
        public float FlowSpeed { get; set; }
        public float SunspotStrength { get; set; }
        public float LimbPower { get; set; }
        /// <summary>HDR brightness multiplier, so the star glows with or without Bloom.</summary>
        public float EmissiveBoost { get; set; }
        /// <summary>Corona shell size relative to the star surface.</summary>
        public float CoronaScale { get; set; }
        /// <summary>Light the star gives planets (0.85..1.35).</summary>
        public float LightIntensity { get; set; }
    }
}
