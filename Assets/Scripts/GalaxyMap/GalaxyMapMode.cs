using System;
using System.Collections.Generic;
using System.Linq;
using AstralDeep.Core;
using AstralDeep.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AstralDeep.GalaxyMap
{
    /// <summary>
    /// Galaxy overview: pan (keys or middle drag) and orbit the camera, click a galaxy to see the way to it, press F to look into it.
    /// Sits on the always-active [GalaxyMap] root and switches its Content child on and off.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GalaxyMapMode : MonoBehaviour, IGameMode, IUIConsumer
    {
        #region Constants
        // A right press that moves further turns the camera instead of opening the menu.
        private const float ContextClickSlop = 6f;
        #endregion

        #region Inspector
        [SerializeField, Tooltip("Child holding everything this mode shows. Switched off while the mode is inactive.")]
        private GameObject _content;
        [SerializeField] private GalaxyMapSpawner _spawner;
        [SerializeField] private OrbitCamera _camera;
        [SerializeField] private GalaxySelector _selector;
        [SerializeField] private GalaxyRouteView _routes;
        [SerializeField] private GalaxyMapHud _hud;
        #endregion

        #region State
        // NonSerialized: a script recompile during Play keeps serialized fields but drops _input, so the mode must come back inactive.
        [NonSerialized] private GameModeManager _manager;
        [NonSerialized] private UIRoot _ui;
        [NonSerialized] private GalaxyMapInput _input;
        [NonSerialized] private NavCommands _navigation;
        [NonSerialized] private bool _isActive;
        [NonSerialized] private bool _wasTyping;
        [NonSerialized] private bool _isContextClick;
        [NonSerialized] private Vector2 _contextStart;
        #endregion

        #region Properties
        public GameModeId Id => GameModeId.GalaxyMap;
        #endregion

        #region Unity Lifecycle
        private void Update()
        {
            if (!_isActive || _manager.Loading.IsLoading)
                return;

            // One frame longer, so the Esc that leaves the search field does nothing else.
            bool isTyping = _hud.IsTyping;
            bool hasKeys = !isTyping && !_wasTyping;
            _wasTyping = isTyping;
            if (hasKeys && ReadKeys())
                return;

            Vector2 point = _input.Point.ReadValue<Vector2>();
            bool isOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            OrbitCameraCommand command = _input.Camera.Read();
            _camera.Tick(new OrbitCameraCommand(hasKeys ? command.Move : Vector2.zero, hasKeys ? command.Elevate : 0f,
                command.Look, command.IsLooking, isOverUI ? 0f : command.Zoom), Time.deltaTime);
            if (_input.Drag.IsPressed() && !isOverUI)
                _camera.Drag(command.Look);

            if (_input.Select.WasPressedThisFrame() && !_hud.DismissMenu(point) && !isOverUI
                && _selector.TryPick(point, _spawner.Markers, out GalaxyMarker marker))
                Pick(marker.GalaxyIndex);
            ReadContextClick(point, isOverUI);
        }

        private void OnDestroy()
        {
            if (_selector != null)
                _selector.SelectionChanged -= OnSelectionChanged;
            if (_navigation != null)
                _navigation.Changed -= Refresh;
            _input?.Dispose();
        }
        #endregion

        #region Public API
        /// <summary>Receives [UI] from the Boot scene, before Initialize.</summary>
        public void Bind(UIRoot ui) => _ui = ui;

        public void Initialize(GameModeManager manager)
        {
            _manager = manager;
            _navigation = manager.Session.Navigation;
            _input = new GalaxyMapInput();
            _spawner.Spawn(manager.Database);
            _routes.Build(manager.Database, manager.Lanes);

            _hud.Bind(_ui, _camera.GetComponent<Camera>(), _navigation, manager.Database, manager.Lanes);
            _hud.Picked += Pick;
            _hud.FocusRequested += Focus;
            _hud.ViewRequested += manager.EnterSystem;
            _selector.SelectionChanged += OnSelectionChanged;
            _navigation.Changed += Refresh;
        }

        public void Enter(ModeContext context)
        {
            _content.SetActive(true);
            _input.ApplyKeys(_manager.Settings.Value.Keys);
            _hud.ApplySettings(_manager.Settings.Value);
            _routes.ShowHome(_navigation.Here);

            // Coming from flight there is nothing selected; coming back from looking at a system, that one is.
            bool isBack = context.HasGalaxy && context.GalaxyIndex != _navigation.Here;
            _selector.Select(isBack && _spawner.TryGetMarker(context.GalaxyIndex, out GalaxyMarker marker) ? marker : null);
            if (!isBack)
                Focus(_navigation.Here);
            _isActive = true;
            Refresh();

            _input.Enable();
        }

        public void Exit()
        {
            _isActive = false;
            _input?.Disable();
            if (_input != null)
                _hud.CloseMenu();
            if (_ui != null)
                _ui.CloseOwnedBy(this);
            _content.SetActive(false);
        }
        #endregion

        #region Private Methods
        // True: the map is being left.
        private bool ReadKeys()
        {
            if (_input.CloseMap.WasPressedThisFrame())
            {
                _manager.ResumeFlight();
                return true;
            }

            if (_input.Back.WasPressedThisFrame() && !_ui.TryConsumeBack() && !_hud.CloseMenu())
            {
                if (!_selector.HasSelection)
                {
                    _manager.ResumeFlight();
                    return true;
                }

                _selector.Select(null);
            }

            if (_input.Navigator.WasPressedThisFrame())
                _hud.ToggleNavigator();

            if (!_input.EnterSystem.WasPressedThisFrame() || !_selector.HasSelection)
                return false;

            _manager.EnterSystem(_selector.Selected.GalaxyIndex);
            return true;
        }

        private void ReadContextClick(Vector2 point, bool isOverUI)
        {
            if (_input.ContextClick.WasPressedThisFrame())
            {
                _contextStart = point;
                _isContextClick = !isOverUI;
                if (_isContextClick)
                    _hud.CloseMenu();
            }

            _isContextClick &= (point - _contextStart).sqrMagnitude <= ContextClickSlop * ContextClickSlop;
            if (_input.ContextClick.WasReleasedThisFrame() && _isContextClick
                && _selector.TryPick(point, _spawner.Markers, out GalaxyMarker marker))
                _hud.OpenMenu(marker.GalaxyIndex, point);
        }

        private void Pick(int system)
        {
            if (!_spawner.TryGetMarker(system, out GalaxyMarker marker))
                return;

            _selector.Select(marker);
            _hud.ShowRouteTab();
        }

        private void Focus(int system) => _camera.FocusOn(_manager.Database.Get(system).MapPosition);

        private void OnSelectionChanged(GalaxyMarker marker)
        {
            if (marker != null)
                Focus(marker.GalaxyIndex);
            Refresh();
        }

        // A picked system shows the way there without touching the set route.
        private void Refresh()
        {
            if (!_isActive)
                return;

            int selected = _selector.HasSelection ? _selector.Selected.GalaxyIndex : -1;
            bool isPreview = selected >= 0 && selected != _navigation.Here && selected != _navigation.Destination;
            IReadOnlyList<int> path = isPreview ? _navigation.PathTo(selected) : _navigation.Route ?? Array.Empty<int>();
            _routes.ShowRoute(path.Skip(isPreview ? 0 : _navigation.JumpsDone).ToList());
            _hud.Show(path, isPreview, selected);
        }
        #endregion
    }
}
