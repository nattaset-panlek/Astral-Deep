using System.Collections.Generic;

namespace AstralDeep.Data
{
    /// <summary>Fitted into a ship slot.</summary>
    public sealed class ModuleItem : Item
    {
        #region Properties
        public string Slot { get; set; }
        public List<ModuleEffect> Effects { get; set; } = new List<ModuleEffect>();
        #endregion
    }
}
