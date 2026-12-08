using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>The one way to show an input: a key or mouse icon, then the verb. Used instead of "[G] Verb" text.</summary>
    [DisallowMultipleComponent]
    public sealed class KeyHint : MonoBehaviour
    {
        #region Constants

        public const string LeftMouse = "LMB";
        public const string MiddleMouse = "MMB";
        public const string RightMouse = "RMB";

        #endregion

        #region Inspector

        [SerializeField] private Image _key;
        [SerializeField] private TMP_Text _keyLabel;
        [SerializeField] private Image _mouse;
        [SerializeField, Tooltip("Drawn over the mouse: the button to press.")]
        private Image _mouseButton;
        [SerializeField] private TMP_Text _verb;
        [SerializeField] private Sprite _leftMouse;
        [SerializeField] private Sprite _middleMouse;
        [SerializeField] private Sprite _rightMouse;

        [Header("Key colors")]
        [SerializeField] private Color _face = FlightHudStyle.KeyFace;
        [SerializeField, Tooltip("Face of the active choice, such as the chosen landing distance.")]
        private Color _activeFace = FlightHudStyle.Accent;

        #endregion

        #region Public API

        /// <summary>Shows a key name or one of the mouse constants; an empty key hides the hint, an empty verb leaves only the icon.</summary>
        public void Show(string key, string verb, bool isActive = false)
        {
            gameObject.SetActive(!string.IsNullOrEmpty(key));
            Sprite mouse = key switch
            {
                LeftMouse => _leftMouse,
                MiddleMouse => _middleMouse,
                RightMouse => _rightMouse,
                _ => null,
            };
            _mouse.gameObject.SetActive(mouse != null);
            _key.gameObject.SetActive(mouse == null);
            _mouseButton.sprite = mouse;
            _keyLabel.text = key;
            _key.color = isActive ? _activeFace : _face;
            _verb.text = verb;
            _verb.gameObject.SetActive(!string.IsNullOrEmpty(verb));
        }

        #endregion
    }
}
