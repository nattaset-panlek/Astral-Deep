using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace AstralDeep.Editor
{
    /// <summary>
    /// Bakes the tiling 3D noise every nebula shares: R warped cloud, G cell distance (cavities), B cell walls (filaments), A fine dust.
    /// Each nebula reads it from its own offset and rotation, so one texture is enough.
    /// </summary>
    internal static class NebulaNoiseBaker
    {
        private const string Path = "Assets/AstralDeep/SystemView/Textures/NebulaNoise.asset";
        private const int Size = 64;
        private const float Seed = 17.42f;

        [MenuItem("Astral Deep/Bake Nebula Noise")]
        public static void Bake()
        {
            var pixels = new Color32[Size * Size * Size];
            Parallel.For(0, Size, z =>
            {
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                        pixels[(z * Size + y) * Size + x] = Voxel(new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) / Size);
                }
            });

            var texture = AssetDatabase.LoadAssetAtPath<Texture3D>(Path);
            bool isNew = texture == null;
            if (isNew)
                texture = new Texture3D(Size, Size, Size, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.None); // data, not colour: no sRGB
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels);
            texture.Apply(false);
            if (isNew)
                AssetDatabase.CreateAsset(texture, Path);
            EditorUtility.SetDirty(texture);
            AssetDatabase.SaveAssetIfDirty(texture);
        }

        private static Color32 Voxel(Vector3 p)
        {
            Vector3 warp = new Vector3(
                Fbm(p + new Vector3(0.11f, 0.27f, 0.43f), 4f),
                Fbm(p + new Vector3(0.67f, 0.19f, 0.81f), 4f),
                Fbm(p + new Vector3(0.31f, 0.73f, 0.17f), 4f)) - Vector3.one * 0.5f;
            Vector2 large = Worley(Frac(p + warp * 0.08f), 5f);
            Vector2 small = Worley(Frac(p + warp * 0.12f), 10f);
            float wallLarge = 1f - Mathf.SmoothStep(0f, 1f, large.y / 0.26f);
            float wallSmall = 1f - Mathf.SmoothStep(0f, 1f, small.y / 0.24f);
            return new Color(
                Fbm(Frac(p + warp * 0.18f), 4f),
                Mathf.Clamp01(large.x * 0.65f + small.x * 0.45f),
                Mathf.Clamp01(wallLarge * 0.68f + wallSmall * 0.52f),
                Fbm(p + new Vector3(0.53f, 0.17f, 0.79f), 12f));
        }

        private static float Fbm(Vector3 p, float frequency)
        {
            float sum = 0f, amplitude = 0.52f;
            for (int i = 0; i < 4; i++, frequency *= 2f, amplitude *= 0.48f)
                sum += amplitude * ValueNoise(p * frequency, frequency);
            return Mathf.Clamp01(sum);
        }

        private static float ValueNoise(Vector3 p, float period)
        {
            Vector3 cell = Floor(p);
            Vector3 f = p - cell;
            float u = f.x * f.x * (3f - 2f * f.x), v = f.y * f.y * (3f - 2f * f.y), w = f.z * f.z * (3f - 2f * f.z);
            float Corner(float x, float y, float z) => Hash(Wrap(cell + new Vector3(x, y, z), period) + Vector3.one * (Seed * 0.13f)).x;
            float Plane(float z) => Mathf.Lerp(Mathf.Lerp(Corner(0, 0, z), Corner(1, 0, z), u), Mathf.Lerp(Corner(0, 1, z), Corner(1, 1, z), u), v);
            return Mathf.Lerp(Plane(0), Plane(1), w);
        }

        /// <summary>Distance to the nearest cell point, and how much farther the second one is.</summary>
        private static Vector2 Worley(Vector3 uvw, float period)
        {
            Vector3 p = uvw * period;
            Vector3 cell = Floor(p);
            Vector3 f = p - cell;
            float first = 8f, second = 8f;
            for (int z = -1; z <= 1; z++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        var offset = new Vector3(x, y, z);
                        Vector3 point = Hash(Wrap(cell + offset, period) + new Vector3(0.17f, 0.29f, 0.41f) * Seed);
                        float distance = (offset + point - f).sqrMagnitude;
                        if (distance < first)
                            (first, second) = (distance, first);
                        else if (distance < second)
                            second = distance;
                    }
                }
            }
            float nearest = Mathf.Sqrt(first);
            return new Vector2(Mathf.Clamp01(nearest), Mathf.Clamp01(Mathf.Sqrt(second) - nearest));
        }

        private static Vector3 Hash(Vector3 p)
        {
            p = Frac(Vector3.Scale(p, new Vector3(0.1031f, 0.1030f, 0.0973f)));
            p += Vector3.one * (p.x * (p.y + 33.33f) + p.y * (p.x + 33.33f) + p.z * (p.z + 33.33f));
            return Frac(new Vector3((p.x + p.y) * p.z, (p.x + p.x) * p.y, (p.y + p.x) * p.x));
        }

        private static Vector3 Floor(Vector3 p) => new Vector3(Mathf.Floor(p.x), Mathf.Floor(p.y), Mathf.Floor(p.z));

        private static Vector3 Frac(Vector3 p) => p - Floor(p);

        /// <summary>Whole cell numbers into 0..period, also from below zero, so the noise tiles.</summary>
        private static Vector3 Wrap(Vector3 cell, float period) => cell - Floor(cell / period) * period;
    }
}
