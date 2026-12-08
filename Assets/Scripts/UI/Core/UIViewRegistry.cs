using System.Collections.Generic;
using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>Every view that can be opened. The view's type is the key.</summary>
    [CreateAssetMenu(menuName = "Astral Deep/UI/View Registry")]
    public sealed class UIViewRegistry : ScriptableObject
    {
        #region Inspector
        [SerializeField] private List<UIViewEntry> _entries = new List<UIViewEntry>();
        #endregion

        #region Public API
        /// <summary>The entry whose prefab is a <typeparamref name="T"/>, or null.</summary>
        public UIViewEntry Find<T>() where T : UIView => _entries.Find(entry => entry.Prefab is T);
        #endregion
    }
}
