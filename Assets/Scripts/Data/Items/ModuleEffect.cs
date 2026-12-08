namespace AstralDeep.Data
{
    /// <summary>One change a module makes to a ship stat.</summary>
    public sealed class ModuleEffect
    {
        #region Properties
        public string Stat { get; set; }
        /// <summary>add, multiply or set.</summary>
        public string Mode { get; set; }
        public double Value { get; set; }
        #endregion
    }
}
