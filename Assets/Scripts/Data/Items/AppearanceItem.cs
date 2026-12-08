using System.Collections.Generic;

namespace AstralDeep.Data
{
    /// <summary>A look of one ship: its textures are in Skins/&lt;ship&gt;/&lt;variant&gt;/.</summary>
    public sealed class AppearanceItem : Item
    {
        #region Constants
        /// <summary>File name (without .png) of the hull colour.</summary>
        public const string BaseFile = "Base";

        /// <summary>File name (without .png) of the decoration layer.</summary>
        public const string DecorationFile = "Decoration";

        /// <summary>The variant a ship comes with.</summary>
        public const string DefaultVariant = "Default";
        #endregion

        #region Properties
        public AppearanceKind Kind { get; set; }
        public string Ship { get; set; }
        public string Variant { get; set; }
        /// <summary>Colour multiplied onto the decoration layer; white leaves it as painted.</summary>
        public string Tint { get; set; } = "#FFFFFF";
        /// <summary>Textures found in the folder. Written by the sync menu, not by hand.</summary>
        public List<string> Files { get; set; } = new List<string>();
        /// <summary>"S01/RustRed", the way the game names a look.</summary>
        public string Key => $"{Ship}/{Variant}";
        #endregion

        #region Public API
        /// <summary>Asset address of one texture. "Skins" is the addressable folder.</summary>
        public static string AddressOf(string key, string file) => $"Skins/{key}/{file}.png";
        #endregion
    }
}
