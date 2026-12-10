using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.Ships;
using AstralDeep.UI;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Owns local flight and the read-only view of a galaxy picked from the map.
    /// Reads input and hands it to the <see cref="PlayerPilot"/> or the <see cref="WarpController"/>; the camera follows the ship.
    /// Keeps the scene near the ship (<see cref="SystemSpace"/>) and draws stars and planets through a second, scaled-space camera.
    /// C toggles cruise, G warp, J jumps to the next system of the route.
    /// Middle-drag or the menu's Focus moves the camera off the ship; X brings it back. O places an orbit. Orders are always given from the ship. M opens the map. Esc cancels an order or opens the flight interface settings.
    /// Sits on the always-active [SystemView] root and switches its Content child on and off.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class SystemViewMode : MonoBehaviour, IGameMode, IUIConsumer, ILoadsAssets
    {
        #region Constants
        /// <summary>Extra metres past the safe distance a warp stops at, chosen with keys 1-4.</summary>
        public static readonly double[] LandingDistances = { 0d, 10_000d, 50_000d, 100_000d };

        /// <summary>Degrees either side of the sunward bearing the ship may spawn at, so the body it faces is lit.</summary>
        private const float SpawnSpread = 45f;
        /// <summary>Pixels a press may slip and still be a click; a quick right-click easily moves a few.</summary>
        private const float ContextClickSlop = 10f;
        private const float LocalCameraLimit = 8000f;
        private const float ZoomStep = 0.48f;
        private const float PointOrbitRadius = 5000f;
        private const double BoundaryOrbitStep = 1.7d;
        private const double BoundaryReturn = 0.97d;
        /// <summary>The ship is drawn at its real place only while the camera looks this close to it, in metres; floats jitter further out.</summary>
        private const double LocalFocusLimit = 20_000d;
        private const double FocusGlideRate = 8d;
        /// <summary>The closest orbit stays this factor outside the keep-out zone, so flying it never turns the ship back.</summary>
        private const double OrbitKeepOutMargin = 1.005d;
        private const float OrbitViewPitch = 55f;
        private const float AvoidTurns = 3f;
        private const float AvoidSeconds = 2f;
        private const string BoundaryName = "System boundary";
        /// <summary>Far plane of the local camera, past the distance stations are switched on at.</summary>
        private const float LocalFarPlane = 50_000f;
        private const string LockedName = "Locked point";
        #endregion

        #region Inspector
        [SerializeField, Tooltip("Child holding everything this mode shows. Switched off while the mode is inactive.")]
        private GameObject _content;
        [SerializeField] private SolarSystemBuilder _builder;
        [SerializeField, Tooltip("Orbits the player's ship. Overlay camera, drawn on top of the scaled-space camera.")]
        private OrbitCamera _camera;
        [SerializeField, Tooltip("Move-order gizmo and ruler rings; its layer stays visible to the local camera at every zoom.")]
        private MoveOrderGizmo _gizmo;
        [SerializeField, Tooltip("On the builder's scaled-space layer.")]
        private OrbitGizmo _orbitGizmo;
        [SerializeField, Tooltip("Base camera that only sees the builder's scaled-space layer.")]
        private Camera _scaledCamera;
        [SerializeField, Tooltip("Streaks, stretched sky and camera shake while warping.")]
        private WarpEffect _warpEffect;
        [SerializeField, Tooltip("Lights the ship; turned to shine from the star while in a system.")]
        private Light _sunLight;
        [SerializeField] private PlayerPilot _pilot;
        [SerializeField] private MoveOrderHud _hud;
        [SerializeField] private FlightContextHud _contextHud;
        [SerializeField] private FlightCommandMenu _commandMenu;

        [Header("Player Ship")]
        [SerializeField, Tooltip("Skin to try, as in Item.json, ship/variant (S01/Sample). Empty keeps the ship's own look.")]
        private string _shipSkin;
        [SerializeField, Min(0f), Tooltip("Spawn distance above the first planet's surface, in metres.")]
        private float _spawnAltitude = 2_000_000f;
        #endregion

        #region State
        // NonSerialized: a script recompile during Play keeps serialized fields but drops _input, so the mode must come back inactive.
        [NonSerialized] private GameModeManager _manager;
        [NonSerialized] private UIRoot _ui;
        [NonSerialized] private SystemViewInput _input;
        [NonSerialized] private Camera _view;
        [NonSerialized] private Ship _ship;
        [NonSerialized] private ShipDefinition _shipData;
        [NonSerialized] private Mesh _shipMesh;
        [NonSerialized] private Material _shipMaterial;
        [NonSerialized] private Material _thrusterMaterial;
        [NonSerialized] private Texture2D _shipBase, _shipDecoration, _shipPanels, _shipGlow;
        [NonSerialized] private bool _hasSkin;
        [NonSerialized] private Texture2D _skinBase;
        [NonSerialized] private Texture2D _skinDecoration;
        [NonSerialized] private Color _skinTint;
        [NonSerialized] private bool _isActive;
        [NonSerialized] private SystemSpace _space;
        [NonSerialized] private StationStreamer _stations;
        [NonSerialized] private StationPool _stationPool;
        [NonSerialized] private SpaceObject _warpTarget;
        [NonSerialized] private WarpController _warp;
        [NonSerialized] private int _targetIndex;
        [NonSerialized] private int _landingIndex;
        [NonSerialized] private string _warpMessage;
        /// <summary>The last message that said why an action can't be done.</summary>
        [NonSerialized] private string _refusal;
        [NonSerialized] private Quaternion _sunRotationOutside;
        [NonSerialized] private Color _sunColorOutside;
        [NonSerialized] private int _shownGalaxy = ModeContext.NoGalaxy;
        [NonSerialized] private int _shownGalaxyBuilding;
        [NonSerialized] private bool _isPreview;
        [NonSerialized] private bool _isTracking;
        /// <summary>The player's own target and view, kept while another system is looked at.</summary>
        [NonSerialized] private (int target, bool isTracking, double3? lockedPoint, float distance, float pitch)? _homeView;
        private readonly List<SpaceObject> _targets = new List<SpaceObject>();
        [NonSerialized] private double _systemRadius;
        [NonSerialized] private double _fitDistance;
        [NonSerialized] private double3 _cameraPosition;
        [NonSerialized] private double3 _cameraFromShip;
        [NonSerialized] private int _localCameraMask;
        [NonSerialized] private int _menuTarget = -1;
        [NonSerialized] private int _menuCommandFrame = -1;
        [NonSerialized] private double3 _menuPoint;
        /// <summary>Space point from the last right-click on empty space; G warps here until a body is selected.</summary>
        [NonSerialized] private double3? _lockedPoint;
        [NonSerialized] private double _boundaryRadius = double.MaxValue;
        /// <summary>What the ship is being steered clear of.</summary>
        [NonSerialized] private string _steeringAround;
        /// <summary>Where the camera looks once moved off the ship; null follows the ship.</summary>
        [NonSerialized] private double3? _freeFocus;
        /// <summary>The target the free camera is centred on; null once it is panned away.</summary>
        [NonSerialized] private SpaceObject _focusBody;
        /// <summary>What the camera looks at now, and how far that still is from where it is gliding to.</summary>
        [NonSerialized] private double3 _focus;
        [NonSerialized] private double3 _focusOffset;
        [NonSerialized] private double3 _shipFocus;
        [NonSerialized] private float _followDistance;
        [NonSerialized] private bool _showsLocal;
        [NonSerialized] private Vector2 _panStart;
        [NonSerialized] private bool _isPanning;
        [NonSerialized] private OrbitOrder _orbitOrder;
        [NonSerialized] private (double3? focus, SpaceObject body, float distance, float pitch) _viewBeforeOrbit;
        [NonSerialized] private Vector2 _rightClickStart;
        [NonSerialized] private bool _rightDragged;
        [NonSerialized] private float _showStatusUntil;
        [NonSerialized] private double3 _sampleSignal;
        [NonSerialized] private double3 _sampleWreck;
        [NonSerialized] private double3 _sampleDock;
        [NonSerialized] private double3 _sampleOtherDock;
        #endregion

        #region Properties
        public GameModeId Id => GameModeId.SystemView;
        public Ship PlayerShip => _ship;
        public SystemSpace Space => _space;
        public WarpController Warp => _warp;
        /// <summary>Whether the active view shows a remote system without the player ship.</summary>
        public bool IsPreview => _isActive && _isPreview;
        private bool IsMenuOpen => _ui.IsOpen<GameMenuWindow>() || _ui.IsOpen<SettingsWindow>();
        #endregion

        #region Unity Lifecycle
        private void Update()
        {
            // A key being captured for Settings must not also act here.
            if (!_isActive || _manager.Loading.IsLoading || _manager.KeyCapture.BlocksInput)
                return;

            // Nothing can be ordered while a rift is open; only the camera stays free.
            if (_rift != null)
            {
                if (_rift.IsClosed && _isArriving)
                    FinishArrival();
                else if (_rift.IsClosed)
                    FinishJump();
                return;
            }

            // A modal takes Esc before the flight does.
            bool isCancelPressed = _input.Cancel.WasPressedThisFrame() && !_ui.TryConsumeBack();
            // The game stops behind the menu; only Esc is read, and it closes Settings before the menu.
            Time.timeScale = IsMenuOpen ? 0f : 1f;
            if (IsMenuOpen)
            {
                if (isCancelPressed && _ui.IsOpen<SettingsWindow>())
                    _ui.Close<SettingsWindow>();
                else if (isCancelPressed)
                    _ui.Close<GameMenuWindow>();
                return;
            }
            if (isCancelPressed && _commandMenu.IsOpen)
            {
                _commandMenu.Hide();
                isCancelPressed = false;
            }
            if (_input.OpenMap.WasPressedThisFrame() || _isPreview && isCancelPressed)
            {
                _manager.ExitToMap();
                return;
            }
            Vector2 point = _input.Point.ReadValue<Vector2>();
            if (_isPreview)
            {
                ReadPreviewClicks(point);
                return;
            }

            if ((!_warp.IsActive || _warp.IsAligning) && _space.Rebase(_ship))
                _pilot.OnOriginShift();

            if (_input.Inventory.WasPressedThisFrame())
                ToggleInventory();
            if (IsDockBusy)
            {
                TickDocking(isCancelPressed);
                return;
            }

            if (isCancelPressed && _orbitOrder != null)
            {
                EndOrbitOrder();
                isCancelPressed = false;
            }
            if (isCancelPressed && !_pilot.IsOrdering)
            {
                if (!_contextHud.Cancel())
                    OpenGameMenu();
                return;
            }

            ReadContextClick(point);
            ReadOrbitKey();
            bool confirm = _input.Confirm.WasPressedThisFrame() && _view.pixelRect.Contains(point);
            if (confirm && _commandMenu.IsOpen)
            {
                if (!_commandMenu.Contains(point))
                    _commandMenu.Hide();
                confirm = false;
            }
            if (confirm)
            {
                bool hitPanel = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                confirm = !hitPanel && _menuCommandFrame != Time.frameCount;
                if (confirm && _orbitOrder != null)
                {
                    ConfirmOrbitOrder();
                    confirm = false;
                }
                if (confirm && _pilot.Phase == MoveOrderPhase.Radius && PickTarget(point) is int picked && picked >= 0 && _targets[picked] is Station)
                {
                    // A, then a click on a station: go there instead of to a point near it.
                    SelectTarget(picked);
                    _menuTarget = picked;
                    OnFlightCommand(FlightCommand.Approach);
                    confirm = false;
                }
                if (confirm && !_pilot.IsOrdering)
                {
                    int target = PickTarget(point);
                    if (target >= 0)
                        SelectTarget(target);
                    else
                        _contextHud.TrySelect(point);
                    confirm = false;
                }
            }
            if (_input.Interact.WasPressedThisFrame() && !_warp.IsActive)
            {
                if (_contextHud.IsPreviewActive)
                    _contextHud.Interact();
                else if (TryDock())
                    return;
            }

            if (_input.Jump.WasPressedThisFrame())
                TryJump();
            if (_rift != null)
                return;
            if (_isJumpPending && _input.FollowShip.WasPressedThisFrame())
            {
                CancelWarp();
                ShowMessage("Jump cancelled");
            }
            ReadWarpInput();
            _warp.Tick(Time.deltaTime);
            if (_isJumpPending && !_warp.IsActive)
            {
                BeginJump();
                return;
            }
            if (_warp.IsActive || _input.OrderMove.WasPressedThisFrame())
                EndOrbitOrder();
            if (_warp.IsActive)
                return;
            SteerClear();
            UpdateCruise();

            OrbitCameraCommand camera = _input.Camera.Read();
            _pilot.Tick(new PlayerPilotCommand(
                GetOrderRay(point, camera.IsLooking),
                _input.OrderMove.WasPressedThisFrame(),
                confirm,
                isCancelPressed,
                _input.ToggleArrival.WasPressedThisFrame(),
                _input.Throttle.ReadValue<float>()),
                Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!_isActive)
                return;

            // LateUpdate: follow the ship after it has moved this frame.
            OrbitCameraCommand input = IsMenuOpen || _manager.Loading.IsLoading ? default : _input.Camera.Read();
            // Scrolling a station list must not zoom the camera behind it.
            if (IsDocked && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                input = default;
            UpdateFlightCamera(input);
            UpdateShipLines();
            if (_isPreview)
            {
                _contextHud.ShowSystemTargets(_scaledCamera, _targets, _cameraPosition, _isTracking ? _targetIndex : -1, null);
                _hud.ShowStatus(DescribePreview());
                return;
            }
            _pilot.RefreshOrder();
            UpdateOrbitOrder();
            ClearReachedPoint();

            double3 fromStar = _space.ToSystem(_ship.transform.position);
            _stations.Tick(_space, fromStar, _warp.IsActive ? _warpTarget : null);
            if (math.lengthsq(fromStar) > 0d)
                _sunLight.transform.rotation = Quaternion.LookRotation(new Vector3((float)fromStar.x, (float)fromStar.y, (float)fromStar.z));

            if (IsDocked)
            {
                // The station page has the screen to itself.
                _contextHud.ResetSystemTargets();
                _hud.ShowStatus(null);
                _hud.ShowLocked(null);
                return;
            }

            if (_contextHud.IsPreviewActive)
            {
                _contextHud.UpdatePreview(_ship.transform.position, _space.ToLocal(_sampleSignal), _space.ToLocal(_sampleWreck),
                    _space.ToLocal(_sampleDock), _space.ToLocal(_sampleOtherDock));
            }
            else
            {
                SpaceObject target = _targets[_targetIndex];
                double distance = math.max(0d, math.length(target.Position - fromStar) - target.Radius);
                _contextHud.ShowSystemTargets(_scaledCamera, _targets, _cameraPosition, _isTracking ? _targetIndex : -1, DistanceUnits.Format(distance));
            }
            if (_rift != null)
            {
                _hud.ShowStatus(new FlightStatus(_manager.Database.Get(_jumpTo).Name) { Verb = "Lacuna Drive" });
                _hud.ShowLocked(null);
                return;
            }
            bool showStatus = IsJumpPointSelected || _warp.IsActive || _ship.IsCruiseOn || _orbitOrder != null || _freeFocus.HasValue || Time.unscaledTime < _showStatusUntil;
            _hud.ShowStatus(IsDockBusy ? DescribeDocking() : showStatus ? DescribeStatus() : DescribeDockOffer());
            _hud.ShowLocked(_lockedPoint.HasValue ? _space.ToLocal(_lockedPoint.Value) : null);
        }

        private void OnDestroy()
        {
            if (_contextHud != null && _pilot != null)
                _contextHud.ApproachRequested -= _pilot.Approach;
            if (_pilot != null)
                _pilot.OrderLocked -= OnOrderLocked;
            if (_commandMenu != null)
                _commandMenu.CommandRequested -= OnFlightCommand;
            _input?.Dispose();
            // The manager outlives this scene.
            if (_manager != null)
            {
                _manager.Saving -= WriteShipPose;
                _manager.Settings.Changed -= ApplySettings;
            }
            Time.timeScale = 1f;
        }
        #endregion

        #region Public API
        /// <summary>Receives [UI] from the Boot scene, before Initialize.</summary>
        public void Bind(UIRoot ui) => _ui = ui;

        public void Initialize(GameModeManager manager)
        {
            _manager = manager;
            _input = new SystemViewInput();
            _view = _camera.GetComponent<Camera>();
            _view.farClipPlane = LocalFarPlane;
            _localCameraMask = _view.cullingMask;
            _commandMenu.CommandRequested += OnFlightCommand;
            _hud.SetLandingChoices(SystemViewInput.WarpLandingKeys, Array.ConvertAll(LandingDistances, DistanceUnits.Format));
            _contextHud.ApproachRequested += _pilot.Approach;
            _pilot.OrderLocked += OnOrderLocked;
            _manager.Saving += WriteShipPose;
            _manager.Settings.Changed += ApplySettings;
        }

        /// <summary>
        /// The flown ship's model, textures and skin stay loaded until the Game scene closes, as does the station library.
        /// Station parts are loaded later, near each station (<see cref="StationStreamer"/>).
        /// </summary>
        public async Task LoadAsync(AssetScope scope)
        {
            TextAsset pool = await scope.LoadAsync<TextAsset>(StationPool.Address);
            _stationPool = StationPool.Parse(pool.text);
            _stations = new StationStreamer(_stationPool, scope, _content.transform);
            string id = GameData.Player.Ship.ItemId;
            _shipData = GameData.Ships.Get(id)
                ?? throw new InvalidOperationException($"{nameof(SystemViewMode)}: Ship.json has no ship '{id}'.");
            _shipMesh = await scope.LoadAsync<Mesh>(_shipData.Mesh);
            _shipMaterial = await scope.LoadAsync<Material>(ShipDatabase.MaterialAddress);
            _thrusterMaterial = await scope.LoadAsync<Material>(ShipDatabase.ThrusterMaterialAddress);
            _shipBase = await scope.LoadAsync<Texture2D>(_shipData.Textures.Base);
            _shipDecoration = await scope.LoadAsync<Texture2D>(_shipData.Textures.Skin1);
            _shipPanels = await scope.LoadAsync<Texture2D>(_shipData.Textures.Skin2);
            _shipGlow = await scope.LoadAsync<Texture2D>(_shipData.Textures.Glow);

            await LoadSkin(scope, (GameData.Database.GetItem(id) as ShipItem)?.Hull);
        }

        public void Enter(ModeContext context)
        {
            if (!context.HasGalaxy)
            {
                Debug.LogError($"{nameof(SystemViewMode)}: entered without a galaxy.", this);
                return;
            }

            _content.SetActive(true);
            _isPreview = context.IsPreview;
            if (_isPreview)
                _homeView ??= (_targetIndex, _isTracking, _lockedPoint, _freeFocus.HasValue ? _followDistance : _camera.TargetDistance, _camera.Pitch);
            _freeFocus = null;
            _focusBody = null;
            _focusOffset = double3.zero;
            if (_shownGalaxy != context.GalaxyIndex)
            {
                GalaxyData galaxy = _manager.Database.Get(context.GalaxyIndex);
                _builder.Build(galaxy);
                _shownGalaxyBuilding = context.GalaxyIndex;
                BuildTargets(galaxy);
                _stations.SetSystem(_targets);
                _contextHud.ResetSystemTargets();
                _shownGalaxy = context.GalaxyIndex;
            }
            RefreshJumpPoint();

            _sunRotationOutside = _sunLight.transform.rotation;
            _sunColorOutside = _sunLight.color;
            _sunLight.color = _builder.StarLightColor;
            if (_isPreview)
            {
                _isTracking = false;
                _hud.SetShip(null);
                _hud.ShowLocked(null);
                if (_ship != null)
                    _ship.gameObject.SetActive(false);
            }
            else
            {
                if (_homeView.HasValue)
                    (_targetIndex, _isTracking, _lockedPoint, _, _) = _homeView.Value;
                if (_ship == null)
                {
                    _space = new SystemSpace();
                    _warp = new WarpController(_space);
                    _targetIndex = Math.Min(1, _builder.Bodies.Count - 1);
                    _ship = SpawnShip(_builder.Bodies[_targetIndex]);
                    RestoreDock();
                }
                _ship.gameObject.SetActive(true);
                if (_arrivedFrom != ModeContext.NoGalaxy)
                    PlaceArrival();
                _hud.SetShip(_ship.transform);
                _pilot.Possess(_ship, _space);
                _hud.ShowSpeed(_ship.CurrentSpeed, _ship.TargetSpeed, _ship.TopSpeed, false);
            }
            _targetIndex = Mathf.Clamp(_targetIndex, 0, _targets.Count - 1);
            UpdateFlightCamera(default);
            // Only now the camera knows how far out this system lets it go.
            if (_isPreview)
            {
                FocusWholeSystem();
                _focusOffset = double3.zero;
                _camera.JumpTo((float)_fitDistance, OrbitViewPitch);
            }
            else if (_homeView.HasValue)
            {
                _camera.JumpTo(_homeView.Value.distance, _homeView.Value.pitch);
                _homeView = null;
            }
            ApplySettings();
            ShowStationScreen();
            _input.Enable();
            _isActive = true;
        }

        public void Exit()
        {
            if (_rift != null)
                EndRift();
            if (_isActive)
            {
                _pilot.CancelPlacement();
                EndOrbitOrder();
                _commandMenu.Hide();
                _contextHud.ClearPreview();
                _sunLight.transform.rotation = _sunRotationOutside;
                _sunLight.color = _sunColorOutside;
            }
            _isActive = false;
            _input?.Disable();
            if (_ui != null)
                _ui.CloseOwnedBy(this);
            Time.timeScale = 1f;
            _content.SetActive(false);
        }

        /// <summary>Toggles the local example targets used to validate the flight HUD.</summary>
        public void ToggleHudPreview()
        {
            if (!_isActive || _isPreview || _rift != null)
                return;

            if (_contextHud.IsPreviewActive)
            {
                _contextHud.ClearPreview();
                return;
            }
            Vector3 ship = _ship.transform.position;
            Vector3 right = _view.transform.right;
            Vector3 forward = Vector3.ProjectOnPlane(_view.transform.forward, Vector3.up).normalized;
            _sampleSignal = _space.ToSystem(ship + 70 * forward - 22 * right);
            _sampleWreck = _space.ToSystem(ship + 49 * forward - 38 * right);
            _sampleDock = _space.ToSystem(ship + 88 * forward + 48 * right);
            _sampleOtherDock = _space.ToSystem(ship - 38 * forward - 42 * right);
            _contextHud.BeginPreview(_space.ToLocal(_sampleSignal), _space.ToLocal(_sampleWreck), _space.ToLocal(_sampleDock), _space.ToLocal(_sampleOtherDock));
        }

        #endregion

        #region Private Methods
        /// <summary>Puts the scene origin above the body's day side, with the ship facing the body and the star behind the camera.</summary>
        // A skin is only looks: whatever is wrong with it, the game still starts, with the ship's own.
        private async Task LoadSkin(AssetScope scope, string hull)
        {
            _hasSkin = false;
            if (string.IsNullOrWhiteSpace(_shipSkin))
                return;

            try
            {
                AppearanceItem skin = GameData.Database.FindAppearance(_shipSkin);
                if (skin == null || skin.Ship != hull)
                    throw new InvalidOperationException($"Item.json has no skin '{_shipSkin}' for {hull}.");
                if (!ColorUtility.TryParseHtmlString(skin.Tint, out _skinTint))
                    throw new FormatException($"'{skin.Tint}' is not a colour like #FF8800.");

                _skinBase = await LoadSkinTexture(scope, skin, AppearanceItem.BaseFile);
                _skinDecoration = await LoadSkinTexture(scope, skin, AppearanceItem.DecorationFile);
                _hasSkin = true;
            }
            catch (Exception error) when (!(error is OperationCanceledException))
            {
                Debug.LogError($"{nameof(SystemViewMode)}: skin not applied. {error.Message}", this);
            }
        }

        private static async Task<Texture2D> LoadSkinTexture(AssetScope scope, AppearanceItem skin, string file) =>
            skin.Files.Contains(file) ? await scope.LoadAsync<Texture2D>(AppearanceItem.AddressOf(skin.Key, file)) : null;

        private void WriteShipPose()
        {
            if (_ship == null || _space == null)
                return;

            // Mid-jump the clip is moving the ship; save where it started.
            double3 position = _rift != null ? _beforeJump.position : _space.ToSystem(_ship.transform.position);
            Quaternion rotation = _rift != null ? _beforeJump.rotation : _ship.transform.rotation;
            NavRouteState route = _manager.Session.Player.Route;
            route.ShipPosition = new[] { position.x, position.y, position.z };
            route.ShipRotation = new[] { rotation.x, rotation.y, rotation.z, rotation.w };
        }

        private Ship SpawnShip(CelestialBody body)
        {
            // UnityEngine.Random on purpose: the spawn is per visit, not part of the galaxy, so it is not seeded.
            double towardStar = math.degrees(math.atan2(-body.Position.z, -body.Position.x));
            double bearing = towardStar + UnityEngine.Random.Range(-SpawnSpread, SpawnSpread);
            double3 spawn = SystemLayout.OnOrbit(body.Position, body.Radius + _spawnAltitude, bearing);
            _space.Origin = spawn;

            Quaternion facing = Quaternion.LookRotation(_space.ToLocal(body.Position), Vector3.up);
            // A saved pilot comes back where they were, standing still.
            NavRouteState route = _manager.Session.Player.Route;
            if (route.ShipPosition != null)
            {
                _space.Origin = new double3(route.ShipPosition[0], route.ShipPosition[1], route.ShipPosition[2]);
                if (route.ShipRotation != null)
                    facing = new Quaternion(route.ShipRotation[0], route.ShipRotation[1], route.ShipRotation[2], route.ShipRotation[3]);
            }

            var root = new GameObject("PlayerShip");
            root.transform.SetParent(_content.transform, false);
            root.transform.SetPositionAndRotation(Vector3.zero, facing);
            var model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(root.transform, false);
            model.GetComponent<MeshFilter>().sharedMesh = _shipMesh;
            model.GetComponent<MeshRenderer>().sharedMaterial = _shipMaterial;

            Ship ship = root.AddComponent<StandardShip>();
            ship.Configure(StatsOf(_shipData.Flight));
            AddThrusters(model.transform, ship);
            if (!ColorUtility.TryParseHtmlString(_shipData.WindowColor, out Color window))
                window = Color.white;
            root.AddComponent<ShipPaint>().Apply(
                _hasSkin && _skinBase != null ? _skinBase : _shipBase,
                _hasSkin && _skinDecoration != null ? _skinDecoration : _shipDecoration,
                _shipPanels, _shipGlow, window, _hasSkin ? _skinTint : Color.white);
            if (route.ShipPosition != null)
                ship.Halt();
            return ship;
        }

        private void AddThrusters(Transform model, Ship ship)
        {
            foreach (ShipThruster thruster in _shipData.Thrusters)
            {
                var plume = new GameObject("Thruster", typeof(MeshFilter), typeof(MeshRenderer));
                plume.transform.SetParent(model, false);
                // The mesh runs along +Z; turned round so the plume leaves the stern.
                plume.transform.SetLocalPositionAndRotation(
                    new Vector3(thruster.Position[0], thruster.Position[1], thruster.Position[2]), Quaternion.Euler(0f, 180f, 0f));
                plume.transform.localScale = new Vector3(thruster.Width, thruster.Height, thruster.Length);
                plume.GetComponent<MeshFilter>().sharedMesh = ThrusterMesh.Shared;
                MeshRenderer glow = plume.GetComponent<MeshRenderer>();
                glow.sharedMaterial = _thrusterMaterial;
                glow.shadowCastingMode = ShadowCastingMode.Off;
                glow.receiveShadows = false;
                plume.AddComponent<ThrusterPlume>().Follow(ship);
            }
        }

        private static ShipStats StatsOf(ShipFlight flight) => new ShipStats(
            flight.MaxSpeed, flight.Acceleration, flight.TurnRate, flight.TurnAcceleration, flight.MaxOrderRadius, flight.OrbitRadius,
            flight.CruiseSpeed, flight.CruiseAcceleration, flight.CruiseTurnRate, flight.CruiseChargeTime,
            flight.WarpSpeed, flight.WarpAcceleration, flight.WarpDeceleration);

        private void BuildTargets(GalaxyData galaxy)
        {
            _targets.Clear();
            _targets.AddRange(_builder.Bodies);
            if (galaxy.Star != null)
                _targets.AddRange(SystemLayout.CreateSites(galaxy.Star, _builder.Bodies, _stationPool, _shownGalaxyBuilding));
            double farthest = 1000d, outerOrbit = 0d;
            foreach (SpaceObject target in _targets)
            {
                farthest = math.max(farthest, math.length(target.Position) + target.Radius);
                if (target is Planet)
                    outerOrbit = math.max(outerOrbit, math.length(target.Position));
            }
            // One more orbit step past the last planet (orbits grow x1.7), and always clear of every body.
            _boundaryRadius = math.max(outerOrbit * BoundaryOrbitStep, farthest * 1.1d);
            _systemRadius = _boundaryRadius;
            _builder.ShowBoundary(_boundaryRadius);
        }

        private void UpdateFlightCamera(OrbitCameraCommand input)
        {
            double vertical = math.radians(_view.fieldOfView * 0.5d);
            double horizontal = math.atan(math.tan(vertical) * _view.aspect);
            _fitDistance = _systemRadius * 1.12d / math.sin(math.min(vertical, horizontal));
            _camera.SetLogarithmicZoom((float)_fitDistance, ZoomStep, (float)(_focusBody?.ClosestFocusDistance ?? 0d));
            Vector3 localPivot = _isPreview ? Vector3.zero : _rift != null ? _jumpPivot : _ship.transform.position;
            _camera.SetPivot(localPivot);
            _camera.Tick(new OrbitCameraCommand(Vector2.zero, 0f, input.Look, input.IsLooking && (_rightDragged || _rift != null), input.Zoom), Time.deltaTime);

            float distance = _camera.Distance;
            double centreBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.85f, (float)(distance / _fitDistance)));
            double3 localFocus = _isPreview ? double3.zero : _space.ToSystem(localPivot);
            _shipFocus = math.lerp(localFocus, double3.zero, centreBlend);
            ReadFreeCamera();
            _focusOffset *= math.exp(-FocusGlideRate * Time.deltaTime);
            if (math.length(_focusOffset) < distance * 1e-4)
                _focusOffset = double3.zero;
            _focus = (_freeFocus ?? _shipFocus) + _focusOffset;
            Vector3 back = -_view.transform.forward;
            _cameraPosition = _focus + new double3(back.x, back.y, back.z) * distance;
            _cameraFromShip = _cameraPosition - localFocus;

            double3 fromLocal = _focus - localFocus;
            _showsLocal = !_isPreview && distance <= LocalCameraLimit && math.length(fromLocal) <= LocalFocusLimit;
            Vector3 viewPivot = _showsLocal ? localPivot + new Vector3((float)fromLocal.x, (float)fromLocal.y, (float)fromLocal.z) : localPivot;
            _view.transform.position = viewPivot + back * Mathf.Min(distance, LocalCameraLimit);
            _view.cullingMask = _showsLocal ? _localCameraMask : _gizmo != null ? 1 << _gizmo.gameObject.layer : 0;
            double shipDistance = math.distance(_cameraPosition, localFocus);
            if (_gizmo != null)
            {
                // When the local camera is not at the real one, scaling the gizmo about the real camera keeps its picture identical.
                double gizmoScale = _showsLocal ? 1d : math.min(1d, LocalCameraLimit / shipDistance);
                double3 trueCamera = _showsLocal ? _space.ToSystem(_view.transform.position) : _cameraPosition;
                float pixel = (float)(MetresPerPixel(shipDistance) * gizmoScale);
                _gizmo.SetProjection(_space, _view.transform.position, trueCamera, gizmoScale, pixel, shipDistance, _view.transform.rotation);
            }
            _builder.ShowSatelliteOrbits(_focusBody, _targets);
            _builder.Sync(_cameraPosition);
            _scaledCamera.transform.SetPositionAndRotation(Vector3.zero, _view.transform.rotation);
            _scaledCamera.fieldOfView = _view.fieldOfView;
            if (_warpEffect != null)
                _warpEffect.Apply(_isPreview ? null : _warp, _view, _scaledCamera, _ship != null ? _ship.transform : null, distance);
            _scaledCamera.farClipPlane = Mathf.Max(100000f, (float)((_fitDistance + _systemRadius * 2d) * SolarSystemBuilder.Scale));
            _builder.UpdateLod(_scaledCamera);
            if (!_isPreview)
                _hud.SetProjection(_showsLocal ? null : _scaledCamera, _space.Origin - _cameraPosition, (float)shipDistance);
        }

        /// <summary>The trail behind the ship, and the line to where it is flying until it gets there or starts to orbit.</summary>
        private void UpdateShipLines()
        {
            if (_gizmo == null)
                return;
            if (_isPreview || _rift != null || IsDocked)
            {
                _gizmo.ClearTrail();
                _gizmo.HideCourse();
                return;
            }
            double3 ship = _space.ToSystem(_ship.transform.position);
            _gizmo.ShowTrail(ship);
            if (_ship.HasDestination && !_ship.IsOrbiting && !_warp.IsActive && !IsDockBusy && _pilot.Destination is double3 destination)
                _gizmo.ShowCourse(_view, ship, destination, _hud.LockMarkerRadius);
            else
                _gizmo.HideCourse();
        }

        /// <summary>The target-position marker goes away once the ship is there. An orbit keeps it, as its centre.</summary>
        private void ClearReachedPoint()
        {
            if (!_lockedPoint.HasValue || _ship.HasDestination || _warp.IsActive || _orbitOrder != null)
                return;
            // Two turning circles: a point flown through is let go of that far out when the ship cannot turn onto it.
            if (math.distance(_space.ToSystem(_ship.transform.position), _lockedPoint.Value) <= _ship.MinOrbitRadius * 2f)
                _lockedPoint = null;
        }

        private double MetresPerPixel(double distance) =>
            distance * 2d * math.tan(math.radians(_view.fieldOfView * 0.5d)) / math.max(1, _view.pixelHeight);

        /// <summary>Middle-drag grabs the view and moves the camera off the ship; X follows the ship again at the old zoom.</summary>
        private void ReadFreeCamera()
        {
            if (IsMenuOpen || _manager.Loading.IsLoading || _rift != null)
                return;

            if (_input.FollowShip.WasPressedThisFrame() && _isPreview)
                FocusWholeSystem();
            else if (_input.FollowShip.WasPressedThisFrame() && _freeFocus.HasValue)
            {
                SetFocus(null);
                _camera.GlideTo(_followDistance);
            }

            Vector2 point = _input.Point.ReadValue<Vector2>();
            if (_input.PanCamera.WasPressedThisFrame())
            {
                _panStart = point;
                _isPanning = false;
            }
            if (!_input.PanCamera.IsPressed())
            {
                _isPanning = false;
                return;
            }
            // The wheel is easy to press by accident while scrolling, so a small slip does not let go of the ship.
            if (!_isPanning && (point - _panStart).sqrMagnitude <= ContextClickSlop * ContextClickSlop)
                return;
            if (!_isPanning)
            {
                _isPanning = true;
                _panStart = point;
            }
            if (!_freeFocus.HasValue)
                SetFocus(_focus);
            _focusBody = null;
            Vector2 drag = point - _panStart;
            _panStart = point;
            Vector3 move = _view.transform.rotation * new Vector3(-drag.x, -drag.y, 0f);
            double3 focus = _freeFocus.Value + new double3(move.x, move.y, move.z) * MetresPerPixel(_camera.Distance);
            double fromStar = math.length(focus);
            _freeFocus = fromStar > _boundaryRadius ? focus * (_boundaryRadius / fromStar) : focus;
        }

        /// <summary>Glides the camera to a point in the system, or back to the ship with null.</summary>
        private void SetFocus(double3? focus, SpaceObject body = null)
        {
            if (!_freeFocus.HasValue)
                _followDistance = _camera.TargetDistance;
            _freeFocus = focus;
            _focusBody = body;
            _focusOffset = _focus - (focus ?? _shipFocus);
        }

        /// <summary>Without a ship to go back to, the camera goes back to the star with everything in view.</summary>
        private void FocusWholeSystem()
        {
            SetFocus(double3.zero, _targets[0]);
            _camera.GlideTo((float)_fitDistance);
        }

        private void BeginOrbitOrder(string name, SpaceObject body, double3 center, double minRadius, double radius)
        {
            EndOrbitOrder();
            _pilot.CancelPlacement();
            double3 ship = _space.ToSystem(_ship.transform.position);
            // Stations may be circled closer than the ship turns at full speed; it slows down for that.
            double closest = body is Station ? body.KeepOutRadius : math.max(minRadius, _ship.MinOrbitRadius);
            _orbitOrder = new OrbitOrder(name, center, body?.Radius ?? 0d, closest, radius, ship);
            _viewBeforeOrbit = (_freeFocus, _focusBody, _camera.TargetDistance, _camera.Pitch);
            // Wide enough for the circle with room to drag it out, and for the ship too when it is not far off.
            double extent = math.clamp(math.distance(ship, center), _orbitOrder.Radius * 1.5d, _orbitOrder.Radius * 3d);
            SetFocus(center, body);
            _camera.GlideTo((float)(extent * 1.1d / math.sin(math.radians(_view.fieldOfView * 0.5d))), OrbitViewPitch);
        }

        private void UpdateOrbitOrder()
        {
            if (_orbitOrder == null)
                return;

            Vector2 point = _input.Point.ReadValue<Vector2>();
            // Only a moving pointer sets the distance, so the camera gliding or zooming under it changes nothing.
            if (_input.PointerDelta.ReadValue<Vector2>() != Vector2.zero && !_input.ContextClick.IsPressed() && !_input.PanCamera.IsPressed() &&
                _view.pixelRect.Contains(point))
            {
                Vector3 direction = _scaledCamera.ScreenPointToRay(point).direction;
                _orbitOrder.Drag(_cameraPosition, new double3(direction.x, direction.y, direction.z),
                    MetresPerPixel(math.distance(_cameraPosition, _orbitOrder.Center)), _boundaryRadius);
            }
            _orbitGizmo.Show(_orbitOrder, _space.ToSystem(_ship.transform.position), _cameraPosition,
                _view.transform.rotation, (float)MetresPerPixel(1d), _gizmo);
            _hud.ShowOrbit(_scaledCamera, ScaledPoint(_orbitOrder.Handle), _orbitOrder.Label);
        }

        private void ConfirmOrbitOrder()
        {
            OrbitOrder order = _orbitOrder;
            EndOrbitOrder();
            _pilot.NavigateTo(order.Center, true, (float)order.Radius);
            ShowMessage($"Orbit {order.Name} at {DistanceUnits.Format(order.Altitude)}");
        }

        /// <summary>Drops the orbit being placed, if any, and puts the camera back where it was.</summary>
        private void EndOrbitOrder()
        {
            if (_orbitOrder == null)
                return;
            _orbitOrder = null;
            _orbitGizmo.Hide();
            _hud.HideOrder();
            float followDistance = _followDistance;
            SetFocus(_viewBeforeOrbit.focus, _viewBeforeOrbit.body);
            _followDistance = followDistance;
            _camera.GlideTo(_viewBeforeOrbit.distance, _viewBeforeOrbit.pitch);
        }

        private Ray GetOrderRay(Vector2 point, bool isLooking)
        {
            // The pointer can leave the Game view while using the Editor; a ray from the ship keeps the last radius and tilt.
            // Right-drag turns the camera, so it must not also tilt the order.
            if (!_pilot.IsOrdering || isLooking && _pilot.Phase == MoveOrderPhase.Height || !_view.pixelRect.Contains(point))
                return new Ray(_ship.transform.position, Vector3.forward);

            Ray ray = _view.ScreenPointToRay(point);
            // The camera was placed last frame: since then a fast ship has moved on and the origin may have shifted under it.
            // A following camera is taken relative to the ship as it is now; a free one stays where it is in the system.
            double3 camera = _freeFocus.HasValue ? _cameraPosition : _space.ToSystem(_ship.transform.position) + _cameraFromShip;
            Vector3 nearOffset = ray.origin - _view.transform.position;
            return new Ray(_space.ToLocal(camera) + nearOffset, ray.direction);
        }

        private Vector3 ScaledPoint(double3 target)
        {
            double3 point = (target - _cameraPosition) * SolarSystemBuilder.Scale;
            return new Vector3((float)point.x, (float)point.y, (float)point.z);
        }

        private int PickTarget(Vector2 point)
        {
            return _contextHud.IsPreviewActive ? -1 : _contextHud.PickSystemTarget(point, _isTracking ? _targetIndex : -1);
        }

        // The latest locked move order becomes the G warp destination, until a body is selected again.
        private void OnOrderLocked(double3 point) => _lockedPoint = ClampToBoundary(point);

        private double3 ClampToBoundary(double3 point)
        {
            double length = math.length(point);
            return length > _boundaryRadius * BoundaryReturn ? point * (_boundaryRadius * BoundaryReturn / length) : point;
        }

        /// <summary>Curves the ship round a body or station in its way, and back in at the boundary. It slows for that but never stops.</summary>
        private void SteerClear()
        {
            double3 ship = _space.ToSystem(_ship.transform.position);
            Vector3 forward = _ship.transform.forward;
            Vector3 right = _ship.transform.right;
            string around = null;
            Vector3? steer = null;
            float limit = float.PositiveInfinity;
            double fromStar = math.length(ship);
            if (fromStar > _boundaryRadius)
            {
                double3 inward = -ship / fromStar;
                around = BoundaryName;
                steer = CollisionAvoidance.Leave(new Vector3((float)inward.x, (float)inward.y, (float)inward.z), forward, right);
                if (_pilot.Destination is double3 outside && math.length(outside) > _boundaryRadius)
                    _ship.ClearDestination();
            }

            double nearest = double.MaxValue;
            float lookAhead = _ship.TurnRadius * AvoidTurns + _ship.CurrentSpeed * AvoidSeconds;
            foreach (SpaceObject target in _targets)
            {
                if (target is JumpPoint || IsOrbitTarget(target))
                    continue;
                double3 toBody = target.Position - ship;
                double room = math.length(toBody) - target.KeepOutRadius;
                if (room >= nearest || room > lookAhead)
                    continue;

                Vector3? toGoal = _ship.HasDestination ? _ship.Destination - _ship.transform.position : (Vector3?)null;
                if (!CollisionAvoidance.TrySteer(new Vector3((float)toBody.x, (float)toBody.y, (float)toBody.z), (float)target.KeepOutRadius,
                    forward, right, toGoal, lookAhead, out Vector3 direction))
                    continue;

                nearest = room;
                around = target.Name;
                steer = direction;
                limit = CollisionAvoidance.SpeedLimit((float)room, forward, direction, _ship.Stats.TurnRate);
                // A point inside is never reached: pass it and fly on.
                if (_pilot.Destination is double3 inside && math.distance(inside, target.Position) < target.KeepOutRadius)
                    _ship.ClearDestination();
            }

            _ship.SteerOverride = steer;
            _ship.SpeedLimit = limit;
            if (around != null && around != _steeringAround)
                ShowMessage(around == BoundaryName ? "System boundary: steering back" : $"Steering around {around}");
            _steeringAround = around;
        }

        private bool IsOrbitTarget(SpaceObject target) => _ship.HasDestination && _ship.ArrivalMode == ArrivalMode.Orbit
            && _pilot.Destination is double3 centre && centre.Equals(target.Position);

        private void UpdateCruise()
        {
            if (_input.Cruise.WasPressedThisFrame())
            {
                if (_ship.IsCruiseOn)
                {
                    _ship.StopCruise();
                    ShowMessage("Exited cruise");
                }
                else if (!_ship.StartCruise())
                    ShowMessage(_refusal = "Too close to cruise");
            }
            if (!_ship.IsCruiseOn || !TryFindBodyAhead(out string body))
                return;
            _ship.StopCruise();
            ShowMessage($"Cruise ended: too close to {body}");
        }

        /// <summary>A star, planet or moon the ship is closing on and would enter the keep-out zone of if it braked any later.</summary>
        private bool TryFindBodyAhead(out string body)
        {
            double3 ship = _space.ToSystem(_ship.transform.position);
            Vector3 forward = _ship.transform.forward;
            double speed = _ship.CurrentSpeed;
            double braking = speed * speed / (2d * _ship.Stats.CruiseAcceleration);
            foreach (CelestialBody target in _builder.Bodies)
            {
                double3 toBody = target.Position - ship;
                if (math.length(toBody) - target.KeepOutRadius > braking || math.dot(toBody, new double3(forward.x, forward.y, forward.z)) <= 0d)
                    continue;
                body = target.Name;
                return true;
            }
            body = null;
            return false;
        }

        private void ShowMessage(string message)
        {
            _warpMessage = message;
            _showStatusUntil = Time.unscaledTime + 2f;
        }

        private void SelectTarget(int index)
        {
            _lockedPoint = null;
            _targetIndex = index;
            _isTracking = true;
        }

        private void OpenGameMenu() => _ui.Open<GameMenuWindow>((new Action(OpenSettings), new Action(ReturnToMenu), new Action(_manager.Quit),
            _manager.Session.IsPersistent ? new Func<bool>(_manager.SaveGame) : null), this);

        private void ReturnToMenu() => _ = _manager.ReturnToMenu();

        private void OpenSettings() => _ui.Open<SettingsWindow>(new SettingsContext
        {
            Store = _manager.Settings,
            Capture = _manager.KeyCapture,
            Ask = question => _ui.Open<ConfirmModal>(question, this),
        }, this);

        private void ApplySettings()
        {
            GameSettings settings = _manager.Settings.Value;
            _input.ApplyKeys(settings.Keys);
            _hud.SetPinned(settings.ShipReadoutPinned);
            _hud.SetLandingChoices(Array.ConvertAll(new[] { "Landing1", "Landing2", "Landing3", "Landing4" }, KeyName),
                Array.ConvertAll(LandingDistances, DistanceUnits.Format));
            _contextHud.InteractKey = KeyName("Interact");
            CanvasScaleBase.Apply(_content.transform, settings.UiScale);
        }

        private string KeyName(string id) => KeyBindings.KeyName(_manager.Settings.Value.Keys, id);

        /// <summary>A system that is only looked at: left-click names a target, right-click offers Focus.</summary>
        private void ReadPreviewClicks(Vector2 point)
        {
            ReadContextClick(point);
            if (!_input.Confirm.WasPressedThisFrame() || !_view.pixelRect.Contains(point))
                return;
            if (_commandMenu.IsOpen)
            {
                if (!_commandMenu.Contains(point))
                    _commandMenu.Hide();
                return;
            }
            if (_menuCommandFrame == Time.frameCount || _ui.IsPointerOverUI(point))
                return;
            int target = PickTarget(point);
            if (target >= 0)
                SelectTarget(target);
        }

        private void ReadContextClick(Vector2 point)
        {
            if (_input.ContextClick.WasPressedThisFrame())
            {
                _rightClickStart = point;
                _rightDragged = false;
            }
            if (_input.ContextClick.IsPressed() && (point - _rightClickStart).sqrMagnitude > ContextClickSlop * ContextClickSlop)
            {
                _rightDragged = true;
                _commandMenu.Hide();
            }
            if (!_input.ContextClick.WasReleasedThisFrame() || _rightDragged || !_view.pixelRect.Contains(point)
                || _ui.IsPointerOverUI(point))
                return;

            if (_orbitOrder != null)
            {
                EndOrbitOrder();
                return;
            }
            if (_pilot.IsOrdering)
            {
                _pilot.CancelPlacement();
                return;
            }
            _menuTarget = PickTarget(point);
            if (_menuTarget >= 0)
                SelectTarget(_menuTarget);
            if (_isPreview)
            {
                if (_menuTarget >= 0)
                    _commandMenu.ShowFocusOnly(point, _targets[_menuTarget].Name);
                else
                    _commandMenu.Hide();
                return;
            }
            if (_menuTarget < 0)
                _menuPoint = SpacePoint(point);
            string title = _menuTarget >= 0 ? _targets[_menuTarget].Name
                : $"Space · {DistanceUnits.Format(math.distance(_menuPoint, _space.ToSystem(_ship.transform.position)))}";
            _commandMenu.Show(point, title, _menuTarget >= 0 ? _targets[_menuTarget] : null, _warp.IsAligning, _warp.IsActive);
        }

        /// <summary>O orbits what the open menu is for; otherwise, like G, the locked point or else the selected target.</summary>
        private void ReadOrbitKey()
        {
            if (!_input.Orbit.WasPressedThisFrame() || _warp.IsActive)
                return;
            if (!_commandMenu.IsOpen)
            {
                if (!_lockedPoint.HasValue && !_isTracking)
                {
                    ShowMessage(_refusal = "Select a target or point to orbit");
                    return;
                }
                _menuTarget = _lockedPoint.HasValue ? -1 : _targetIndex;
                _menuPoint = _lockedPoint ?? _menuPoint;
            }
            if (_menuTarget >= 0 && !_targets[_menuTarget].Allows(FlightCommand.Orbit))
                return;
            _commandMenu.Hide();
            OnFlightCommand(FlightCommand.Orbit);
        }

        /// <summary>Where a click on empty space lands: the pointer ray meets the horizontal plane through the ship.</summary>
        private double3 SpacePoint(Vector2 point)
        {
            Vector3 direction = _view.ScreenPointToRay(point).direction;
            double3 dir = new double3(direction.x, direction.y, direction.z);
            double shipY = _space.ToSystem(_ship.transform.position).y;
            double t = (shipY - _cameraPosition.y) / dir.y;
            // Ray almost parallel to the plane or pointing away: use the camera's orbit distance along the ray instead.
            if (math.abs(dir.y) < 1e-3 || t <= 0d || double.IsNaN(t))
                t = _camera.Distance;
            return ClampToBoundary(_cameraPosition + dir * t);
        }

        private void OnFlightCommand(FlightCommand command)
        {
            _menuCommandFrame = Time.frameCount;
            if (_rift != null)
                return;
            if (command == FlightCommand.Jump)
            {
                TryJump();
                return;
            }
            if (command == FlightCommand.Stop)
            {
                _warpMessage = CancelWarp() ? "Exiting warp" : "Stopping";
                _ship.Stop();
                _pilot.CancelPlacement();
                _showStatusUntil = Time.unscaledTime + 2f;
                return;
            }
            if (command == FlightCommand.Focus)
            {
                SpaceObject body = _targets[_menuTarget];
                EndOrbitOrder();
                SetFocus(body.Position, body);
                _camera.GlideTo((float)body.FocusDistance);
                return;
            }
            if (_warp.IsActive)
                return;
            if (_menuTarget < 0 || _menuTarget >= _targets.Count)
            {
                // Only a chosen command makes the clicked point the target position (and G's warp destination).
                _lockedPoint = _menuPoint;
                if (command == FlightCommand.Orbit)
                    BeginOrbitOrder("point", null, _menuPoint, 0d, PointOrbitRadius);
                else
                    _pilot.NavigateTo(_menuPoint, false, 0f);
                return;
            }

            SpaceObject target = _targets[_menuTarget];
            if (command == FlightCommand.Warp)
            {
                StartWarp(target);
                return;
            }
            double clearance = target.LandingRadius;
            if (command == FlightCommand.Orbit)
            {
                BeginOrbitOrder(target.Name, target, target.Position, target.KeepOutRadius * OrbitKeepOutMargin, clearance);
                return;
            }
            double3 fromTarget = _space.ToSystem(_ship.transform.position) - target.Position;
            double distance = math.length(fromTarget);
            if (distance <= clearance)
            {
                _ship.Stop();
                _pilot.CancelPlacement();
                return;
            }
            _pilot.NavigateTo(target.Position + fromTarget * (clearance / distance), false, 0f);
        }

        private void StartWarp(SpaceObject target)
        {
            _pilot.CancelPlacement();
            bool started = _warp.TryBegin(_ship, target, LandingDistances[_landingIndex], out _refusal);
            _warpTarget = started ? target : null;
            _warpMessage = started ? null : _refusal;
            _showStatusUntil = Time.unscaledTime + 2f;
        }

        private void ReadWarpInput()
        {
            int step = (_input.NextTarget.WasPressedThisFrame() ? 1 : 0) - (_input.PreviousTarget.WasPressedThisFrame() ? 1 : 0);
            if (step != 0)
            {
                SelectTarget((_targetIndex + step + _targets.Count) % _targets.Count);
                _warpMessage = null;
                _showStatusUntil = Time.unscaledTime + 2f;
            }
            for (int i = 0; i < _input.LandingDistance.Length; i++)
            {
                if (!_input.LandingDistance[i].WasPressedThisFrame())
                    continue;
                _landingIndex = i;
                _warpMessage = null;
                _showStatusUntil = Time.unscaledTime + 2f;
            }
            if (!_input.Warp.WasPressedThisFrame())
                return;
            if (CancelWarp())
            {
                _warpMessage = "Exiting warp";
                _showStatusUntil = Time.unscaledTime + 2f;
                return;
            }
            if (_lockedPoint.HasValue)
            {
                _pilot.CancelPlacement();
                _warpTarget = null;
                _warpMessage = _warp.TryBegin(_ship, _lockedPoint.Value, LockedName, LandingDistances[_landingIndex], out _refusal) ? null : _refusal;
                _showStatusUntil = Time.unscaledTime + 2f;
                return;
            }
            StartWarp(_targets[_targetIndex]);
        }

        private FlightStatus DescribePreview()
        {
            bool isWhole = _focusBody == _targets[0];
            return new FlightStatus(isWhole || _focusBody == null ? _manager.Database.Get(_shownGalaxy).Name : _focusBody.Name)
            {
                Verb = isWhole || _focusBody == null ? "Viewing" : "Focus",
                Primary = (KeyName("OpenMap"), "Back to map"),
                Secondary = (KeyName("FollowShip"), "Whole system"),
            };
        }

        private FlightStatus DescribeStatus()
        {
            if (_orbitOrder != null)
                return new FlightStatus(_orbitOrder.Name)
                {
                    Verb = "Orbit", Value = _orbitOrder.Label, Primary = (KeyHint.LeftMouse, "Set"), Secondary = ("Esc", "Cancel"),
                };
            bool isIdle = !IsJumpPointSelected && !_warp.IsActive && !_ship.IsCruiseOn && Time.unscaledTime >= _showStatusUntil;
            FlightStatus status = !isIdle ? DescribeFlight()
                : _focusBody != null ? new FlightStatus(_focusBody.Name) { Verb = "Focus" } : new FlightStatus("Free camera");
            if (_freeFocus.HasValue)
                status.Secondary = (KeyName("FollowShip"), "Back to ship");
            return status;
        }

        private FlightStatus DescribeFlight()
        {
            if (_isJumpPending)
                return new FlightStatus(_warp.TargetName)
                {
                    Verb = "Lacuna Drive", Value = _warp.IsAligning ? null : $"{DistanceUnits.Format(_warp.Speed)}/s",
                    Progress = _warp.SpoolUp, Primary = (KeyName("FollowShip"), "Cancel jump"),
                };
            if (_warp.IsAligning)
                return new FlightStatus(_warp.TargetName) { Verb = "Aligning to", Progress = _warp.SpoolUp, Primary = (KeyName("Warp"), "Cancel warp") };
            if (_warp.IsExiting)
                return new FlightStatus("Exiting warp") { Value = $"{DistanceUnits.Format(_warp.Speed)}/s" };
            if (_warp.IsActive)
                return new FlightStatus(_warp.TargetName)
                {
                    Verb = "Warp", Value = $"{DistanceUnits.Format(_warp.Speed)}/s", Progress = _warp.SpoolUp, Primary = (KeyName("Warp"), "Exit warp"),
                };
            bool isMessageDue = Time.unscaledTime < _showStatusUntil;
            if (_ship.IsCruiseOn && !(isMessageDue && _warpMessage != null))
                return _ship.IsCruising
                    ? new FlightStatus("Cruise") { Value = $"{DistanceUnits.Format(_ship.CurrentSpeed)}/s", Primary = (KeyName("Cruise"), "Exit cruise") }
                    : new FlightStatus("Charging cruise") { Progress = _ship.CruiseCharge, Primary = (KeyName("Cruise"), "Cancel") };
            if (IsJumpPointSelected && !(isMessageDue && _warpMessage != null))
                return DescribeJumpPoint();
            if (_warpMessage != null)
                return new FlightStatus(_warpMessage) { IsRefused = _warpMessage == _refusal };
            return new FlightStatus(_lockedPoint.HasValue ? LockedName : _targets[_targetIndex].Name)
            {
                Landing = _landingIndex, Primary = (KeyName("Warp"), "Warp"),
            };
        }
        #endregion
    }
}
