using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>A floating window. Several can be open; the focused one is drawn on top.</summary>
    public abstract class WindowUI : UIView
    {
        #region Inspector
        [SerializeField, Tooltip("The × on the title bar.")]
        private Button _close;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (_close != null)
                _close.onClick.AddListener(Close);
        }
        #endregion
    }
}
