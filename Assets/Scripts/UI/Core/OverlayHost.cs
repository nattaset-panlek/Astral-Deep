using System;
using System.Collections.Generic;
using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>
    /// The [Overlay] object: things that must cover the whole game. A higher priority is drawn above,
    /// and the loading screen stays above all of them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OverlayHost : MonoBehaviour, IPaletteSource
    {
        #region Inspector
        [SerializeField] private UIRoot _ui;
        [SerializeField] private RectTransform _content;
        [SerializeField, Tooltip("The loading screen.")]
        private Transform _alwaysOnTop;
        #endregion

        #region State
        // Lowest priority first, the order they are drawn in.
        private readonly List<(int priority, GameObject view)> _shown = new List<(int, GameObject)>();
        #endregion

        #region Properties
        /// <summary>The colours of [UI].</summary>
        public UIPalette Palette => _ui != null ? _ui.Palette : null;
        #endregion

        #region Unity Lifecycle
        private void Awake() => OnPaletteChanged(Palette);

        private void OnEnable()
        {
            if (_ui != null)
                _ui.PaletteChanged += OnPaletteChanged;
        }

        private void OnDisable()
        {
            if (_ui != null)
                _ui.PaletteChanged -= OnPaletteChanged;
        }
        #endregion

        #region Public API
        /// <summary>Shows a copy of the prefab; dispose the handle to remove it.</summary>
        public IDisposable Show(GameObject prefab, int priority)
        {
            GameObject view = Instantiate(prefab, _content);
            if (_ui != null)
                _ui.ApplyPalette(view.transform);

            int index = _shown.FindIndex(other => other.priority > priority);
            _shown.Insert(index < 0 ? _shown.Count : index, (priority, view));
            foreach ((int _, GameObject shown) in _shown)
                shown.transform.SetAsLastSibling();
            if (_alwaysOnTop != null)
                _alwaysOnTop.SetAsLastSibling();

            return new OverlayHandle(() => Remove(view));
        }

        /// <summary>Whether the object is part of [Overlay].</summary>
        public bool Contains(Transform target) => target.IsChildOf(transform);
        #endregion

        #region Private Methods
        private void Remove(GameObject view)
        {
            _shown.RemoveAll(other => other.view == view);
            if (view == null)
                return;

            if (Application.isPlaying)
                Destroy(view);
            else
                DestroyImmediate(view);
        }

        private void OnPaletteChanged(UIPalette palette)
        {
            if (_ui != null)
                _ui.ApplyPalette(transform);
        }
        #endregion
    }
}
