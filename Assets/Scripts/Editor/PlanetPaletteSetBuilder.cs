using System.IO;
using AstralDeep.SystemView;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Editor
{
    /// <summary>Makes SystemView/Palettes/PlanetPaletteSet.asset from the built-in default palettes. Never overwrites: edit the asset by hand afterwards.</summary>
    internal static class PlanetPaletteSetBuilder
    {
        public const string AssetPath = "Assets/AstralDeep/SystemView/Palettes/PlanetPaletteSet.asset";

        [MenuItem("Astral Deep/Create Planet Palette Set")]
        public static PlanetPaletteSet CreateIfMissing()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PlanetPaletteSet>(AssetPath);
            if (existing != null)
                return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            PlanetPaletteSet set = PlanetPaletteSet.CreateDefault();
            AssetDatabase.CreateAsset(set, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Created {AssetPath}.");
            return set;
        }
    }
}
