using System;
using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.SystemView
{
    /// <summary>Editable flight context menu. Sends command intents to the owning mode.</summary>
    [DisallowMultipleComponent]
    public sealed class FlightCommandMenu : MonoBehaviour
    {
        #region Inspector

        [SerializeField] private RectTransform _canvas;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private Button _approach;
        [SerializeField] private Button _orbit;
        [SerializeField] private Button _warp;
        [SerializeField] private Button _jump;
        [SerializeField] private Button _focus;
        [SerializeField] private Button _stop;
        [SerializeField] private TMP_Text _stopLabel;
        [SerializeField] private Vector2 _pointerOffset = new Vector2(8f, -14f);

        #endregion

        #region Properties

        /// <summary>Whether the context menu is open.</summary>
        public bool IsOpen => _panel.gameObject.activeSelf;

        #endregion

        #region Events

        /// <summary>Raised when an item is activated.</summary>
        public event Action<FlightCommand> CommandRequested;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _approach.onClick.AddListener(() => Choose(FlightCommand.Approach));
            _orbit.onClick.AddListener(() => Choose(FlightCommand.Orbit));
            _warp.onClick.AddListener(() => Choose(FlightCommand.Warp));
            _focus.onClick.AddListener(() => Choose(FlightCommand.Focus));
            _jump.onClick.AddListener(() => Choose(FlightCommand.Jump));
            _stop.onClick.AddListener(() => Choose(FlightCommand.Stop));
            Hide();
        }

        #endregion

        #region Public API

        /// <summary>Opens next to the pointer with the commands the target allows; target is null for empty space.</summary>
        public void Show(Vector2 point, string title, SpaceObject target, bool isAligning, bool isWarping)
        {
            _approach.gameObject.SetActive(!isWarping && (target == null || target.Allows(FlightCommand.Approach)));
            _orbit.gameObject.SetActive(!isWarping && (target == null || target.Allows(FlightCommand.Orbit)));
            _warp.gameObject.SetActive(!isWarping && target != null && target.Allows(FlightCommand.Warp));
            _focus.gameObject.SetActive(target != null && target.Allows(FlightCommand.Focus));
            _jump.gameObject.SetActive(!isWarping && target is JumpPoint);
            _stop.gameObject.SetActive(true);
            _stopLabel.text = isAligning ? "Cancel warp" : isWarping ? "Exit warp" : "Stop ship";
            Open(point, title);
        }

        /// <summary>Opens for a target in a system that is only looked at: there is no ship to command.</summary>
        public void ShowFocusOnly(Vector2 point, string title)
        {
            foreach (Button command in new[] { _approach, _orbit, _warp, _jump, _stop })
                command.gameObject.SetActive(false);
            _focus.gameObject.SetActive(true);
            Open(point, title);
        }

        /// <summary>Tests the visible menu boundary for click dismissal.</summary>
        public bool Contains(Vector2 point) => IsOpen && RectTransformUtility.RectangleContainsScreenPoint(_panel, point);

        /// <summary>Closes the menu.</summary>
        public void Hide() => _panel.gameObject.SetActive(false);

        #endregion

        #region Private Methods

        private void Open(Vector2 point, string title)
        {
            _title.text = title;
            _panel.gameObject.SetActive(true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, point, null, out Vector2 position);
            _panel.anchoredPosition = position - new Vector2(_canvas.rect.xMin, _canvas.rect.yMax) + _pointerOffset;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_panel);
            FlightHudStyle.KeepInside(_panel, _canvas);
        }

        private void Choose(FlightCommand command)
        {
            Hide();
            CommandRequested?.Invoke(command);
        }

        #endregion
    }
}

