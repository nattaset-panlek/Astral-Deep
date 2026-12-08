using System;
using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>The colour of every token. Defaults are the hex values in Design/UI/DESIGN.md.</summary>
    [CreateAssetMenu(menuName = "Astral Deep/UI/Palette")]
    public sealed class UIPalette : ScriptableObject
    {
        #region Inspector
        [SerializeField] private Color _win = new Color32(0x14, 0x14, 0x17, 0xFF);
        [SerializeField] private Color _head = new Color32(0x1A, 0x1A, 0x1E, 0xFF);
        [SerializeField] private Color _side = new Color32(0x11, 0x11, 0x14, 0xFF);
        [SerializeField] private Color _field = new Color32(0x0C, 0x0C, 0x0E, 0xFF);
        [SerializeField] private Color _row = new Color32(0x18, 0x18, 0x1C, 0xFF);
        [SerializeField] private Color _slot = new Color32(0x1D, 0x1D, 0x22, 0xFF);
        [SerializeField] private Color _btn = new Color32(0x26, 0x26, 0x2C, 0xFF);
        [SerializeField] private Color _ink = new Color32(0xE9, 0xE9, 0xEC, 0xFF);
        [SerializeField] private Color _mute = new Color32(0x9A, 0x9A, 0xA4, 0xFF);
        [SerializeField] private Color _dim = new Color32(0x5E, 0x5E, 0x68, 0xFF);
        [SerializeField] private Color _accent = new Color32(0x8B, 0x6C, 0xFF, 0xFF);
        [SerializeField] private Color _coral = new Color32(0xE0, 0x7A, 0x6A, 0xFF);
        [SerializeField, Range(0f, 1f), Tooltip("Selection is the accent at this alpha.")]
        private float _selectionAlpha = 0.22f;
        #endregion

        #region Events
        /// <summary>Raised when the asset is edited in the Inspector.</summary>
        public event Action Changed;
        #endregion

        #region Unity Lifecycle
        private void OnValidate() => Changed?.Invoke();
        #endregion

        #region Public API
        /// <summary>The colour of a token.</summary>
        public Color Resolve(UIColorToken token)
        {
            switch (token)
            {
                case UIColorToken.Win: return _win;
                case UIColorToken.Head: return _head;
                case UIColorToken.Side: return _side;
                case UIColorToken.Field: return _field;
                case UIColorToken.Row: return _row;
                case UIColorToken.Slot: return _slot;
                case UIColorToken.Btn: return _btn;
                case UIColorToken.Ink: return _ink;
                case UIColorToken.Mute: return _mute;
                case UIColorToken.Dim: return _dim;
                case UIColorToken.Accent: return _accent;
                case UIColorToken.Selection: return new Color(_accent.r, _accent.g, _accent.b, _selectionAlpha);
                case UIColorToken.Coral: return _coral;
                default: throw new ArgumentOutOfRangeException(nameof(token), token, null);
            }
        }
        #endregion
    }
}
