using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AstralDeep.UI;

namespace AstralDeep.SystemView
{
    /// <summary>One square holding an item: a short mark, the count and the name.</summary>
    public sealed class ItemSlotView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private PaletteTint _face;
        [SerializeField] private TMP_Text _mark;
        [SerializeField] private TMP_Text _quantity;
        [SerializeField] private TMP_Text _name;

        public void Show(string name, int quantity, bool isSelected = false, Action click = null)
        {
            // shortcut: initials stand in for item art, use the item's icon once items have one.
            string[] words = name.Split(' ');
            _mark.text = words.Length > 1 ? $"{words[0][0]}{words[1][0]}" : name.Substring(0, Math.Min(2, name.Length));
            _quantity.text = quantity.ToString();
            _name.text = name;
            _face.Token = isSelected ? UIColorToken.Selection : UIColorToken.Slot;
            _button.onClick.RemoveAllListeners();
            if (click != null)
                _button.onClick.AddListener(() => click());
        }
    }
}
