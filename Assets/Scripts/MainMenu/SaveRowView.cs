using System;
using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.MainMenu
{
    /// <summary>One save in the Load game list.</summary>
    public sealed class SaveRowView : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _pilot;
        [SerializeField] private TMP_Text _place;
        [SerializeField] private TMP_Text _played;
        [SerializeField] private TMP_Text _saved;
        #endregion

        #region Public API
        /// <summary>Fills the row. Call once.</summary>
        public void Bind(string pilot, string place, string played, string saved, Action click)
        {
            _pilot.text = pilot ?? string.Empty;
            _place.text = place ?? string.Empty;
            _played.text = played;
            _saved.text = saved;
            _button.onClick.AddListener(() => click());
        }

        /// <summary>Paints the row as chosen or not.</summary>
        public void SetSelected(bool isSelected) =>
            _button.targetGraphic.GetComponent<PaletteTint>().Token = isSelected ? UIColorToken.Selection : UIColorToken.Win;
        #endregion
    }
}
