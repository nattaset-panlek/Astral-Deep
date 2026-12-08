using System.Collections.Generic;

namespace AstralDeep.Data
{
    /// <summary>What the pilot owns, as the save keeps it. Change it through Core, which knows the rules.</summary>
    public sealed class Inventory
    {
        #region Properties
        /// <summary>The hangar: ships (each with its modules and cargo), looks and blueprints.</summary>
        public List<ItemInstance> Items { get; set; } = new List<ItemInstance>();
        /// <summary>What is left at each station, by station id.</summary>
        public Dictionary<string, List<ItemInstance>> Stations { get; set; } = new Dictionary<string, List<ItemInstance>>();
        /// <summary>Ids are never reused.</summary>
        public int NextInstanceId { get; set; } = 1;
        #endregion
    }
}
