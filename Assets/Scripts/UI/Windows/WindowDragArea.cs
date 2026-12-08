using UnityEngine;
using UnityEngine.EventSystems;

namespace AstralDeep.UI
{
    /// <summary>Sits on a title bar and drags its window; the title bar cannot leave the window layer.</summary>
    public sealed class WindowDragArea : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        #region State
        private RectTransform _window;
        private Vector2 _grabOffset;
        #endregion

        #region Public API
        /// <summary>Remembers where the window was grabbed.</summary>
        public void OnBeginDrag(PointerEventData eventData)
        {
            _window = (RectTransform)GetComponentInParent<WindowUI>().transform;
            _grabOffset = (Vector2)_window.localPosition - PointerInLayer(eventData);
        }

        /// <summary>Moves the window with the pointer.</summary>
        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            var layer = (RectTransform)_window.parent;
            _window.localPosition = PointerInLayer(eventData) + _grabOffset;

            Bounds bar = RectTransformUtility.CalculateRelativeRectTransformBounds(layer, transform);
            Rect area = layer.rect;
            _window.localPosition += new Vector3(
                Mathf.Max(0f, area.xMin - bar.min.x) - Mathf.Max(0f, bar.max.x - area.xMax),
                Mathf.Max(0f, area.yMin - bar.min.y) - Mathf.Max(0f, bar.max.y - area.yMax));
        }
        #endregion

        #region Private Methods
        private Vector2 PointerInLayer(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)_window.parent, eventData.position, eventData.pressEventCamera, out Vector2 point);
            return point;
        }
        #endregion
    }
}
