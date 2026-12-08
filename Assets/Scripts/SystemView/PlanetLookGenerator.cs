using System;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Decides how a planet, moon or star looks from its seed. Deterministic: the same seed and inputs give the same look
    /// on every machine, forever. Rules that keep it that way:
    /// the number and order of random draws never changes (every look draws all <see cref="Draws"/> values, used or not);
    /// the palette counts below are fixed for this LookVersion, so adding palettes to the set does not change old planets.
    /// To change any of this, add a new LookVersion instead of editing version 1.
    /// </summary>
    public static class PlanetLookGenerator
    {
        #region Constants
        public const int LookVersion = 1;
        private const int Draws = 32;
        private const string SpectralClasses = "OBAFGKM";

        // Palettes version 1 may pick from, per biome (Rocky, Desert, Ice, Lava, Gas, Moon), rings, stars.
        private static readonly int[] PaletteCounts = { 3, 2, 2, 2, 3, 2 };
        private const int RingPaletteCount = 3;

        // Relative brightness of a star by class, so planets near a hot star are hotter. Light flux = this / AU squared.
        private static readonly float[] ClassLuminosity = { 100f, 20f, 6f, 2f, 1f, 0.4f, 0.08f };
        private const float HotFlux = 4f;
        private const float ColdFlux = 0.35f;
        private const double RockyWaterChance = 0.5;
        #endregion

        #region Public API
        /// <summary>The surface type of a body. Moons and gas giants are fixed; rocky planets are weighted by how much light they get.</summary>
        public static PlanetBiome DetermineBiome(double roll, CelestialKind kind, bool isGas, double orbitAU, string starClass)
        {
            if (kind == CelestialKind.Moon)
                return PlanetBiome.Moon;
            if (isGas)
                return PlanetBiome.Gas;

            float flux = ClassLuminosity[ClassIndex(starClass)] / Mathf.Max((float)(orbitAU * orbitAU), 0.01f);
            if (flux >= HotFlux)
                return Pick(roll, (PlanetBiome.Lava, 0.45), (PlanetBiome.Desert, 0.35), (PlanetBiome.Rocky, 0.20));
            if (flux <= ColdFlux)
                return Pick(roll, (PlanetBiome.Ice, 0.55), (PlanetBiome.Rocky, 0.35), (PlanetBiome.Desert, 0.10));
            return Pick(roll, (PlanetBiome.Rocky, 0.45), (PlanetBiome.Desert, 0.35), (PlanetBiome.Ice, 0.10), (PlanetBiome.Lava, 0.10));
        }

        /// <summary>The look of a planet or moon.</summary>
        public static PlanetLook Generate(int seed, CelestialKind kind, bool isGas, bool hasRing, double orbitAU, string starClass,
            bool? hasWater = null)
        {
            double[] r = Roll(seed);
            PlanetBiome biome = DetermineBiome(r[0], kind, isGas, orbitAU, starClass);

            // Base noise per biome: scale, warp, lacunarity, gain, ridge offset, roughness, contrast. Rocky and Moon are the Blender materials.
            (float scale, float warp, float lac, float gain, float ridge, float rough, float contrast) = biome switch
            {
                PlanetBiome.Desert => (2.2f, 0.2f, 2.3f, 2.5f, 0.8f, 0.5f, 1.8f),
                PlanetBiome.Ice => (2.4f, 0.15f, 2.6f, 3.2f, 0.9f, 0.5f, 1.8f),
                PlanetBiome.Lava => (2.6f, 0.2f, 2.4f, 3f, 0.85f, 0.55f, 2f),
                PlanetBiome.Moon => (1.2f, 0.2f, 3f, 2f, 0.6f, 0.6f, 2.2f),
                PlanetBiome.Gas => (2f, 0.108f, 2f, 0.5f, 0.85f, 0.5f, 1f),
                _ => (2f, 0.2f, 2.7f, 3.6f, 0.85f, 0.508f, 2.4f),
            };

            (Color atmo, Color sunset, float densityMin, float densityMax) = biome switch
            {
                PlanetBiome.Desert => (new Color(0.95f, 0.65f, 0.4f), new Color(1f, 0.45f, 0.25f), 0.3f, 0.6f),
                PlanetBiome.Ice => (new Color(0.55f, 0.8f, 1f), new Color(0.8f, 0.6f, 1f), 0.15f, 0.45f),
                PlanetBiome.Lava => (new Color(0.9f, 0.3f, 0.12f), new Color(1f, 0.4f, 0.1f), 0.3f, 0.5f),
                PlanetBiome.Gas => (new Color(0.7f, 0.75f, 0.9f), new Color(1f, 0.6f, 0.35f), 0.8f, 1f),
                PlanetBiome.Moon => (Color.black, Color.black, 0f, 0f),
                _ => (new Color(0.45f, 0.65f, 1f), new Color(1f, 0.5f, 0.25f), 0.3f, 0.7f),
            };
            Color.RGBToHSV(atmo, out float ah, out float asat, out float av);
            atmo = Color.HSVToRGB(Mathf.Repeat(ah + ((float)r[22] - 0.5f) * 0.06f, 1f), asat, av);

            return new PlanetLook
            {
                Biome = biome,
                PaletteIndex = Mathf.Min((int)(r[1] * PaletteCounts[(int)biome]), PaletteCounts[(int)biome] - 1),
                HueJitter = Range(r[2], -0.04f, 0.04f),
                SatJitter = Range(r[3], -0.15f, 0.15f),
                ValJitter = Range(r[4], -0.15f, 0.15f),
                NoiseOffset = new Vector3(Range(r[5], -64f, 64f), Range(r[6], -64f, 64f), Range(r[7], -64f, 64f)),
                NoiseScale = scale * Range(r[8], 0.88f, 1.12f),
                WarpStrength = warp * Range(r[9], 0.8f, 1.2f),
                Lacunarity = lac * Range(r[10], 0.92f, 1.08f),
                Gain = gain * Range(r[11], 0.9f, 1.1f),
                RidgeOffset = ridge * Range(r[12], 0.95f, 1.05f),
                Roughness = rough * Range(r[13], 0.95f, 1.05f),
                Contrast = contrast * Range(r[14], 0.9f, 1.1f),
                BandFrequency = Range(r[15], 2f, 4f),
                Distortion = Range(r[16], 1.5f, 3f),
                LavaEmissiveThreshold = Range(r[28], 0.3f, 0.4f),
                LavaEmissiveBoost = Range(r[29], 2.5f, 3.5f),
                IceSpecular = Range(r[30], 0.5f, 0.8f),
                AxialTiltDegrees = new Vector2(Range(r[17], -25f, 25f), Range(r[18], -25f, 25f)),
                AtmoColor = atmo,
                AtmoSunsetColor = sunset,
                AtmoDensity = Range(r[19], densityMin, densityMax),
                AtmoScale = Range(r[20], 1.03f, 1.08f),
                MieStrength = Range(r[21], 0.3f, 0.7f),
                HasWater = kind == CelestialKind.Planet && !isGas
                    && (hasWater ?? (biome == PlanetBiome.Rocky && r[31] < RockyWaterChance)),
                HasRing = hasRing,
                RingPaletteIndex = Mathf.Min((int)(r[23] * RingPaletteCount), RingPaletteCount - 1),
                RingInnerRadius = Range(r[24], 0.62f, 0.75f),
                RingOuterRadius = Range(r[25], 1.10f, 1.45f),
                RingOpacity = hasRing ? Range(r[26], 0.45f, 0.9f) : 0f,
                RingNoiseScale = Range(r[27], 8f, 12f),
            };
        }

        /// <summary>The look of a star from its seed, spectral class (O B A F G K M) and the colour in the data.</summary>
        public static StarLook GenerateStar(int seed, string starClass, Color tint)
        {
            double[] r = Roll(seed ^ 0x5bd1e995);
            int index = ClassIndex(starClass);

            // Granulation scale range, flow speed range, sunspot range, limb power, glow boost range, corona range, light range per class group.
            (Vector2 gran, Vector2 flow, Vector2 spots, float limb, Vector2 boost, Vector2 corona, Vector2 light) = index switch
            {
                0 or 1 => (new Vector2(8f, 12f), new Vector2(0.25f, 0.40f), new Vector2(0.10f, 0.20f), 0.55f, new Vector2(4.5f, 5.5f), new Vector2(1.45f, 1.55f), new Vector2(1.25f, 1.35f)),
                2 or 3 => (new Vector2(6f, 9f), new Vector2(0.16f, 0.24f), new Vector2(0.20f, 0.30f), 0.65f, new Vector2(3.8f, 4.5f), new Vector2(1.35f, 1.45f), new Vector2(1.10f, 1.20f)),
                4 => (new Vector2(5f, 7.5f), new Vector2(0.10f, 0.16f), new Vector2(0.25f, 0.40f), 0.72f, new Vector2(3.4f, 4.0f), new Vector2(1.30f, 1.40f), new Vector2(1.00f, 1.10f)),
                _ => (new Vector2(3.5f, 5.5f), new Vector2(0.05f, 0.10f), new Vector2(0.40f, 0.65f), 0.85f, new Vector2(2.8f, 3.5f), new Vector2(1.25f, 1.35f), new Vector2(0.85f, 0.95f)),
            };

            return new StarLook
            {
                ClassIndex = index,
                Tint = tint,
                NoiseOffset = new Vector3(Range(r[0], -64f, 64f), Range(r[1], -64f, 64f), Range(r[2], -64f, 64f)),
                GranulationScale = Range(r[3], gran.x, gran.y),
                FlowSpeed = Range(r[4], flow.x, flow.y),
                SunspotStrength = Range(r[5], spots.x, spots.y),
                LimbPower = limb,
                EmissiveBoost = Range(r[6], boost.x, boost.y),
                CoronaScale = Range(r[7], corona.x, corona.y),
                LightIntensity = Range(r[8], light.x, light.y),
            };
        }

        /// <summary>0..6 for O B A F G K M; anything else counts as G.</summary>
        public static int ClassIndex(string starClass)
        {
            if (string.IsNullOrEmpty(starClass))
                return 4;
            int index = SpectralClasses.IndexOf(char.ToUpperInvariant(starClass[0]));
            return index < 0 ? 4 : index;
        }
        #endregion

        #region Private Methods
        private static double[] Roll(int seed)
        {
            var random = new System.Random(seed);
            var values = new double[Draws];
            for (int i = 0; i < Draws; i++)
                values[i] = random.NextDouble();
            return values;
        }

        private static float Range(double t, float min, float max) => min + (max - min) * (float)t;

        private static PlanetBiome Pick(double roll, params (PlanetBiome biome, double weight)[] choices)
        {
            double sum = 0d;
            foreach ((PlanetBiome biome, double weight) in choices)
            {
                sum += weight;
                if (roll < sum)
                    return biome;
            }
            return choices[choices.Length - 1].biome;
        }
        #endregion
    }
}
