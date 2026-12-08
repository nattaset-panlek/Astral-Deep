namespace AstralDeep.Data
{
    /// <summary>Anything the player can own. Every kind has a price; each subclass adds its own data.</summary>
    public abstract class Item
    {
        #region Properties
        public string Id { get; set; }
        public string Type { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int Tier { get; set; }
        public double BasePrice { get; set; }
        /// <summary>Where it is kept: wallet, cargo, data, hangar, knowledge or contract.</summary>
        public string Storage { get; set; }
        public int CargoUnits { get; set; }
        public double MassT { get; set; }
        /// <summary>0 means no limit.</summary>
        public int MaxStack { get; set; }
        /// <summary>What using it does, or null.</summary>
        public ItemUse Use { get; set; }
        /// <summary>Has values that are not settled in the design documents.</summary>
        public bool Draft { get; set; }
        #endregion
    }
}
