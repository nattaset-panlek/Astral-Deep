using System;
using System.Collections.Generic;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Bakes gradients into 256x1 linear ramp textures the shaders sample, one texture per palette and colour jitter, shared
    /// by every body that uses it. Owns its textures: call <see cref="Dispose"/> when done (the builder does when it is destroyed).
    /// </summary>
    public sealed class PlanetRampCache : IDisposable
    {
        #region Constants
        public const int Width = 256;
        private const int KindBiome = 0;
        private const int KindRing = 8;
        private const int KindStar = 9;
        #endregion

        #region State
        private readonly Dictionary<long, Texture2D> _cache = new Dictionary<long, Texture2D>();
        #endregion

        #region Properties
        /// <summary>How many different ramps are baked right now.</summary>
        public int Count => _cache.Count;
        #endregion

        #region Public API
        /// <summary>The surface ramp for a planet's look.</summary>
        public Texture2D GetSurface(PlanetPaletteSet set, in PlanetLook look)
        {
            Gradient[] palettes = set.ForBiome(look.Biome);
            return Get(palettes, KindBiome + (int)look.Biome, look.PaletteIndex, look.HueJitter, look.SatJitter, look.ValJitter);
        }

        /// <summary>The ring ramp for a planet's look (alpha holds the ring opacity profile).</summary>
        public Texture2D GetRing(PlanetPaletteSet set, in PlanetLook look)
        {
            return Get(set.Rings, KindRing, look.RingPaletteIndex, 0f, 0f, 0f);
        }

        /// <summary>The surface ramp for a star.</summary>
        public Texture2D GetStar(PlanetPaletteSet set, in StarLook look)
        {
            return Get(set.Stars, KindStar, look.ClassIndex, 0f, 0f, 0f);
        }

        /// <summary>Destroys every baked texture.</summary>
        public void Dispose()
        {
            foreach (Texture2D texture in _cache.Values)
            {
                if (texture == null)
                    continue;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(texture);
                else
                    UnityEngine.Object.DestroyImmediate(texture);
            }
            _cache.Clear();
        }
        #endregion

        #region Private Methods
        private Texture2D Get(Gradient[] palettes, int kind, int index, float hue, float sat, float val)
        {
            if (palettes == null || palettes.Length == 0)
                throw new InvalidOperationException("The palette set has no palettes for this kind.");
            index = Mathf.Clamp(index, 0, palettes.Length - 1);

            // Jitter is quantised to 0.01 so near-identical colours share one texture.
            int qh = Mathf.RoundToInt(hue * 100f) + 50, qs = Mathf.RoundToInt(sat * 100f) + 50, qv = Mathf.RoundToInt(val * 100f) + 50;
            long key = ((((long)kind * 64 + index) * 128 + qh) * 128 + qs) * 128 + qv;
            if (_cache.TryGetValue(key, out Texture2D cached) && cached != null)
                return cached;

            var texture = new Texture2D(Width, 1, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "PlanetRamp" };
            for (int x = 0; x < Width; x++)
                texture.SetPixel(x, 0, Jitter(palettes[index].Evaluate(x / (Width - 1f)), qh * 0.01f - 0.5f, qs * 0.01f - 0.5f, qv * 0.01f - 0.5f));
            texture.Apply(false, false);
            _cache[key] = texture;
            return texture;
        }

        private static Color Jitter(Color color, float hue, float sat, float val)
        {
            if (hue == 0f && sat == 0f && val == 0f)
                return color;
            Color.RGBToHSV(color, out float h, out float s, out float v);
            Color result = Color.HSVToRGB(Mathf.Repeat(h + hue, 1f), Mathf.Clamp01(s * (1f + sat)), Mathf.Max(0f, v * (1f + val)));
            result.a = color.a;
            return result;
        }
        #endregion
    }
}
