using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using AstralDeep.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AstralDeep.Core
{
    /// <summary>
    /// Lives in the Boot scene. Opens and closes the content scenes, loads the galaxy data on the way into Game,
    /// and switches between the <see cref="IGameMode"/>s of the open content scene.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class GameModeManager : MonoBehaviour
    {
        #region Inspector
        [SerializeField, Tooltip("galaxies.json")]
        private TextAsset _galaxyJson;

        [SerializeField, Tooltip("GalaxyLanes.json, from the same generator run as the galaxies.")]
        private TextAsset _laneJson;

        [SerializeField, Tooltip("Content scene opened after Boot. A content scene already open in the Editor wins.")]
        private ContentScene _startScene = ContentScene.Game;

        [SerializeField]
        private GameModeId _startMode = GameModeId.SystemView;

        [SerializeField, Min(0), Tooltip("The system of the developer shortcut: Start Scene = Game plays a pilot that is never saved.")]
        private int _startGalaxyIndex;

        [SerializeField, Tooltip("The ship of the developer shortcut, an id from Item.json.")]
        private string _developerShipId = PlayerCommands.StarterShipId;
        #endregion

        #region State
        private readonly Dictionary<GameModeId, IGameMode> _modes = new Dictionary<GameModeId, IGameMode>();
        private IGameMode _current;
        private readonly AddressablesProvider _assetProvider = new AddressablesProvider();
        private AssetScope _sceneAssets;
        private int _lastGalaxyIndex = ModeContext.NoGalaxy;
        private SettingsApplier _applier;
        #endregion

        #region Properties
        /// <summary>Only set while the Game scene is open; modes get it in <see cref="IGameMode.Initialize"/>.</summary>
        public GalaxyDatabase Database { get; private set; }

        /// <summary>The links between the systems; set and cleared with <see cref="Database"/>.</summary>
        public GalaxyLanes Lanes { get; private set; }

        /// <summary>The open content scene, or null while none is.</summary>
        public ContentScene? CurrentScene { get; private set; }

        /// <summary>Item definitions, kept from boot on. Other code asks <see cref="GameData.Database"/>.</summary>
        public ItemDatabase Items { get; private set; }

        /// <summary>Ship models and base stats, kept from boot on.</summary>
        public ShipDatabase Ships { get; private set; }

        public LoadingService Loading { get; private set; }

        /// <summary>The pilot being played; null outside the Game scene.</summary>
        public GameSessionState Session { get; private set; }

        public SavePersistenceService Saves { get; private set; }

        public SettingsStore Settings { get; private set; }

        public KeyCapture KeyCapture { get; } = new KeyCapture();

        /// <summary>Addressables loads not yet released.</summary>
        public int HeldAssets => _assetProvider.Held;

        /// <summary>The active mode, or null while no scene with modes is open.</summary>
        public GameModeId? CurrentMode => _current?.Id;

        private int HomeGalaxy => Session.Player.Route.CurrentGalaxyIndex;
        #endregion

        #region Events
        public event Action<GameModeId> ModeChanged;

        /// <summary>A content scene is loaded and active; its modes are not initialized yet.</summary>
        public event Action<Scene> SceneLoaded;

        /// <summary>Raised before a save is written: whoever owns live state puts it into <see cref="Session"/>.</summary>
        public event Action Saving;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (_galaxyJson == null || _laneJson == null)
            {
                Debug.LogError($"{nameof(GameModeManager)}: Galaxy Json or Lane Json is not assigned.", this);
                enabled = false;
                return;
            }

            Loading = new LoadingService(
                async () => await Awaitable.NextFrameAsync(destroyCancellationToken),
                () => Time.unscaledDeltaTime);
            Saves = new SavePersistenceService(Path.Combine(Application.persistentDataPath, "Saves"));
            Settings = new SettingsStore(Path.Combine(Application.persistentDataPath, "settings.json"));
            _applier = new SettingsApplier();
            Settings.Changed += ApplySettings;
            ApplySettings();

            GameData.Bind(this);

            // Play pressed on a content scene: it is already open when Boot arrives.
            foreach (ContentScene scene in (ContentScene[])Enum.GetValues(typeof(ContentScene)))
                HideModes(SceneManager.GetSceneByName(scene.ToString()));
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnDestroy()
        {
            KeyCapture.Cancel();
            _applier?.Restore();
            _sceneAssets?.Dispose();
        }

        private void Update()
        {
            if (Session != null && !Loading.IsLoading)
                Session.Save.PlayedSeconds += Time.unscaledDeltaTime;
        }

        private void OnApplicationQuit() => SaveGame();

        private async void Start()
        {
            ContentScene target = _startScene;
            foreach (ContentScene scene in (ContentScene[])Enum.GetValues(typeof(ContentScene)))
            {
                if (SceneManager.GetSceneByName(scene.ToString()).isLoaded)
                    target = scene;
            }

            try
            {
                await Loading.RunAsync(Transition(LoadScreenKind.Boot, target, ModeContext.None));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }
        #endregion

        #region Public API
        /// <summary>Closes the open content scene and opens this one behind the loading screen. False: refused or failed.</summary>
        public Task<bool> OpenSceneAsync(ContentScene scene, ModeContext context) =>
            Loading.RunAsync(Transition(LoadScreenKind.Progress, scene, context));

        /// <summary>Plays this pilot (new game, continue or load). False: refused or failed.</summary>
        public Task<bool> StartGame(PlayerSaveState save) => Loading.RunAsync(
            Transition(LoadScreenKind.Progress, ContentScene.Game, ModeContext.None, new GameSessionState(save, true),
                save.Player.Route.PlaceName));

        /// <summary>False: there is nothing to save, or the file could not be written.</summary>
        public bool SaveGame()
        {
            if (Session == null || !Session.IsPersistent)
                return false;

            Saving?.Invoke();
            if (Database != null && Database.IsValidIndex(HomeGalaxy))
                Session.Player.Route.PlaceName = Database.Get(HomeGalaxy).Name;
            try
            {
                Saves.Save(Session.Save);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogError($"{nameof(GameModeManager)}: could not save. {error.Message}", this);
                return false;
            }
        }

        /// <summary>Saves, then opens the main menu.</summary>
        public Task<bool> ReturnToMenu()
        {
            SaveGame();
            return OpenSceneAsync(ContentScene.MainMenu, ModeContext.None);
        }

        /// <summary>Displays the selection from the map while the player stays in the starting system.</summary>
        public void EnterSystem(int galaxyIndex)
        {
            if (!Database.IsValidIndex(galaxyIndex))
            {
                Debug.LogError($"{nameof(GameModeManager)}: no galaxy at index {galaxyIndex}.", this);
                return;
            }

            _lastGalaxyIndex = galaxyIndex;
            SwitchTo(GameModeId.SystemView, new ModeContext(galaxyIndex, galaxyIndex != HomeGalaxy));
        }

        /// <summary>The pilot comes out of a jump: the system becomes home, is entered and is saved.</summary>
        public void CompleteJump(int galaxyIndex)
        {
            Session.Navigation.Arrive(galaxyIndex);
            SwitchTo(GameModeId.SystemView, new ModeContext(galaxyIndex));
            SaveGame();
        }

        /// <summary>Returns to the galaxy map, keeping the last visited galaxy selected.</summary>
        public void ExitToMap()
        {
            SwitchTo(GameModeId.GalaxyMap, new ModeContext(_lastGalaxyIndex));
        }

        /// <summary>Closes the map and resumes flight in the player's system.</summary>
        public void ResumeFlight()
        {
            SwitchTo(GameModeId.SystemView, new ModeContext(HomeGalaxy));
        }

        /// <summary>Leaves the game; in the Editor it leaves Play mode.</summary>
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void SwitchTo(GameModeId id, ModeContext context)
        {
            if (!_modes.TryGetValue(id, out IGameMode next))
            {
                Debug.LogError($"{nameof(GameModeManager)}: there is no {id} mode in the scene.", this);
                return;
            }

            _current?.Exit();
            _current = next;
            if (context.HasGalaxy)
                _lastGalaxyIndex = context.GalaxyIndex;

            next.Enter(context);
            ModeChanged?.Invoke(id);
        }
        #endregion

        #region Private Methods
        // Only builds the steps: all state changes happen inside them, so a refused request changes nothing.
        private LoadRequest Transition(LoadScreenKind kind, ContentScene target, ModeContext context,
            GameSessionState session = null, string title = null)
        {
            string name = target.ToString();
            var steps = new List<LoadStep>();
            if (CurrentScene is ContentScene open)
            {
                steps.Add(LoadStep.Do("Leave modes", 0.1f, CloseModes));
                steps.Add(LoadStep.RemoveScene(open.ToString(), 0.5f));
                // After the scene, so no object still uses what is released.
                steps.Add(LoadStep.Do("Release scene assets", 0.1f, () => _sceneAssets?.Dispose()));
                steps.Add(new LoadStep("Unload unused assets", 0.3f, async _ => await Resources.UnloadUnusedAssets()));
            }

            if (target == ContentScene.Game)
            {
                string json = null;
                steps.Add(LoadStep.Do("Open galaxy file", 0.1f, () => json = _galaxyJson.text));
                steps.Add(LoadStep.Background("Read galaxies", 1f, () => Database = GalaxyDatabase.FromJson(json)));
                string laneJson = null;
                steps.Add(LoadStep.Do("Open star route file", 0.05f, () => laneJson = _laneJson.text));
                steps.Add(LoadStep.Background("Read star routes", 0.2f, () => Lanes = GalaxyLanes.FromJson(laneJson, Database.Count)));
            }

            if (Items == null)
                steps.Add(new LoadStep("Read items", 0.2f, _ => LoadItems()));

            // Before the scene, so the modes find it in Initialize.
            steps.Add(LoadStep.Do("Begin session", 0.05f,
                () =>
                {
                    Session = target == ContentScene.Game ? session ?? DeveloperSession() : null;
                    if (Session == null)
                        return;

                    Session.Commands = new PlayerCommands(Session.Player, Items, Ships);
                    PlayerCommands commands = Session.Commands;
                    PlayerRuntimeData player = Session.Player;
                    Session.Navigation = new NavCommands(player.Route, Database, Lanes,
                        () => commands.JumpRange(player.Loadout.ShipInstanceId));
                    Session.Commands.GiveStarterShip(Session.IsPersistent ? null : _developerShipId);
                }));

            if (CurrentScene.HasValue || !SceneManager.GetSceneByName(name).isLoaded)
                steps.Add(LoadStep.AddScene(name, 1f));
            steps.Add(LoadStep.Do($"Prepare {name}", 1f, () => PrepareScene(target)));
            steps.Add(new LoadStep($"Load {name} assets", 1f, _ => LoadSceneAssets()));
            steps.Add(LoadStep.Do($"Enter {name}", 1f, () => EnterStartMode(context)));
            return new LoadRequest(kind, title ?? string.Empty, string.Empty, steps.ToArray()) { KeepsCoverOnFailure = true };
        }

        private void ApplySettings() => _applier.Apply(Settings.Value);

        private void CloseModes()
        {
            foreach (IGameMode mode in _modes.Values)
                mode.Exit();

            _modes.Clear();
            _current = null;
            _lastGalaxyIndex = ModeContext.NoGalaxy;
            Database = null;
            Lanes = null;
            Session = null;
            CurrentScene = null;
        }

        private void PrepareScene(ContentScene target)
        {
            Scene scene = SceneManager.GetSceneByName(target.ToString());
            // Skybox and ambient light come from the active scene.
            SceneManager.SetActiveScene(scene);
            CurrentScene = target;
            SceneLoaded?.Invoke(scene);

            foreach (IGameMode mode in ModesIn(scene))
            {
                if (_modes.ContainsKey(mode.Id))
                {
                    Debug.LogError($"{nameof(GameModeManager)}: more than one {mode.Id} mode in the scene.", this);
                    continue;
                }

                _modes.Add(mode.Id, mode);
                mode.Initialize(this);
            }
        }

        // Parsed into objects, so the file itself is not kept.
        private async Task LoadItems()
        {
            using (var scope = new AssetScope(_assetProvider))
            {
                Ships = ShipDatabase.FromJson((await scope.LoadAsync<TextAsset>(ShipDatabase.Address)).text);
                Items = ItemDatabase.FromJson((await scope.LoadAsync<TextAsset>(ItemDatabase.Address)).text);
            }
        }

        private async Task LoadSceneAssets()
        {
            _sceneAssets?.Dispose(); // a retry after a failed leave skips the release step
            _sceneAssets = new AssetScope(_assetProvider);
            foreach (IGameMode mode in _modes.Values)
            {
                if (mode is ILoadsAssets loader)
                    await loader.LoadAsync(_sceneAssets);
            }
        }

        private void EnterStartMode(ModeContext context)
        {
            if (_modes.Count == 0)
                return;

            if (Session != null && !Database.IsValidIndex(HomeGalaxy))
            {
                Debug.LogWarning($"{nameof(GameModeManager)}: the save names system {HomeGalaxy}, which does not exist.", this);
                Session.Player.Route.CurrentGalaxyIndex = _startGalaxyIndex;
            }
            Session?.Navigation.Arrive(HomeGalaxy);

            GameModeId mode = CurrentScene == ContentScene.MainMenu ? GameModeId.MainMenu : _startMode;
            if (mode == GameModeId.SystemView && !context.HasGalaxy)
                context = new ModeContext(HomeGalaxy);
            SwitchTo(mode, context);
        }

        private GameSessionState DeveloperSession()
        {
            var save = new PlayerSaveState();
            save.Player.Route.CurrentGalaxyIndex = _startGalaxyIndex;
            return new GameSessionState(save, false);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => HideModes(scene);

        // As soon as a scene arrives, so nothing of a mode runs or renders before the mode is entered.
        private static void HideModes(Scene scene)
        {
            if (!scene.isLoaded)
                return;

            foreach (IGameMode mode in ModesIn(scene))
                mode.Exit();
        }

        private static IEnumerable<IGameMode> ModesIn(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (IGameMode mode in root.GetComponentsInChildren<IGameMode>(true))
                    yield return mode;
            }
        }
        #endregion
    }
}
