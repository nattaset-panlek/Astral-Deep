namespace AstralDeep.Data
{
    /// <summary>One system the pilot has been in.</summary>
    public sealed class SystemVisit
    {
        #region Properties
        public int System { get; set; }
        /// <summary>The latest arrival, format "o".</summary>
        public string LastUtcIso { get; set; }
        #endregion
    }
}
