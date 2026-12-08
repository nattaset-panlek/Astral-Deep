using System;
using System.Collections.Generic;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.UI;
using UnityEngine;

namespace AstralDeep.GalaxyMap
{
    /// <summary>Everything drawn over the galaxy map: names on stars, the selected system, the menu, the Navigator and the keys.</summary>
    [DisallowMultipleComponent]
    public sealed class GalaxyMapHud : MonoBehaviour, IPaletteSource
    {
        #region Inspector
        [SerializeField] private RectTransform _canvas;

        [Header("Names")]
        [SerializeField, Tooltip("Parent of the names.")]
        private RectTransform _names;
        [SerializeField] private GalaxyNameMark _namePrefab;
        [SerializeField] private GalaxyNameMark _herePrefab;
        [SerializeField] private GalaxyNameMark _destinationPrefab;
        [SerializeField] private GalaxyNameMark _markedPrefab;

        [Header("Selected system")]
        [SerializeField, Tooltip("Placed with its pivot on the star.")]
        private RectTransform _brackets;
        [SerializeField] private GalaxySystemPanel _panel;
        [SerializeField] private Vector2 _panelOffset = new Vector2(34f, 18f);

        [Header("Parts")]
        [SerializeField] private GalaxyMapMenu _menu;
        [SerializeField] private NavigatorWindow _navigator;
        [SerializeField] private KeyHint _navigatorKey;
        [SerializeField] private KeyHint _closeKey;
        #endregion

        #region State
        private readonly List<GalaxyNameMark> _marks = new List<GalaxyNameMark>();
        private readonly List<Rect> _taken = new List<Rect>();
        private readonly HashSet<int> _named = new HashSet<int>();
        private UIRoot _ui;
        private Camera _view;
        private NavCommands _navigation;
        private GalaxyDatabase _database;
        private GalaxyLanes _lanes;
        private int _selected = -1;
        private string _viewKey;
        #endregion

        #region Properties
        public UIPalette Palette => _ui != null ? _ui.Palette : null;

        /// <summary>Whether the keyboard belongs to the search field.</summary>
        public bool IsTyping => _navigator.IsOpen && _navigator.IsTyping;
        #endregion

        #region Events
        /// <summary>Select this system and show the way to it.</summary>
        public event Action<int> Picked;

        /// <summary>Move the camera to this system.</summary>
        public event Action<int> FocusRequested;

        /// <summary>Open this system.</summary>
        public event Action<int> ViewRequested;
        #endregion

        #region Unity Lifecycle
        // After the mode has moved the camera.
        private void LateUpdate()
        {
            if (_view == null)
                return;

            _taken.Clear();
            foreach (GalaxyNameMark mark in _marks)
            {
                if (!mark.Place(_canvas, _view))
                    continue;

                // Far out the stars crowd: the first names stay (here, the destination), later ones that would cover them go.
                Rect area = mark.NameArea();
                bool isFree = !_taken.Exists(other => other.Overlaps(area));
                mark.ShowName(isFree);
                if (isFree)
                    _taken.Add(area);
            }

            PlaceSelected();
        }

        private void OnDestroy()
        {
            if (_ui != null)
                _ui.PaletteChanged -= OnPaletteChanged;
        }
        #endregion

        #region Public API
        /// <summary>Call once, when the map is set up.</summary>
        public void Bind(UIRoot ui, Camera view, NavCommands navigation, GalaxyDatabase database, GalaxyLanes lanes)
        {
            _ui = ui;
            _view = view;
            _navigation = navigation;
            _database = database;
            _lanes = lanes;
            _ui.PaletteChanged += OnPaletteChanged;
            OnPaletteChanged(_ui.Palette);

            _panel.Bind(() => _navigation.ToggleMark(_selected));
            _menu.Bind(system => Picked?.Invoke(system), SetDestination, system => ViewRequested?.Invoke(system), _navigation.ToggleMark);
            _navigator.Picked += system => Picked?.Invoke(system);
            _navigator.FocusRequested += system => FocusRequested?.Invoke(system);
            _navigator.MenuRequested += OpenMenu;
            _navigator.Bind(navigation, database);
            _navigator.Open();
        }

