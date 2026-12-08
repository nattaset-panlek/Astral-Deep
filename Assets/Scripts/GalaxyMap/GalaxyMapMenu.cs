using System;
using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.GalaxyMap
{
    /// <summary>Right-click menu of a system, on the map and in the Navigator.</summary>
    [DisallowMultipleComponent]
    public sealed class GalaxyMapMenu : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private Button _showRoute;
        [SerializeField] private Button _setDestination;
        [SerializeField] private Button _view;
        [SerializeField] private Button _mark;
        [SerializeField] private TMP_Text _markLabel;
        [SerializeField] private Vector2 _pointerOffset = new Vector2(8f, -8f);
        #endregion

        #region State
        private int _system;
        #endregion

        #region Properties
        public bool IsOpen => gameObject.activeSelf;
        #endregion

        #region Public API
        /// <summary>Each action gets the system the menu was opened for. Call once.</summary>
        public void Bind(Action<int> showRoute, Action<int> setDestination, Action<int> view, Action<int> toggleMark)
        {
            Wire(_showRoute, showRoute);
            Wire(_setDestination, setDestination);
            Wire(_view, view);
            Wire(_mark, toggleMark);
            Hide();
        }

        /// <summary>Opens next to the pointer.</summary>
        public void Show(Vector2 point, RectTransform canvas, int system, bool isHere, bool isMarked)
        {
            _system = system;
            _showRoute.gameObject.SetActive(!isHere);
            _setDestination.gameObject.SetActive(!isHere);
            _markLabel.text = isMarked ? "Remove mark" : "Mark";

            var panel = (RectTransform)transform;
            gameObject.SetActive(true);
            panel.SetAsLastSibling();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, point, null, out Vector2 position);
            panel.anchoredPosition = position - new Vector2(canvas.rect.xMin, canvas.rect.yMax) + _pointerOffset;
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            FlightHudStyle.KeepInside(panel, canvas);
        }

        public bool Contains(Vector2 point) => IsOpen && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, point);

        public void Hide() => gameObject.SetActive(false);
        #endregion

        #region Private Methods
        private void Wire(Button button, Action<int> action) => button.onClick.AddListener(() =>
        {
            Hide();
            action(_system);
        });
        #endregion
    }
}
