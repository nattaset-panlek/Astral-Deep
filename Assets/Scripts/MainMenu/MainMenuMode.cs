using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.UI;
using UnityEngine;

namespace AstralDeep.MainMenu
{
    /// <summary>The menu scene's mode: shows the menu and turns choices into <see cref="GameModeManager"/> calls.</summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuMode : MonoBehaviour, IGameMode, IUIConsumer
    {
        #region Constants
        private const int StartCredits = 40;
        #endregion

        #region Inspector
        [SerializeField, Tooltip("The menu placed on this scene's canvas.")]
        private MainMenuPage _page;
        #endregion

        #region State
        private GameModeManager _manager;
        private UIRoot _ui;
        private MainMenuInput _input;
        private IReadOnlyList<PlayerSaveState> _saves;
        private bool _isActive;
        #endregion

        #region Properties
        public GameModeId Id => GameModeId.MainMenu;
        #endregion

        #region Unity Lifecycle
        private void Update()
        {
            if (!_isActive || _manager.KeyCapture.BlocksInput || !_input.Cancel.WasPressedThisFrame() || _ui.TryConsumeBack())
                return;

            _ui.Close<NewGameWindow>();
            _ui.Close<LoadGameWindow>();
            _ui.Close<SettingsWindow>();
        }

        private void OnDestroy() => _input?.Dispose();
        #endregion

        #region Public API
        /// <summary>Receives [UI] from the Boot scene, before Initialize.</summary>
        public void Bind(UIRoot ui) => _ui = ui;

        public void Initialize(GameModeManager manager)
        {
            _manager = manager;
            _input = new MainMenuInput();
        }

        public void Enter(ModeContext context)
        {
            _ui.ApplyPalette(_page.transform);
            _manager.Settings.Changed += ApplySize;
            ApplySize();
            ShowMenu();
            _input.Enable();
            _isActive = true;
        }

        public void Exit()
        {
            _isActive = false;
            _input?.Disable();
            if (_manager != null)
                _manager.Settings.Changed -= ApplySize;
            if (_page != null)
                _page.Close();
            if (_ui != null)
                _ui.CloseOwnedBy(this);
        }
        #endregion

        #region Private Methods
        private void ApplySize() => CanvasScaleBase.Apply(_page.transform.parent, _manager.Settings.Value.UiScale);

        // Again after a delete: Continue must never point at a pilot that is gone.
        private void ShowMenu()
        {
            _saves = _manager.Saves.LoadAll();
            PlayerSaveState last = _saves.Count > 0 ? _saves[0] : null;
            _page.Open(new MainMenuData
            {
                LastPilot = last == null ? null : last.Player.Route.PlaceName ?? last.Player.Profile.PilotName ?? string.Empty,
                Continue = () => Play(_saves[0]),
                NewGame = OpenNewGame,
                LoadGame = OpenLoadGame,
                Settings = OpenSettings,
                Quit = _manager.Quit,
            });
        }

        private void OpenSettings()
        {
            _ui.Close<NewGameWindow>();
            _ui.Close<LoadGameWindow>();
            _ui.Open<SettingsWindow>(new SettingsContext
            {
                Store = _manager.Settings,
                Capture = _manager.KeyCapture,
                Ask = question => _ui.Open<ConfirmModal>(question, this),
            }, this);
        }

        private void OpenNewGame()
        {
            _ui.Close<LoadGameWindow>();
            _ui.Close<SettingsWindow>();
            var ships = GameData.Ships.All.OrderBy(hull => hull.Id)
                .Select(hull => (item: GameData.Database.GetItem(hull.Id) as ShipItem, hull))
                .Where(ship => ship.item != null)
                .ToList();
            _ui.Open<NewGameWindow>(((IReadOnlyList<(ShipItem, ShipDefinition)>)ships, new Action<string, string>(StartNewPilot)), this);
        }

        private void OpenLoadGame()
        {
            _ui.Close<NewGameWindow>();
            _ui.Close<SettingsWindow>();
            _ui.Open<LoadGameWindow>((_saves, new Action<PlayerSaveState>(Play), new Action<PlayerSaveState>(AskDelete)), this);
        }

        private void AskDelete(PlayerSaveState save) => _ui.Open<ConfirmModal>(new ConfirmData
        {
            Title = $"Delete {save.Player.Profile.PilotName}?",
            Message = "This can't be undone.",
            Cancel = "Keep",
            Confirm = "Delete",
            OnConfirm = () => Delete(save),
        }, this);

        private void Delete(PlayerSaveState save)
        {
            try
            {
                _manager.Saves.Delete(save.SaveId);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Debug.LogError($"{nameof(MainMenuMode)}: could not delete. {error.Message}", this);
            }

            ShowMenu();
            if (_saves.Count > 0)
                OpenLoadGame();
            else
                _ui.Close<LoadGameWindow>();
        }

        private async void Play(PlayerSaveState save)
        {
            // Enter on a selected button can arrive again while the screen is still fading.
            if (_manager.Loading.IsLoading)
                return;

            try
            {
                await _manager.StartGame(save);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private async void StartNewPilot(string pilot, string shipId)
        {
            if (_manager.Loading.IsLoading)
                return;

            var save = new PlayerSaveState();
            save.Player.Profile.PilotName = pilot;
            save.Player.Wallet.Credits = StartCredits;
            save.Player.Loadout.ShipId = shipId;
            // This object is destroyed with the menu scene while the game loads.
            GameModeManager manager = _manager;
            try
            {
                if (await manager.StartGame(save))
                    manager.SaveGame();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
        #endregion
    }
}
