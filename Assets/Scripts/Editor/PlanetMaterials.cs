using System;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Editor
{
    /// <summary>
    /// The planet and star materials in SystemView/Materials/Planet. Their style values are tuned by hand in the Inspector,
    /// so an existing material is only loaded, never written to; a missing one is created with the shader's defaults.
    /// </summary>
    internal static class PlanetMaterials
    {
        private const string Parent = "Assets/AstralDeep/SystemView/Materials";
        private const string Folder = Parent + "/Planet";

        /// <summary>name is both the material file and the shader (AstralDeep/name).</summary>
        public static Material Get(string name)
        {
            string path = $"{Folder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder(Parent, "Planet");
            Shader shader = Shader.Find("AstralDeep/" + name) ?? throw new InvalidOperationException($"Missing shader AstralDeep/{name}.");
            var material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
