using System.Collections.Generic;

namespace AstralDeep.Core
{
    /// <summary>What the player chose in Settings; the same for every pilot.</summary>
    public sealed class GameSettings
    {
        #region Properties
        /// <summary>0 fullscreen, 1 borderless, 2 windowed.</summary>
        public int WindowMode { get; set; } = 1;
        /// <summary>0 leaves the screen as it is.</summary>
        public int Width { get; set; }
        public int Height { get; set; }
        /// <summary>Low, Medium or High.</summary>
        public string Quality { get; set; } = "High";
        public bool VSync { get; set; } = true;
        /// <summary>Frames per second; 0 is unlimited. No effect while VSync is on.</summary>
        public int FrameLimit { get; set; }
        public float Master { get; set; } = 1f;
        public float Music { get; set; } = 1f;
        public float Effects { get; set; } = 1f;
        public float Interface { get; set; } = 1f;
        public bool ShipReadoutPinned { get; set; }
        /// <summary>Percent.</summary>
        public int UiScale { get; set; } = 100;
        /// <summary>Only the keys the player changed: binding id to control path.</summary>
        public Dictionary<string, string> Keys { get; set; } = new Dictionary<string, string>();
        #endregion
    }
}
