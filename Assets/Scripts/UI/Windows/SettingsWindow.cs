using System;
using System.Collections.Generic;
using System.Linq;
using AstralDeep.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>Display, Audio, Controls and Interface. A choice applies at once; there is no Apply button.</summary>
    public sealed class SettingsWindow : WindowUI<SettingsContext>
    {
        #region Constants
        // Order of the tabs and page objects in the prefab, and of the options in each choice row.
        private static readonly string[] Pages = { "Display", "Audio", "Controls", "Interface" };
        private static readonly string[] Quality = { "Low", "Medium", "High" };
        private static readonly int[] FrameLimits = { 60, 120, 0 };
        private static readonly int[] Scales = { 90, 100, 125, 150 };
        #endregion

        #region Inspector
        [SerializeField] private ChoiceRow _tabs;
        [SerializeField] private GameObject[] _pages;

        [Header("Display")]
        [SerializeField] private ChoiceRow _windowMode;
        [SerializeField] private Button _previousSize;
        [SerializeField] private Button _nextSize;
        [SerializeField] private TMP_Text _size;
        [SerializeField] private ChoiceRow _quality;
        [SerializeField] private ChoiceRow _vsync;
        [SerializeField] private ChoiceRow _frameLimit;

        [Header("Audio")]
        [SerializeField] private Slider _master;
        [SerializeField] private Slider _music;
        [SerializeField] private Slider _effects;
        [SerializeField] private Slider _interfaceVolume;

        [Header("Controls")]
        [SerializeField] private RectTransform _keyRows;
        [SerializeField] private KeyBindingRow _keyRowPrefab;
        [SerializeField] private Button _resetKeys;

        [Header("Interface")]
        [SerializeField] private ChoiceRow _shipReadout;
        [SerializeField] private ChoiceRow _uiScale;
        #endregion

        #region State
        private readonly List<KeyBindingRow> _rows = new List<KeyBindingRow>();
        private List<Vector2Int> _sizes;
        private int _sizeIndex;
        private SettingsContext _context;
        private int _page;
        private string _waitingFor;
        #endregion

        #region Properties
        private GameSettings Value => _context.Store.Value;
        #endregion

        #region Public API
        /// <summary>Shows one of Display, Audio, Controls or Interface.</summary>
        public void ShowPage(string page)
        {
            _context.Capture?.Cancel();
            _waitingFor = null;
            _page = Array.IndexOf(Pages, page);
            Show();
        }
        #endregion

        #region Private Methods
        protected override void OnInitialize()
        {
            _tabs.Bind(i => ShowPage(Pages[i]));
            _windowMode.Bind(i => Set(() => Value.WindowMode = i));
            _previousSize.onClick.AddListener(() => SetSize(_sizeIndex - 1));
            _nextSize.onClick.AddListener(() => SetSize(_sizeIndex + 1));
            _quality.Bind(i => Set(() => Value.Quality = Quality[i]));
            _vsync.Bind(i => Set(() => Value.VSync = i == 1));
            _frameLimit.Bind(i => Set(() => Value.FrameLimit = FrameLimits[i]));
            BindLevel(_master, v => Value.Master = v);
            BindLevel(_music, v => Value.Music = v);
            BindLevel(_effects, v => Value.Effects = v);
            BindLevel(_interfaceVolume, v => Value.Interface = v);
            foreach (KeyBinding binding in KeyBindings.All)
            {
                KeyBindingRow row = Instantiate(_keyRowPrefab, _keyRows);
                row.name = binding.Id;
                row.Bind(binding.Label, () => Listen(binding));
                _rows.Add(row);
            }

            _resetKeys.onClick.AddListener(() =>
            {
                _context.Capture?.Cancel();
                _waitingFor = null;
                Set(Value.Keys.Clear);
            });
            _shipReadout.Bind(i => Set(() => Value.ShipReadoutPinned = i == 1));
            _uiScale.Bind(i => Set(() => Value.UiScale = Scales[i]));
        }

        protected override void OnOpen(SettingsContext context)
        {
            _context = context;
            _waitingFor = null;
            Show();
        }

        protected override void OnClose() => _context?.Capture?.Cancel();

        private void Show()
        {
            _tabs.Show(_page);
            for (int i = 0; i < _pages.Length; i++)
                _pages[i].SetActive(i == _page);

            _windowMode.Show(Value.WindowMode);
            ShowSize();
            _quality.Show(Array.IndexOf(Quality, Value.Quality));
            _vsync.Show(Value.VSync ? 1 : 0);
            _frameLimit.Show(Array.IndexOf(FrameLimits, Value.FrameLimit), !Value.VSync);
            _master.SetValueWithoutNotify(Value.Master);
            _music.SetValueWithoutNotify(Value.Music);
            _effects.SetValueWithoutNotify(Value.Effects);
            _interfaceVolume.SetValueWithoutNotify(Value.Interface);
            for (int i = 0; i < _rows.Count; i++)
            {
                string id = KeyBindings.All[i].Id;
                _rows[i].Show(KeyBindings.KeyName(Value.Keys, id), id == _waitingFor);
            }

            _shipReadout.Show(Value.ShipReadoutPinned ? 1 : 0);
            _uiScale.Show(Array.IndexOf(Scales, Value.UiScale));
        }

        private void ShowSize()
        {
            var current = Value.Width > 0 ? new Vector2Int(Value.Width, Value.Height) : new Vector2Int(Screen.width, Screen.height);
            _sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Append(current)
                .Distinct().OrderBy(size => size.x).ThenBy(size => size.y).ToList();
            _sizeIndex = _sizes.IndexOf(current);
            _size.text = $"{current.x} × {current.y}";
            _previousSize.interactable = _sizeIndex > 0;
            _nextSize.interactable = _sizeIndex < _sizes.Count - 1;
        }

        private void SetSize(int index) => Set(() =>
        {
            Value.Width = _sizes[index].x;
            Value.Height = _sizes[index].y;
        });

        private void BindLevel(Slider slider, Action<float> change) => slider.onValueChanged.AddListener(v =>
        {
            change(v);
            // Not Set: repainting is not needed while dragging.
            _context.Store.Commit();
        });

        private void Listen(KeyBinding binding)
        {
            if (_context.Capture == null)
                return;

            _waitingFor = binding.Id;
            Show();
            // Otherwise Enter or Space would press the selected row again.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            _context.Capture.Begin(path =>
            {
                _waitingFor = null;
                if (path != null)
                    Take(binding, path);
                else
                    Show();
            });
        }

        private void Take(KeyBinding binding, string path)
        {
            KeyBinding other = KeyBindings.UsedBy(Value.Keys, path, binding.Id);
            if (other == null)
            {
                Set(() => KeyBindings.Set(Value.Keys, binding.Id, path));
                return;
            }

            Show();
            _context.Ask?.Invoke(new ConfirmData
            {
                Title = $"{KeyBindings.NameOf(path)} is already {other.Label}",
                Message = $"Swap it with {binding.Label}?",
                Confirm = "Swap keys",
                OnConfirm = () => Set(() => KeyBindings.Set(Value.Keys, binding.Id, path)),
            });
        }

        private void Set(Action change)
        {
            change();
            _context.Store.Commit();
            Show();
        }
        #endregion
    }
}
