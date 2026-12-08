using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>One action and its key on the Controls page.</summary>
    public sealed class KeyBindingRow : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private TMP_Text _key;
        #endregion

        #region Public API
        /// <summary>Names the row. Call once.</summary>
        public void Bind(string action, Action click)
        {
            _action.text = action;
            _button.onClick.AddListener(() => click());
        }

        /// <summary>Shows the key, or that the row waits for one.</summary>
        public void Show(string key, bool isWaiting)
        {
            _key.text = isWaiting ? "Press a key" : key;
            _key.GetComponent<PaletteTint>().Token = isWaiting ? UIColorToken.Mute : UIColorToken.Ink;
            _button.targetGraphic.GetComponent<PaletteTint>().Token = isWaiting ? UIColorToken.Selection : UIColorToken.Win;
        }
        #endregion
    }
}
