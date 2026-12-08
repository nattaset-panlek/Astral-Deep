using System.Linq;
using UnityEditor;

namespace AstralDeep.Editor
{
    /// <summary>Syncs the skin table by itself whenever a skin texture is added, moved or removed.</summary>
    internal sealed class ShipSkinWatcher : AssetPostprocessor
    {
        #region Unity Lifecycle
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            // Only textures count, so writing the table does not start it again.
            bool isSkinChange = imported.Concat(deleted).Concat(moved).Concat(movedFrom)
                .Any(path => path.StartsWith(ShipSkinSync.SkinFolder + "/") && path.EndsWith(".png"));
            if (isSkinChange)
                EditorApplication.delayCall += ShipSkinSync.Sync;
        }
        #endregion
    }
}
