using System;

namespace AstralDeep.MainMenu
{
    /// <summary>What <see cref="MainMenuPage"/> shows and what its entries do.</summary>
    public sealed class MainMenuData
    {
        #region Properties
        /// <summary>Pilot of the newest save, or null when there is none.</summary>
        public string LastPilot { get; set; }
        public Action Continue { get; set; }
        public Action NewGame { get; set; }
        public Action LoadGame { get; set; }
        public Action Settings { get; set; }
        public Action Quit { get; set; }
        #endregion
    }
}
