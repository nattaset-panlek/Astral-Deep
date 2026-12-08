namespace AstralDeep.Data
{
    /// <summary>Unlocks a crafting recipe.</summary>
    public sealed class BlueprintItem : Item
    {
        #region Properties
        public string Recipe { get; set; }
        /// <summary>How it is obtained: start, shop or discovery.</summary>
        public string Unlock { get; set; }
        #endregion
    }
}
