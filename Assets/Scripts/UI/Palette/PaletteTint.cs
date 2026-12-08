using System;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>
    /// Colours the Graphic on this object from a palette token. The colour is also written in Edit mode,
    /// so a prefab shows the design colours without pressing Play.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Graphic))]
    public sealed class PaletteTint : MonoBehaviour
    {
        #region Constants
        private const string PreviewPalettePath = "Assets/AstralDeep/UI/Settings/UIPalette_Default.asset";
        #endregion

        #region Inspector
        [SerializeField] private UIColorToken _token;
        [SerializeField, Range(0f, 1f), Tooltip("Multiplies the token's alpha.")]
        private float _alpha = 1f;
        #endregion

        #region State
        [NonSerialized] private UIPalette _applied;
        #endregion

        #region Properties
        /// <summary>Change this to switch a widget between states.</summary>
        public UIColorToken Token
        {
            get => _token;
            set
            {
                _token = value;
                if (_applied != null)
                    Apply(_applied);
            }
        }
        #endregion

        #region Unity Lifecycle
        private void OnEnable() => Refresh();

        private void OnValidate() => Refresh();
        #endregion

        #region Public API
        /// <summary>Colours the graphic from this palette.</summary>
        public void Apply(UIPalette palette)
        {
            _applied = palette;
            Color color = palette.Resolve(_token);
            color.a *= _alpha;
            var graphic = GetComponent<Graphic>();
            // Writing an equal colour would still mark the prefab or scene as changed.
            if (graphic.color != color)
                graphic.color = color;
        }

        /// <summary>Applies the palette of the nearest <see cref="IPaletteSource"/> above this object.</summary>
        public void Refresh()
        {
            UIPalette palette = GetComponentInParent<IPaletteSource>(true)?.Palette;
#if UNITY_EDITOR
            if (palette == null)
                palette = UnityEditor.AssetDatabase.LoadAssetAtPath<UIPalette>(PreviewPalettePath);
#endif
            if (palette != null)
                Apply(palette);
        }
        #endregion
    }
}
