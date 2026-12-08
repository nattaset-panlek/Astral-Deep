using System;
using AstralDeep.Core;

namespace AstralDeep.UI
{
    /// <summary>What <see cref="SettingsWindow"/> works on.</summary>
    public sealed class SettingsContext
    {
        #region Properties
        public SettingsStore Store { get; set; }
        public KeyCapture Capture { get; set; }
        /// <summary>Opens a question above the window.</summary>
        public Action<ConfirmData> Ask { get; set; }
        #endregion
    }
}
