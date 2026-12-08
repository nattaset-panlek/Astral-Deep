using System.Linq;
using AstralDeep.SystemView;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace AstralDeep.Editor
{
    /// <summary>Play mode menu that shows the example flight HUD targets.</summary>
    internal static class FlightHudPreviewMenu
    {
        private const string MenuPath = "Astral Deep/Preview Flight HUD Targets";

        [MenuItem(MenuPath)]
        private static void Preview()
        {
            SystemViewMode mode = SceneManager.GetActiveScene().GetRootGameObjects()
                .Select(root => root.GetComponent<SystemViewMode>())
                .FirstOrDefault(component => component != null);
            mode?.ToggleHudPreview();
        }

        [MenuItem(MenuPath, true)]
        private static bool CanPreview() => EditorApplication.isPlaying;
    }
}
