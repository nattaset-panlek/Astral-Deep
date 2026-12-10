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
        /// <summary>Which docks take it: S, M or L.</summary>
        public string DockSize { get; set; } = "S";
        /// <summary>Longest lane an empty, unmodified hull jumps, in galaxy map units.</summary>
        public float JumpRange { get; set; }
        /// <summary>Tonnes of the hull itself; cargo on top shortens the jump.</summary>
        public float DryMassT { get; set; }
        public ShipFlight Flight { get; set; } = new ShipFlight();
        /// <summary>One per engine nozzle.</summary>
        public List<ShipThruster> Thrusters { get; set; } = new List<ShipThruster>();
        /// <summary>How many modules of each slot kind fit.</summary>
        public Dictionary<string, int> Slots { get; set; } = new Dictionary<string, int>();
        public List<string> StarterModules { get; set; } = new List<string>();
        #endregion
    }
}
