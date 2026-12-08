using System;

namespace AstralDeep.UI
{
    /// <summary>One question for <see cref="ConfirmModal"/>.</summary>
    public sealed class ConfirmData
    {
        #region Properties
        public string Title { get; set; }
        public string Message { get; set; }
        public string Cancel { get; set; } = "Cancel";
        public string Confirm { get; set; } = "OK";
        public Action OnConfirm { get; set; }
        #endregion
    }
}
