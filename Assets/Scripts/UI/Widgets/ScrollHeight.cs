using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>Makes a scroll list as tall as its rows, up to a limit; from there on it scrolls.</summary>
    [ExecuteAlways, RequireComponent(typeof(ScrollRect))]
    public sealed class ScrollHeight : UIBehaviour, ILayoutElement
    {
        #region Inspector
        [SerializeField, Min(0f)] private float _maxHeight = 320f;
        #endregion

        #region Properties
        public float minWidth => -1f;
        public float preferredWidth => -1f;
        public float flexibleWidth => -1f;
        public float minHeight => preferredHeight;
        public float preferredHeight => Mathf.Min(_maxHeight, LayoutUtility.GetPreferredHeight(GetComponent<ScrollRect>().content));
        public float flexibleHeight => -1f;
        // Over the ScrollRect's own answer, which is "no opinion".
        public int layoutPriority => 1;
        #endregion

        #region Public API
        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
        #endregion
    }
}
