using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>A question that has to be answered before anything else can be used.</summary>
    public abstract class ModalUI : UIView
    {
        #region Inspector
        [SerializeField] private bool _closesOnBack = true;
        #endregion

        #region Properties
        /// <summary>Whether Esc dismisses it.</summary>
        public bool ClosesOnBack => _closesOnBack;
        #endregion
    }
}
