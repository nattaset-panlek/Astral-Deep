using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AstralDeep.UI
{
    /// <summary>The [UI] object: opens views on their layer and tints them. Modes get it through <see cref="IUIConsumer"/>.</summary>
    [DisallowMultipleComponent]
    public sealed class UIRoot : MonoBehaviour, IPaletteSource
    {
        #region Inspector
        [SerializeField] private UIPalette _palette;
        [SerializeField] private UIViewRegistry _registry;
        [SerializeField] private RectTransform _pageLayer;
        [SerializeField] private RectTransform _windowLayer;
        [SerializeField] private RectTransform _modalLayer;
        [SerializeField] private RectTransform _popupLayer;
        [SerializeField, Tooltip("Invisible full-screen graphic that stops clicks behind a modal.")]
        private GameObject _modalBlocker;
        [SerializeField, Tooltip("[Overlay] in the same scene; optional.")]
        private OverlayHost _overlay;
        #endregion

        #region State
        private readonly WindowStack _stack = new WindowStack();
        private readonly List<UIView> _views = new List<UIView>();
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        #endregion

        #region Properties
        /// <summary>The colours in use.</summary>
        public UIPalette Palette => _palette;
        #endregion

        #region Events
        /// <summary>Raised when the colours change, for canvases that live outside this object.</summary>
        public event Action<UIPalette> PaletteChanged;
        #endregion

        #region Unity Lifecycle
        private void Awake() => ApplyPalette(transform);

        private void OnEnable()
        {
            if (_palette != null)
                _palette.Changed += OnPaletteEdited;
        }

        private void OnDisable()
        {
            if (_palette != null)
                _palette.Changed -= OnPaletteEdited;
        }
        #endregion

        #region Public API
        /// <summary>Shows a view, creating it the first time. Returns null when the registry has no such view.</summary>
        public T Open<T>(object data = null, object owner = null) where T : UIView
        {
            UIViewEntry entry = _registry != null ? _registry.Find<T>() : null;
            if (entry == null)
            {
                Debug.LogError($"{nameof(UIRoot)}: no {typeof(T).Name} in the view registry.", this);
                return null;
            }

            UIView view = _views.Find(other => other is T && !(entry.AllowMultiple && other.IsOpen));
            if (view == null)
                view = Create(entry);

            view.Owner = owner;
            view.Open(data);
            _stack.Focus(view);
            view.transform.SetAsLastSibling();
            UpdateModalBlocker();
            return (T)view;
        }

        /// <summary>Closes every open view of this type.</summary>
        public void Close<T>() where T : UIView
        {
            foreach (UIView view in _views.FindAll(other => other is T))
                view.Close();
        }

        /// <summary>Whether a view of this type is shown.</summary>
        public bool IsOpen<T>() where T : UIView => _views.Exists(view => view is T && view.IsOpen);

        /// <summary>Opens the view, or closes it when it is already open (then returns null).</summary>
        public T Toggle<T>(object data = null, object owner = null) where T : UIView
        {
            if (!IsOpen<T>())
                return Open<T>(data, owner);

            Close<T>();
            return null;
        }

        /// <summary>Closes what this owner opened; modes call it when they exit.</summary>
        public void CloseOwnedBy(object owner) => _stack.CloseOwnedBy(owner);

        /// <summary>Call when Esc is pressed. True means the UI used it.</summary>
        public bool TryConsumeBack() => _stack.TryConsumeBack();

        /// <summary>Whether this screen point is on something under [UI] or [Overlay]. HUD canvases of the modes do not count.</summary>
        public bool IsPointerOverUI(Vector2 screenPoint)
        {
            if (EventSystem.current == null)
                return false;

            _hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPoint }, _hits);
            return _hits.Exists(hit => hit.gameObject.transform.IsChildOf(transform)
                || _overlay != null && _overlay.Contains(hit.gameObject.transform));
        }

        /// <summary>Switches the colours of every view.</summary>
        public void SetPalette(UIPalette palette)
        {
            if (_palette != null)
                _palette.Changed -= OnPaletteEdited;
            _palette = palette;
            if (isActiveAndEnabled)
                _palette.Changed += OnPaletteEdited;
            OnPaletteEdited();
        }

        /// <summary>Tints everything below <paramref name="root"/>, inactive objects included.</summary>
        public void ApplyPalette(Transform root)
        {
            if (_palette == null)
                return;

            foreach (PaletteTint tint in root.GetComponentsInChildren<PaletteTint>(true))
                tint.Apply(_palette);
        }
        #endregion

        #region Private Methods
        private UIView Create(UIViewEntry entry)
        {
            RectTransform layer = entry.Prefab is PageUI ? _pageLayer
                : entry.Prefab is ModalUI ? _modalLayer
                : entry.Prefab is WindowUI ? _windowLayer
                : _popupLayer;
            UIView view = Instantiate(entry.Prefab, layer);
            view.gameObject.SetActive(false);
            ApplyPalette(view.transform);
            view.Closed += closed => OnViewClosed(closed, entry.DestroyOnClose);
            _views.Add(view);
            return view;
        }

        private void OnViewClosed(UIView view, bool destroy)
        {
            _stack.Remove(view);
            UpdateModalBlocker();
            if (!destroy)
                return;

            _views.Remove(view);
            if (Application.isPlaying)
                Destroy(view.gameObject);
            else
                DestroyImmediate(view.gameObject);
        }

        private void UpdateModalBlocker()
        {
            if (_modalBlocker == null)
                return;

            ModalUI top = _stack.TopModal;
            _modalBlocker.SetActive(top != null);
            if (top == null)
                return;

            // Directly under the top modal, so older modals are blocked too.
            _modalBlocker.transform.SetAsLastSibling();
            top.transform.SetAsLastSibling();
        }

        private void OnPaletteEdited()
        {
            ApplyPalette(transform);
            PaletteChanged?.Invoke(_palette);
        }
        #endregion
    }
}
