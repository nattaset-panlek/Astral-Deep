namespace AstralDeep.Data
{
    /// <summary>Something traded and crafted with.</summary>
    public sealed class ResourceItem : Item
    {
        #region Properties
        public string Family { get; set; }
        public int MinTechnology { get; set; }
        public bool CanRefinePurity { get; set; }
        #endregion
    }
}
