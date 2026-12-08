using System;
using System.Collections.Generic;
using System.Globalization;
using AstralDeep.Data;
using AstralDeep.UI;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.MainMenu
{
    /// <summary>One row per save, in the order given, the first selected. A double click loads.</summary>
    public sealed class LoadGameWindow
        : WindowUI<(IReadOnlyList<PlayerSaveState> saves, Action<PlayerSaveState> load, Action<PlayerSaveState> delete)>
    {
        #region Constants
        private const float DoubleClickSeconds = 0.4f;
        #endregion

        #region Inspector
        [SerializeField, Tooltip("Scroll content; its layout group places the rows.")]
        private RectTransform _list;
        [SerializeField] private SaveRowView _rowPrefab;
        [SerializeField] private Button _delete;
        [SerializeField] private Button _load;
        #endregion

        #region State
        private readonly List<SaveRowView> _rows = new List<SaveRowView>();
        private (IReadOnlyList<PlayerSaveState> saves, Action<PlayerSaveState> load, Action<PlayerSaveState> delete) _data;
        private int _selected;
        private float _clickedAt;
        #endregion

        #region Public API
        /// <summary>"1 h 12 min" or "4 min".</summary>
        public static string FormatPlayed(double seconds)
        {
            var played = TimeSpan.FromSeconds(Math.Max(0d, seconds));
            return played.TotalHours >= 1d ? $"{(int)played.TotalHours} h {played.Minutes} min" : $"{played.Minutes} min";
        }

        /// <summary>"Today 14:32" or "5 Dec 21:08", in the player's time zone; empty when unknown.</summary>
        public static string FormatSaved(string utcIso, DateTime now)
        {
            if (!DateTime.TryParse(utcIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime utc))
                return string.Empty;

            DateTime saved = utc.ToLocalTime();
            return saved.ToString(saved.Date == now.Date ? "'Today' HH:mm" : "d MMM HH:mm", CultureInfo.InvariantCulture);
        }
        #endregion

        #region Private Methods
        protected override void OnInitialize()
        {
            _delete.onClick.AddListener(() => _data.delete(_data.saves[_selected]));
            _load.onClick.AddListener(() => _data.load(_data.saves[_selected]));
        }

        protected override void OnOpen((IReadOnlyList<PlayerSaveState> saves, Action<PlayerSaveState> load, Action<PlayerSaveState> delete) data)
        {
            _data = data;
            _selected = 0;
            _clickedAt = -1f;
            ShowRows();
        }

        private void ShowRows()
        {
            foreach (SaveRowView old in _rows)
            {
                // Destroy waits for the end of the frame; hidden, it takes no space meanwhile.
                old.gameObject.SetActive(false);
                if (Application.isPlaying)
                    Destroy(old.gameObject);
                else
                    DestroyImmediate(old.gameObject);
            }

            _rows.Clear();
            for (int i = 0; i < _data.saves.Count; i++)
            {
                int index = i;
                PlayerSaveState save = _data.saves[i];
                SaveRowView row = Instantiate(_rowPrefab, _list);
                row.name = "Row " + i;
                row.Bind(save.Player.Profile.PilotName, save.Player.Route.PlaceName, FormatPlayed(save.PlayedSeconds),
                    FormatSaved(save.LastSavedUtcIso, DateTime.Now), () => Click(index));
                _rows.Add(row);
            }

            _delete.interactable = _load.interactable = _data.saves.Count > 0;
            Highlight();
        }

        private void Click(int index)
        {
            bool isDoubleClick = index == _selected && Time.unscaledTime - _clickedAt < DoubleClickSeconds;
            _selected = index;
            _clickedAt = Time.unscaledTime;
            Highlight();
            if (isDoubleClick)
                _data.load(_data.saves[index]);
        }

        private void Highlight()
        {
            for (int i = 0; i < _rows.Count; i++)
                _rows[i].SetSelected(i == _selected);
        }
        #endregion
    }
}
