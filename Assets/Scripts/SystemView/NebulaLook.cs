using UnityEngine;
using Random = System.Random;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// A nebula's proportions and colour style, decided by its data seed. The NebulaVolume shader takes the same seed and places the
    /// cloud's points with it. Deterministic: changing the number or order of the draws changes every nebula in the game.
    /// </summary>
    public readonly struct NebulaLook
    {
        private static readonly int ShapeSeedId = Shader.PropertyToID("_ShapeSeed");
        private static readonly int ShapeParamsId = Shader.PropertyToID("_ShapeParams");

        private NebulaLook(Vector4 shape, double styleRoll)
        {
            Shape = shape;
            StyleRoll = styleRoll;
        }

        /// <summary>Spread, stretch, bend, turn in radians.</summary>
        public Vector4 Shape { get; }
        /// <summary>0 to just under 1: which of the nebula materials it uses.</summary>
        public double StyleRoll { get; }

        /// <summary>The look of the nebula with this data seed.</summary>
        public static NebulaLook FromSeed(int seed)
        {
            var random = new Random(seed);
            float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

            float angle = Range(0f, 2f * Mathf.PI);
            float spread = Range(0.55f, 1.27f);
            float stretch = Range(0.68f, 1.78f);
            float bend = Range(0.2f, 1.4f);
            return new NebulaLook(new Vector4(spread, stretch, bend, angle), random.NextDouble());
        }

        /// <summary>Which of this many colour styles the nebula uses.</summary>
        public int StyleIndex(int count) => (int)(StyleRoll * count);

        /// <summary>Gives a cloud the shape and colour of the nebula with this data seed. Styles must use the NebulaVolume shader.</summary>
        public static void Paint(Renderer cloud, int seed, Material[] styles)
        {
            NebulaLook look = FromSeed(seed);
            if (styles.Length > 0)
                cloud.sharedMaterial = styles[look.StyleIndex(styles.Length)];
            var block = new MaterialPropertyBlock();
            block.SetInteger(ShapeSeedId, seed);
            block.SetVector(ShapeParamsId, look.Shape);
            cloud.SetPropertyBlock(block);
        }
    }
}
