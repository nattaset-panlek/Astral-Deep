namespace AstralDeep.Core
{
    /// <summary>One key the player may change.</summary>
    public sealed class KeyBinding
    {
        #region Properties
        public string Id { get; }
        public string Label { get; }
        public string DefaultPath { get; }
        #endregion

        #region Construction
        public KeyBinding(string id, string label, string defaultPath)
        {
            Id = id;
            Label = label;
            DefaultPath = defaultPath;
        }
        #endregion
    }
}
