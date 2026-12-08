#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AstralDeep.Core
{
    /// <summary>Editor only: pressing Play on a content scene brings Boot in, so unsaved values can be tried.</summary>
    internal static class EditorBootLoader
    {
        private const string BootScene = "Boot";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void LoadBoot()
        {
            string active = SceneManager.GetActiveScene().name;
            bool isContent = active == nameof(ContentScene.Game) || active == nameof(ContentScene.MainMenu);
            if (isContent && !SceneManager.GetSceneByName(BootScene).IsValid())
                SceneManager.LoadScene(BootScene, LoadSceneMode.Additive);
        }
    }
}
#endif
