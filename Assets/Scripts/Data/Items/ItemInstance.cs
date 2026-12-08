using System.Collections.Generic;
using Newtonsoft.Json;

namespace AstralDeep.Data
{
    /// <summary>Something the player has: which item, and how many. What it is stays in <see cref="ItemDatabase"/>.</summary>
    public sealed class ItemInstance
    {
        #region Properties
        /// <summary>Unique in one save, from 1. 0 is something that is not kept, like money.</summary>
        public int InstanceId { get; set; }
        public string ItemId { get; set; }
        public int Quantity { get; set; }

        // The rest belongs to ships only and is null on anything else.
        /// <summary>Hull left.</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? HullPoints { get; set; }
        /// <summary>Modules fitted to this ship.</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<ItemInstance> Modules { get; set; }
        /// <summary>This ship's cargo hold.</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<ItemInstance> Cargo { get; set; }
        #endregion
    }
}