        /// <summary>Names of the keys in use, and the interface size.</summary>
        public void ApplySettings(GameSettings settings)
        {
            _viewKey = KeyBindings.KeyName(settings.Keys, "Interact");
            _navigatorKey.Show(KeyBindings.KeyName(settings.Keys, "Navigator"), "Navigator");
            _closeKey.Show(KeyBindings.KeyName(settings.Keys, "OpenMap"), "Back to flight");
            CanvasScaleBase.Apply(transform, settings.UiScale);
        }

        /// <summary>path: the preview or the set route, empty for none. selected: -1 for none.</summary>
        public void Show(IReadOnlyList<int> path, bool isPreview, int selected)
        {
            _selected = selected;
            NameStars(path, isPreview ? 0 : _navigation.JumpsDone);
            if (selected >= 0)
                _panel.Show(_database.Get(selected), _navigation.IsMarked(selected), _viewKey);
            PlaceSelected();
            _navigator.ShowPath(path, isPreview);
        }

        public void ShowRouteTab() => _navigator.ShowRouteTab();

        public void ToggleNavigator()
        {
            if (_navigator.IsOpen)
                _navigator.Close();
            else
                _navigator.Open();
        }

        public void OpenMenu(int system, Vector2 point) =>
            _menu.Show(point, _canvas, system, system == _navigation.Here, _navigation.IsMarked(system));

        /// <summary>Closes an open menu. False: there was none.</summary>
        public bool CloseMenu()
        {
            bool wasOpen = _menu.IsOpen;
            _menu.Hide();
            return wasOpen;
        }

        /// <summary>Closes the menu when the click is outside it. True: the click is used up.</summary>
        public bool DismissMenu(Vector2 point) => !_menu.Contains(point) && CloseMenu();
        #endregion

        #region Private Methods
        private void SetDestination(int system)
        {
            if (_navigation.SetDestination(system))
                Picked?.Invoke(system);
        }

        // In the order of importance, see LateUpdate.
        private void NameStars(IReadOnlyList<int> path, int done)
        {
            foreach (GalaxyNameMark old in _marks)
            {
                // Destroy waits for the end of the frame.
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            _marks.Clear();
            _named.Clear();

            int here = _navigation.Here;
            int last = path.Count - 1;
            Add(_herePrefab, here, done < last ? Position(path[done + 1]) : Position(here));
            // The panel names the selected one.
            if (_selected >= 0)
                _named.Add(_selected);
            if (last > done && path[last] == _navigation.Destination)
                Add(_destinationPrefab, path[last], Position(path[last - 1]));
            for (int i = done + 1; i <= last; i++)
                Add(PrefabOf(path[i]), path[i], i < last ? (Position(path[i - 1]) + Position(path[i + 1])) / 2f : Position(path[i - 1]));
            if (last < 1)
            {
                foreach (int next in _lanes.Neighbours(here))
                    Add(PrefabOf(next), next, Position(here));
            }
            foreach (int system in _navigation.Marked)
                Add(_markedPrefab, system, Position(system));
        }

        private GalaxyNameMark PrefabOf(int system) => _navigation.IsMarked(system) ? _markedPrefab : _namePrefab;

        private void Add(GalaxyNameMark prefab, int system, Vector3 lane)
        {
            if (!_named.Add(system))
                return;

            GalaxyNameMark mark = Instantiate(prefab, _names);
            mark.Bind(_database.Get(system).Name, Position(system), lane);
            _marks.Add(mark);
        }

        private void PlaceSelected()
        {
            bool isShown = _selected >= 0
                && FlightHudStyle.TryPlace(_brackets, _canvas, _view, Position(_selected), Vector2.zero);
            _brackets.gameObject.SetActive(isShown);
            _panel.gameObject.SetActive(isShown);
            if (!isShown)
                return;

            var panel = (RectTransform)_panel.transform;
            FlightHudStyle.TryPlace(panel, _canvas, _view, Position(_selected), _panelOffset);
            FlightHudStyle.KeepInside(panel, _canvas);
        }

        private Vector3 Position(int system) => _database.Get(system).MapPosition;

        private void OnPaletteChanged(UIPalette palette) => _ui.ApplyPalette(transform);
        #endregion
    }
}
