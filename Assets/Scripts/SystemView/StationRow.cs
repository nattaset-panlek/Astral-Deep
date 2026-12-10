using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AstralDeep.UI;

namespace AstralDeep.SystemView
{
    /// <summary>One line of a station list: a name on the left, a number or state on the right.</summary>
    public sealed class StationRow : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private PaletteTint _face;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _value;

        public void Show(string name, string value, bool isSelected, Action click)
        {
            _name.text = name;
            _value.text = value;
            _face.Token = isSelected ? UIColorToken.Selection : UIColorToken.Win;
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => click());
        }
    }
}
