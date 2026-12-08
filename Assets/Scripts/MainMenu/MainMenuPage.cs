using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AstralDeep.MainMenu
{
    /// <summary>The first screen. Continue, Load game and the ship exist only when there is a save.</summary>
    public sealed class MainMenuPage : PageUI
    {
        #region Inspector
        [SerializeField] private Button _continue;
        [SerializeField] private TMP_Text _continueNote;
        [SerializeField] private Button _newGame;
        [SerializeField] private Button _loadGame;
        [SerializeField] private Button _settings;
        [SerializeField] private Button _quit;
        [SerializeField] private TMP_Text _version;
        #endregion

        #region State
        private MainMenuData _data;
        #endregion

        #region Private Methods
        protected override void OnInitialize()
        {
            _continue.onClick.AddListener(() => _data.Continue());
            _newGame.onClick.AddListener(() => _data.NewGame());
            _loadGame.onClick.AddListener(() => _data.LoadGame());
            _settings.onClick.AddListener(() => _data.Settings());
            _quit.onClick.AddListener(() => _data.Quit());
        }

        protected override void OnOpen(object data)
        {
            _data = (MainMenuData)data;
            bool hasSave = _data.LastPilot != null;
            _continue.gameObject.SetActive(hasSave);
            _loadGame.gameObject.SetActive(hasSave);
            _continueNote.text = _data.LastPilot ?? string.Empty;
            _version.text = Application.version;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject((hasSave ? _continue : _newGame).gameObject);
        }
        #endregion
    }
}
