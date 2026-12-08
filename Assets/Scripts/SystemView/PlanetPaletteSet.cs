using System;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// The colour ramps planets, rings and stars are painted with, one gradient each, indexed by palette number.
    /// Colours are the raw (linear) values written into the ramp texture. Append palettes at the end of a list only:
    /// a planet's look stores an index, and <see cref="PlanetLookGenerator"/> only ever picks from the first
    /// palettes that existed when its LookVersion was set.
    /// </summary>
    [CreateAssetMenu(menuName = "Astral Deep/Planet Palette Set", fileName = "PlanetPaletteSet")]
    public sealed class PlanetPaletteSet : ScriptableObject
    {
        #region Inspector
        [SerializeField] private Gradient[] _rocky = Array.Empty<Gradient>();
        [SerializeField] private Gradient[] _desert = Array.Empty<Gradient>();
        [SerializeField] private Gradient[] _ice = Array.Empty<Gradient>();
        [SerializeField] private Gradient[] _lava = Array.Empty<Gradient>();
        [SerializeField] private Gradient[] _gas = Array.Empty<Gradient>();
        [SerializeField] private Gradient[] _moon = Array.Empty<Gradient>();
        [SerializeField] private Gradient[] _ring = Array.Empty<Gradient>();
        [SerializeField, Tooltip("One per spectral class, in the order O B A F G K M.")] private Gradient[] _star = Array.Empty<Gradient>();
        #endregion

        #region Public API
        /// <summary>The palettes of a biome.</summary>
        public Gradient[] ForBiome(PlanetBiome biome) => biome switch
        {
            PlanetBiome.Desert => _desert,
            PlanetBiome.Ice => _ice,
            PlanetBiome.Lava => _lava,
            PlanetBiome.Gas => _gas,
            PlanetBiome.Moon => _moon,
            _ => _rocky,
        };

        public Gradient[] Rings => _ring;
        public Gradient[] Stars => _star;

        /// <summary>Palettes made from the Blender planet materials plus hand-made ones for the new biomes. Not saved: use the editor menu to make the asset.</summary>
        public static PlanetPaletteSet CreateDefault()
        {
            var set = CreateInstance<PlanetPaletteSet>();
            set._rocky = new[]
            {
                Ramp((0f, 0.07f, 0.09f, 0.2f), (.19f, .12f, .15f, .17f), (.43f, .45f, .45f, .45f), (.53f, .14f, .15f, .22f), (.72f, .19f, .33f, .58f), (1f, .04f, .06f, .2f)), // Blender planet_01
                Ramp((0f, .1f, .08f, .07f), (.3f, .25f, .2f, .16f), (.55f, .42f, .36f, .3f), (.8f, .3f, .27f, .24f), (1f, .12f, .1f, .09f)),
                Ramp((0f, .06f, .1f, .08f), (.35f, .16f, .26f, .18f), (.6f, .34f, .4f, .26f), (.85f, .22f, .26f, .2f), (1f, .08f, .1f, .08f)),
            };
            set._desert = new[]
            {
                Ramp((0f, .35f, .15f, .06f), (.3f, .62f, .34f, .14f), (.55f, .8f, .55f, .28f), (.8f, .55f, .28f, .12f), (1f, .3f, .12f, .05f)),
                Ramp((0f, .4f, .2f, .12f), (.4f, .7f, .45f, .28f), (.7f, .85f, .65f, .4f), (1f, .45f, .22f, .12f)),
            };
            set._ice = new[]
            {
                Ramp((0f, .55f, .75f, .9f), (.4f, .85f, .93f, 1f), (.7f, .6f, .8f, .95f), (1f, .25f, .45f, .75f)),
                Ramp((0f, .7f, .85f, .95f), (.5f, .92f, .96f, 1f), (1f, .5f, .7f, .85f)),
            };
            set._lava = new[]
            {
                Ramp((0f, .02f, .02f, .025f), (.5f, .06f, .05f, .05f), (1f, .18f, .14f, .12f)),
                Ramp((0f, .03f, .02f, .02f), (.6f, .09f, .06f, .05f), (1f, .22f, .15f, .1f)),
            };
            set._gas = new[]
            {
                Ramp((0f, .5f, .41f, .35f), (.19f, .98f, .96f, .55f), (.29f, .11f, .04f, .03f), (.35f, .19f, .24f, .18f), (.42f, .2f, .05f, .02f), (.67f, .62f, .7f, .44f), (.7f, .23f, .47f, .2f), (1f, 1f, 1f, 1f)), // Blender planet_0, 9 stops folded to the 8 a Gradient holds
                Ramp((0f, .6f, .45f, .3f), (.25f, .9f, .75f, .5f), (.5f, .55f, .35f, .22f), (.75f, .85f, .7f, .55f), (1f, .5f, .38f, .28f)),
                Ramp((0f, .2f, .3f, .5f), (.3f, .45f, .6f, .8f), (.55f, .15f, .25f, .45f), (.8f, .6f, .7f, .85f), (1f, .25f, .35f, .55f)),
            };
            set._moon = new[]
            {
                Ramp((0f, .19f, .19f, .2f), (.2f, .61f, .59f, .7f), (.51f, .22f, .22f, .22f), (.69f, .45f, .45f, .45f), (.83f, .58f, .58f, .58f), (1f, .2f, .2f, .2f)), // Blender moon_base
                Ramp((0f, .12f, .11f, .1f), (.4f, .32f, .3f, .28f), (.75f, .5f, .47f, .43f), (1f, .2f, .19f, .18f)),
            };
            set._ring = new[]
            {
                RingRamp((.38f, .39f, .3f, .19f, 0f), (.63f, .39f, .3f, .19f, 1f), (.96f, .11f, .13f, .13f, 1f)), // Blender planet_ring
                RingRamp((.3f, .7f, .8f, .9f, 0f), (.6f, .85f, .92f, 1f, 1f), (.95f, .5f, .62f, .75f, .8f)),
                RingRamp((.3f, .3f, .27f, .24f, 0f), (.6f, .5f, .45f, .38f, .9f), (.95f, .2f, .18f, .16f, .7f)),
            };
            set._star = new[]
            {
                Ramp((0f, .45f, .55f, 1f), (.5f, .7f, .8f, 1f), (1f, 1f, 1f, 1f)), // O
                Ramp((0f, .5f, .62f, 1f), (.5f, .78f, .86f, 1f), (1f, 1f, 1f, 1f)), // B
                Ramp((0f, .7f, .78f, 1f), (.5f, .92f, .95f, 1f), (1f, 1f, 1f, 1f)), // A
                Ramp((0f, .85f, .85f, .8f), (.5f, .98f, .96f, .9f), (1f, 1f, 1f, .98f)), // F
                Ramp((0f, .85f, .5f, .15f), (.5f, 1f, .78f, .35f), (1f, 1f, .95f, .75f)), // G
                Ramp((0f, .8f, .3f, .08f), (.5f, 1f, .55f, .2f), (1f, 1f, .8f, .5f)), // K
                Ramp((0f, .6f, .12f, .05f), (.5f, .95f, .32f, .12f), (1f, 1f, .6f, .35f)), // M
            };
            return set;
        }
        #endregion

        #region Private Methods
        private static Gradient Ramp(params (float pos, float r, float g, float b)[] stops)
        {
            var keys = new GradientColorKey[stops.Length];
            for (int i = 0; i < stops.Length; i++)
                keys[i] = new GradientColorKey(new Color(stops[i].r, stops[i].g, stops[i].b), stops[i].pos);
            return new Gradient { colorKeys = keys, alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }, mode = GradientMode.Blend };
        }

        private static Gradient RingRamp(params (float pos, float r, float g, float b, float a)[] stops)
        {
            var colors = new GradientColorKey[stops.Length];
            var alphas = new GradientAlphaKey[stops.Length];
            for (int i = 0; i < stops.Length; i++)
            {
                colors[i] = new GradientColorKey(new Color(stops[i].r, stops[i].g, stops[i].b), stops[i].pos);
                alphas[i] = new GradientAlphaKey(stops[i].a, stops[i].pos);
            }
            return new Gradient { colorKeys = colors, alphaKeys = alphas, mode = GradientMode.Blend };
        }
        #endregion
    }
}
