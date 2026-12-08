using AstralDeep.UI;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Editor
{
    /// <summary>Re-tints the open scene and prefab stage when the default palette is edited.</summary>
    [InitializeOnLoad]
    internal static class PaletteEditorRefresher
    {
        private const string PalettePath = "Assets/AstralDeep/UI/Settings/UIPalette_Default.asset";

        static PaletteEditorRefresher()
        {
            EditorApplication.delayCall += () =>
            {
                var palette = AssetDatabase.LoadAssetAtPath<UIPalette>(PalettePath);
                if (palette != null)
                    palette.Changed += () => EditorApplication.delayCall += Refresh;
            };
        }

        private static void Refresh()
        {
            foreach (PaletteTint tint in Resources.FindObjectsOfTypeAll<PaletteTint>())
            {
                if (!EditorUtility.IsPersistent(tint))
                    tint.Refresh();
            }
        }
    }
}
