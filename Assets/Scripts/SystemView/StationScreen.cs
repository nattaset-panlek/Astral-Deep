using System;
using System.Collections.Generic;
using System.Linq;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// The page of a docked ship: a station bar with tabs, a list on the left and the chosen thing on the right.
    /// Everything it changes goes through <see cref="PlayerCommands"/>.
    /// </summary>
    public sealed class StationScreen : MonoBehaviour
    {
        #region Constants
        private enum Tab { Fitting, Jobs, Market, Workshop, Storage }

        private const string CreditSprite = "<sprite name=\"credit\" tint=1>";
        #endregion

        #region Inspector
        [Header("Bar")]
        [SerializeField] private TMP_Text _station;
        [SerializeField, Tooltip("Fitting, Jobs, Market, Workshop, Storage.")]
        private ChoiceRow _tabs;
        [SerializeField] private TMP_Text _money;
        [SerializeField] private Button _undock;

        [Header("List")]
        [SerializeField] private TMP_Text _listTitle;
        [SerializeField, Tooltip("Two choices over the list: Buy/Sell, Cargo hold/Station storage.")]
        private ChoiceRow _views;
        [SerializeField] private TMP_Text _firstView;
        [SerializeField] private TMP_Text _secondView;
        [SerializeField] private RectTransform _list;
        [SerializeField] private StationRow _rowPrefab;
        [SerializeField] private TMP_Text _nothing;

        [Header("Detail")]
        [SerializeField] private GameObject _detail;
        [SerializeField] private TMP_Text _detailTitle;
        [SerializeField] private TMP_Text _detailText;
        [SerializeField] private GameObject _stepper;
        [SerializeField] private Button _less;
        [SerializeField] private Button _more;
        [SerializeField] private TMP_Text _quantity;
        [SerializeField] private Button _action;
        [SerializeField] private TMP_Text _actionLabel;
        [SerializeField] private TMP_Text _reason;

        [Header("Fitting")]
        [SerializeField, Tooltip("Equipment, cargo hold and mission slots under the ship.")]
        private GameObject _slots;
        [SerializeField] private TMP_Text _cargoTitle;
        [SerializeField] private RectTransform _equipment;
        [SerializeField] private RectTransform _cargo;
        [SerializeField] private RectTransform _mission;
        [SerializeField] private ItemSlotView _slotPrefab;
        #endregion

        #region State
        private sealed class Entry
        {
            public string ItemId;
            public int InstanceId;
            public int Quantity;
            public string Value;
            public bool IsFitted;
        }

        private readonly List<StationRow> _rows = new List<StationRow>();
        private PlayerCommands _player;
        private Action _leave;
        private string _key;
        private int _technology;
        private Tab _tab;
        private int _view;
        private int _selected;
        private int _count = 1;
        private bool _isBound;
        #endregion

        #region Unity Lifecycle
        private void OnDestroy() => Unsubscribe();
        #endregion

        #region Public API
        public void Show(string station, string key, int technology, PlayerCommands player, Action leave)
        {
            Bind();
            Unsubscribe();
            _player = player;
            _player.Changed += Refresh;
            _leave = leave;
            _key = key;
            _technology = technology;
            _station.text = station;
            gameObject.SetActive(true);
            Open(Tab.Fitting);
        }

        public void Hide()
        {
            Unsubscribe();
            gameObject.SetActive(false);
        }
        #endregion

        #region Private Methods
        private void Bind()
        {
            if (_isBound)
                return;
            _isBound = true;
            _tabs.Bind(tab => Open((Tab)tab));
            _views.Bind(view =>
            {
                _view = view;
                Select(0);
            });
            _undock.onClick.AddListener(() => _leave?.Invoke());
            _less.onClick.AddListener(() => Step(-1));
            _more.onClick.AddListener(() => Step(1));
            _action.onClick.AddListener(Act);
        }

        private void Unsubscribe()
        {
            if (_player != null)
                _player.Changed -= Refresh;
        }

        private void Open(Tab tab)
        {
            _tab = tab;
            _view = 0;
            Select(0);
        }

        private void Select(int index)
        {
            _selected = index;
            _count = 1;
            Refresh();
        }

        private void Step(int by)
        {
            _count += by;
            Refresh();
        }

        private ItemContainer Station => _player.Storage(_key);

        private Item ItemOf(Entry entry) => GameData.Database.GetItem(entry.ItemId);

        private static string Money(long amount) => $"{CreditSprite} {amount:N0}";

        private List<Entry> Entries()
        {
            int ship = _player.Ship.InstanceId;
            switch (_tab)
            {
                case Tab.Fitting:
                    // Stored modules too: a ship without its hold module could never carry one back aboard.
                    return _player.ModulesOf(ship).Select(held => From(held, "Fitted", true))
                        .Concat(ModulesIn(_player.Inventory).Select(held => From(held, "In cargo")))
                        .Concat(ModulesIn(Station).Select(held => From(held, "In station")))
                        .ToList();
                case Tab.Market when _view == 0:
                    return GameData.Database.Items
                        .Where(item => item is ModuleItem || item is ResourceItem resource && resource.MinTechnology <= _technology)
                        .Where(item => _player.PriceOf(item.Id) > 0)
                        .Select(item => new Entry { ItemId = item.Id, Quantity = 99, Value = Money(_player.PriceOf(item.Id)) })
                        .ToList();
                case Tab.Market:
                    return _player.Inventory.All.Where(held => _player.PriceOf(held.ItemId) > 0)
                        .Select(held => From(held, Money(_player.PriceOf(held.ItemId)))).ToList();
                case Tab.Storage:
                    return (_view == 0 ? _player.Inventory : Station).All.Select(held => From(held, held.Quantity.ToString())).ToList();
                default:
                    return new List<Entry>();
            }
        }

        private static IEnumerable<ItemInstance> ModulesIn(ItemContainer place) =>
            place.All.Where(held => GameData.Database.GetItem(held.ItemId) is ModuleItem);

        private static Entry From(ItemInstance held, string value, bool isFitted = false) =>
            new Entry { ItemId = held.ItemId, InstanceId = held.InstanceId, Quantity = held.Quantity, Value = value, IsFitted = isFitted };

        private void Refresh()
        {
            List<Entry> entries = Entries();
            _selected = Mathf.Clamp(_selected, 0, Math.Max(0, entries.Count - 1));
            _tabs.Show((int)_tab);
            _money.text = Money(_player.Credits);
            ShowViews();
            _listTitle.text = _tab switch
            {
                Tab.Fitting => "Modules",
                Tab.Jobs => "Job board",
                Tab.Market => "Market",
                Tab.Workshop => "Workshop",
                _ => "Storage",
            };
            _nothing.text = _tab switch
            {
                Tab.Jobs => "No jobs posted",
                Tab.Workshop => "Workshop is closed",
                Tab.Fitting => "No modules",
                _ => "Nothing here",
            };
            _nothing.gameObject.SetActive(entries.Count == 0);

            for (int i = 0; i < entries.Count; i++)
            {
                if (i == _rows.Count)
                    _rows.Add(Instantiate(_rowPrefab, _list));
                int index = i;
                Item item = ItemOf(entries[i]);
                _rows[i].gameObject.SetActive(true);
                _rows[i].Show(item?.Name ?? entries[i].ItemId, entries[i].Value, i == _selected, () => Select(index));
            }
            for (int i = entries.Count; i < _rows.Count; i++)
                _rows[i].gameObject.SetActive(false);

            ShowDetail(entries.Count == 0 ? null : entries[_selected]);
            ShowSlots();
        }

        private void ShowViews()
        {
            bool hasViews = _tab == Tab.Market || _tab == Tab.Storage;
            _views.gameObject.SetActive(hasViews);
            if (!hasViews)
                return;
            _firstView.text = _tab == Tab.Market ? "Buy" : "Cargo hold";
            _secondView.text = _tab == Tab.Market ? "Sell" : "Station";
            _views.Show(_view);
        }

        private void ShowDetail(Entry entry)
        {
            _detail.SetActive(entry != null);
            if (entry == null)
                return;

            Item item = ItemOf(entry);
            bool hasCount = _tab == Tab.Market || _tab == Tab.Storage;
            _count = Mathf.Clamp(_count, 1, Math.Max(1, entry.Quantity));
            _detailTitle.text = item?.Name ?? entry.ItemId;
            _stepper.SetActive(hasCount);
            _quantity.text = _tab == Tab.Market && _view == 0 ? _count.ToString() : $"{_count} / {entry.Quantity}";

            string text = item?.Description;
            string reason = null;
            string action;
            if (_tab == Tab.Market)
            {
                long total = (long)_player.PriceOf(entry.ItemId) * _count;
                bool isBuying = _view == 0;
                action = isBuying ? "Buy" : "Sell";
                text += $"\n\n{(isBuying ? "Cost" : "Receive")}  {Money(total)}\nBalance after  {Money(_player.Credits + (isBuying ? -total : total))}";
                if (isBuying && total > _player.Credits)
                    reason = $"{Money(total - _player.Credits)} short";
                else if (isBuying && !_player.Inventory.CanAdd(entry.ItemId, _count))
                    reason = "Cargo hold is full";
            }
            else if (_tab == Tab.Storage)
            {
                action = _view == 0 ? "Store" : "Take";
                if (_view == 1 && !_player.Inventory.CanAdd(entry.ItemId, _count))
                    reason = "Cargo hold is full";
            }
            else
                action = entry.IsFitted ? "Remove" : "Fit";

            _detailText.text = text;
            _actionLabel.text = action;
            _action.interactable = reason == null;
            _reason.text = reason ?? string.Empty;
        }

        private void Act()
        {
            List<Entry> entries = Entries();
            if (_selected >= entries.Count)
                return;

            Entry entry = entries[_selected];
            int ship = _player.Ship.InstanceId;
            bool done = _tab switch
            {
                Tab.Market when _view == 0 => _player.TryBuy(_player.Inventory, entry.ItemId, _count),
                Tab.Market => _player.TrySell(_player.Inventory, entry.InstanceId, _count),
                Tab.Storage when _view == 0 => _player.Inventory.Move(entry.InstanceId, Station, _count),
                Tab.Storage => Station.Move(entry.InstanceId, _player.Inventory, _count),
                // A module the hold cannot take goes to the station's storage.
                _ => entry.IsFitted
                    ? _player.UnfitModule(ship, entry.InstanceId, _player.Inventory) || _player.UnfitModule(ship, entry.InstanceId, Station)
                    : _player.FitModule(_player.Inventory, entry.InstanceId, ship) || _player.FitModule(Station, entry.InstanceId, ship),
            };
            if (!done)
                _reason.text = _tab != Tab.Fitting ? "Can't do that" : entry.IsFitted ? "Empty the cargo hold first" : "No free slot";
        }

        private void ShowSlots()
        {
            _slots.SetActive(_tab == Tab.Fitting);
            if (_tab != Tab.Fitting)
                return;

            ItemContainer hold = _player.Inventory;
            _cargoTitle.text = $"Cargo hold  {hold.Used} / {_player.CargoCapacity(_player.Ship.InstanceId)}";
            Fill(_equipment, _player.ModulesOf(_player.Ship.InstanceId));
            Fill(_cargo, hold.All.Where(held => GameData.Database.GetItem(held.ItemId)?.Storage != "contract"));
            Fill(_mission, hold.All.Where(held => GameData.Database.GetItem(held.ItemId)?.Storage == "contract"));
        }

        private void Fill(RectTransform into, IEnumerable<ItemInstance> items)
        {
            foreach (Transform old in into)
                Destroy(old.gameObject);
            foreach (ItemInstance held in items)
                Instantiate(_slotPrefab, into).Show(GameData.Database.GetItem(held.ItemId)?.Name ?? held.ItemId, held.Quantity);
        }
        #endregion
    }
}
