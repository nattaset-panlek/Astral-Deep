using System;
using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.MainMenu
{
    /// <summary>One starter ship in the New game window.</summary>
    public sealed class ShipCardView : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private Button _button;
        [SerializeField] private RawImage _picture;
        [SerializeField] private AspectRatioFitter _pictureFit;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _role;
        [SerializeField] private TMP_Text _stats;
        #endregion

        #region Public API
        /// <summary>Fills the card; no picture hides the image. Call once.</summary>
        public void Bind(string shipName, string role, string stats, Texture2D picture, Action click)
        {
            _name.text = shipName;
            _role.text = role;
            _stats.text = stats;
            _picture.enabled = picture != null;
            if (picture != null)
            {
                _picture.texture = picture;
                _pictureFit.aspectRatio = (float)picture.width / picture.height;
            }

            _button.onClick.AddListener(() => click());
        }

        /// <summary>Paints the card as chosen or not.</summary>
        public void SetSelected(bool isSelected) =>
            _button.targetGraphic.GetComponent<PaletteTint>().Token = isSelected ? UIColorToken.Selection : UIColorToken.Slot;
        #endregion
    }
}
