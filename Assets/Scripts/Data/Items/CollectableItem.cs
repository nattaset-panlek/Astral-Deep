namespace AstralDeep.Data
{
    /// <summary>Part of a set worth completing.</summary>
    public sealed class CollectableItem : Item
    {
        #region Properties
        public string Set { get; set; }
        public int SetSize { get; set; }
        #endregion
    }
}
