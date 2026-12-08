using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>The menu Esc opens in game. The opener passes what the entries do.</summary>
    public sealed class GameMenuWindow : WindowUI<(Action openSettings, Action mainMenu, Action quit, Func<bool> save)>
    {
        #region Inspector
        [SerializeField] private Button _resume;
        [SerializeField] private Button _save;
        [SerializeField] private PaletteTint _saveLabel;
        [SerializeField, Tooltip("Right side of Save game: the answer to the last press.")]
        private TMP_Text _saveNote;
        [SerializeField] private Button _settings;
        [SerializeField] private Button _mainMenu;
        [SerializeField] private Button _quit;
        #endregion

        #region State
        private Action _openSettings;
        private Action _toMainMenu;
        private Action _quitGame;
        private Func<bool> _saveGame;
        #endregion

        #region Private Methods
        protected override void OnInitialize()
        {
            _resume.onClick.AddListener(Close);
            _save.onClick.AddListener(Save);
            _settings.onClick.AddListener(() => _openSettings());
            _mainMenu.onClick.AddListener(() => _toMainMenu());
            _quit.onClick.AddListener(() => _quitGame());
        }

        protected override void OnOpen((Action openSettings, Action mainMenu, Action quit, Func<bool> save) data)
        {
            _openSettings = data.openSettings;
            _toMainMenu = data.mainMenu;
            _quitGame = data.quit;
            _saveGame = data.save;
            _save.interactable = _saveGame != null;
            _saveLabel.Token = _saveGame != null ? UIColorToken.Ink : UIColorToken.Dim;
            _saveNote.text = string.Empty;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_resume.gameObject);
        }

        private void Save()
        {
            bool saved = _saveGame();
            _saveNote.text = saved ? "Saved" : "Can't save";
            _saveNote.GetComponent<PaletteTint>().Token = saved ? UIColorToken.Mute : UIColorToken.Coral;
        }
        #endregion
    }
}
