using TMPro;
using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>Warp, cruise, orbit and camera status at the bottom of the flight HUD.</summary>
    [DisallowMultipleComponent]
    public sealed class FlightStatusView : MonoBehaviour
    {
        #region Inspector

        [SerializeField] private TMP_Text _verb;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _value;
        [SerializeField, Tooltip("Its anchorMax.x follows the progress, 0 to 1; its parent is the bar.")]
        private RectTransform _fill;
        [SerializeField] private GameObject _landingRow;
        [SerializeField] private KeyHint[] _landing;
        [SerializeField] private GameObject _hintRow;
        [SerializeField] private KeyHint _primary;
        [SerializeField] private KeyHint _secondary;
        [SerializeField] private Color _titleColor = FlightHudStyle.Ink;
        [SerializeField] private Color _refusedColor = FlightHudStyle.Refused;

        #endregion

        #region State

        private string[] _landingKeys;
        private string[] _landingLabels;

        #endregion

        #region Public API

        /// <summary>Sets the keys and distances of the landing choices.</summary>
        public void SetLandingChoices(string[] keys, string[] labels)
        {
            _landingKeys = keys;
            _landingLabels = labels;
        }

        /// <summary>Shows one status.</summary>
        public void Show(in FlightStatus status)
        {
            SetText(_verb, status.Verb);
            SetText(_title, status.Title);
            SetText(_value, status.Value);
            _title.color = status.IsRefused ? _refusedColor : _titleColor;

            _fill.parent.gameObject.SetActive(status.Progress >= 0f);
            _fill.anchorMax = new Vector2(Mathf.Clamp01(status.Progress), _fill.anchorMax.y);

            bool showLanding = status.Landing >= 0 && _landingKeys != null;
            _landingRow.SetActive(showLanding);
            for (int i = 0; showLanding && i < _landing.Length; i++)
                _landing[i].Show(_landingKeys[i], _landingLabels[i], i == status.Landing);

            _primary.Show(status.Primary.Key, status.Primary.Verb);
            _secondary.Show(status.Secondary.Key, status.Secondary.Verb);
            _hintRow.SetActive(_primary.gameObject.activeSelf || _secondary.gameObject.activeSelf);
        }

        #endregion

        #region Private Methods

        private static void SetText(TMP_Text label, string text)
        {
            label.gameObject.SetActive(!string.IsNullOrEmpty(text));
            label.text = text;
        }

        #endregion
    }
}
