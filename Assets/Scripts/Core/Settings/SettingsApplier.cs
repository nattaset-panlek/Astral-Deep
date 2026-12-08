using System;
using UnityEngine;

namespace AstralDeep.Core
{
    /// <summary>Hands the display and sound choices to Unity.</summary>
    public sealed class SettingsApplier
    {
        #region State
        // In the Editor these are project settings: they are put back when Play ends.
        private readonly int _quality = QualitySettings.GetQualityLevel();
        private readonly int _vSync = QualitySettings.vSyncCount;
        private readonly int _frameRate = Application.targetFrameRate;
        private readonly float _volume = AudioListener.volume;
        #endregion

        #region Public API
        /// <summary>Applies display and sound; resolution and window mode only in a build.</summary>
        public void Apply(GameSettings settings)
        {
            int level = Array.IndexOf(QualitySettings.names, settings.Quality == "High" ? "PC" : settings.Quality);
            if (level >= 0 && level != QualitySettings.GetQualityLevel())
                QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = settings.VSync ? 1 : 0;
            Application.targetFrameRate = settings.FrameLimit > 0 ? settings.FrameLimit : -1;
            // shortcut: only Master does anything; the other three wait for an audio mixer.
            AudioListener.volume = Mathf.Clamp01(settings.Master);

            if (Application.isEditor)
                return;

            FullScreenMode mode = settings.WindowMode == 0 ? FullScreenMode.ExclusiveFullScreen
                : settings.WindowMode == 2 ? FullScreenMode.Windowed
                : FullScreenMode.FullScreenWindow;
            int width = settings.Width > 0 ? settings.Width : Screen.width;
            int height = settings.Height > 0 ? settings.Height : Screen.height;
            if (mode != Screen.fullScreenMode || width != Screen.width || height != Screen.height)
                Screen.SetResolution(width, height, mode);
        }

        /// <summary>Puts the Editor's own values back.</summary>
        public void Restore()
        {
            if (!Application.isEditor)
                return;

            QualitySettings.SetQualityLevel(_quality, true);
            QualitySettings.vSyncCount = _vSync;
            Application.targetFrameRate = _frameRate;
            AudioListener.volume = _volume;
        }
        #endregion
    }
}
