using System.Collections.Generic;

namespace AstralDeep.Data
{
    /// <summary>What one kind of ship looks like and can do: a row of Ship.json, with the same id as its item.</summary>
    public sealed class ShipDefinition
    {
        #region Properties
        public string Id { get; set; }
        /// <summary>Asset address of the model.</summary>
        public string Mesh { get; set; }
        public ShipTextures Textures { get; set; } = new ShipTextures();
        /// <summary>Colour like #FF8800.</summary>
        public string WindowColor { get; set; }
        public int HullPoints { get; set; }
        public ShipFlight Flight { get; set; } = new ShipFlight();
        /// <summary>How many modules of each slot kind fit.</summary>
        public Dictionary<string, int> Slots { get; set; } = new Dictionary<string, int>();
        public List<string> StarterModules { get; set; } = new List<string>();
        #endregion
    }
}
