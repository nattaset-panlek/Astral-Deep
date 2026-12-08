using AstralDeep.UI;
using TMPro;
using UnityEngine;

namespace AstralDeep.GalaxyMap
{
    /// <summary>The name beside a star. Its look is the prefab's: one variant each for here, destination and marked.</summary>
    [DisallowMultipleComponent]
    public sealed class GalaxyNameMark : MonoBehaviour
    {
        #region Inspector
        [SerializeField, Tooltip("Used unless a lane leaves the star to the right.")]
        private TMP_Text _right;
        [SerializeField] private TMP_Text _left;
        #endregion

        #region State
        private Vector3 _star;
        private Vector3 _lane;
        #endregion

        #region Public API
        /// <summary>Names a star. The name goes to the side away from the lane point; pass the star itself for none.</summary>
        public void Bind(string label, Vector3 star, Vector3 lane)
        {
            name = label;
            _right.text = _left.text = label;
            _star = star;
            _lane = lane;
        }

        /// <summary>Follows the star. False: it is out of view.</summary>
        public bool Place(RectTransform canvas, Camera view)
        {
            bool isVisible = FlightHudStyle.TryPlace((RectTransform)transform, canvas, view, _star, Vector2.zero);
            gameObject.SetActive(isVisible);
            if (!isVisible)
                return false;

            bool isLeft = view.WorldToScreenPoint(_lane).x > view.WorldToScreenPoint(_star).x + 1f;
            _left.gameObject.SetActive(isLeft);
            _right.gameObject.SetActive(!isLeft);
            return true;
        }

        /// <summary>Screen area of the name in use.</summary>
        public Rect NameArea()
        {
            RectTransform text = (_left.gameObject.activeSelf ? _left : _right).rectTransform;
            Vector2 min = text.TransformPoint(text.rect.min);
            Vector2 max = text.TransformPoint(text.rect.max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>Hides only the name; the symbol stays.</summary>
        public void ShowName(bool isShown) => _left.enabled = _right.enabled = isShown;
        #endregion
    }
}
