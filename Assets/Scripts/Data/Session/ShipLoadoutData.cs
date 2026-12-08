namespace AstralDeep.Data
{
    /// <summary>The ship the pilot flies.</summary>
    public sealed class ShipLoadoutData
    {
        #region Properties
        /// <summary>Item id of the ship being flown, e.g. SHIP_S01. A new pilot's choice of starter.</summary>
        public string ShipId { get; set; }

        /// <summary>Which owned ship that is; 0 until it is in the inventory.</summary>
        public int ShipInstanceId { get; set; }
        #endregion
    }
}
