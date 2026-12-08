namespace AstralDeep.Data
{
    /// <summary>Money.</summary>
    public sealed class CurrencyItem : Item
    {
        #region Properties
        public string Symbol { get; set; }
        public double StartingAmount { get; set; }
        #endregion
    }
}
