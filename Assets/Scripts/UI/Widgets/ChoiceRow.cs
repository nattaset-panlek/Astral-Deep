using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>Buttons laid out in the prefab where one is the current choice; also used for tabs.</summary>
    public sealed class ChoiceRow : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private Button[] _options;
        [SerializeField, Tooltip("Fill of the buttons that are not chosen.")]
        private UIColorToken _idle = UIColorToken.Field;
        [SerializeField, Tooltip("Fill of the chosen button.")]
        private UIColorToken _chosen = UIColorToken.Selection;
        #endregion

        #region Public API
        /// <summary>Reports the clicked option's index. Call once.</summary>
        public void Bind(Action<int> choose)
        {
            for (int i = 0; i < _options.Length; i++)
            {
                int index = i;
                _options[i].onClick.AddListener(() => choose(index));
            }
        }

        /// <summary>Paints the chosen option.</summary>
        public void Show(int selected, bool isEnabled = true)
        {
            for (int i = 0; i < _options.Length; i++)
            {
                Button button = _options[i];
                button.interactable = isEnabled;
                button.targetGraphic.GetComponent<PaletteTint>().Token = i == selected ? _chosen : _idle;
                button.GetComponentInChildren<TMP_Text>(true).GetComponent<PaletteTint>().Token =
                    !isEnabled ? UIColorToken.Dim : i == selected ? UIColorToken.Ink : UIColorToken.Mute;
            }
        }
        #endregion
    }
}
