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
    /// <summary>What the inventory shows; the station is null unless docked.</summary>
    public readonly struct InventoryData
    {
        public InventoryData(PlayerCommands player, string station, string stationKey)
        {
            Player = player;
            Station = station;
            StationKey = stationKey;
        }

        public PlayerCommands Player { get; }
        public string Station { get; }
        public string StationKey { get; }
    }

    /// <summary>The ship's hold and mission parcels, and while docked the station's storage.</summary>
    public sealed class InventoryWindow : WindowUI<InventoryData>
    {
        #region Constants
        private enum Place { Cargo, Mission, Storage }

        private const string Contract = "contract";
        #endregion

        #region Inspector
        [SerializeField] private Button _minimize;
        [SerializeField] private GameObject _body;

        [Header("Tree")]
        [SerializeField] private Button _shipHeader;
        [SerializeField] private TMP_Text _shipLabel;
        [SerializeField] private Button _cargo;
        [SerializeField] private Button _mission;
        [SerializeField] private Button _stationHeader;
        [SerializeField] private TMP_Text _stationLabel;
        [SerializeField] private Button _storage;

        [Header("Content")]
        [SerializeField] private TMP_Text _room;
        [SerializeField, Tooltip("Its anchorMax.x follows how full the hold is.")]
        private RectTransform _fill;
        [SerializeField] private RectTransform _grid;
        [SerializeField] private ItemSlotView _slotPrefab;
        [SerializeField] private TMP_Text _count;
        [SerializeField] private TMP_Text _money;
        [SerializeField] private Button _move;
        [SerializeField] private TMP_Text _moveLabel;
        #endregion

        #region State
        private InventoryData _data;
        private Place _place;
        private int _selected;
        private bool _isShipOpen = true;
        private bool _isStationOpen = true;
        #endregion

        #region Private Methods
        protected override void OnInitialize()
        {
            _minimize.onClick.AddListener(() => _body.SetActive(!_body.activeSelf));
            _shipHeader.onClick.AddListener(() =>
            {
                _isShipOpen = !_isShipOpen;
                Refresh();
            });
            _stationHeader.onClick.AddListener(() =>
            {
                _isStationOpen = !_isStationOpen;
                Refresh();
            });
            _cargo.onClick.AddListener(() => Open(Place.Cargo));
            _mission.onClick.AddListener(() => Open(Place.Mission));
            _storage.onClick.AddListener(() => Open(Place.Storage));
            _move.onClick.AddListener(Move);
        }

        protected override void OnOpen(InventoryData data)
        {
            Unsubscribe();
            _data = data;
            _data.Player.Changed += Refresh;
            _body.SetActive(true);
            Open(Place.Cargo);
        }

        protected override void OnClose() => Unsubscribe();

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_data.Player != null)
                _data.Player.Changed -= Refresh;
        }

        private void Open(Place place)
        {
            _place = place;
            _selected = 0;
            Refresh();
        }

        private ItemContainer Container => _place == Place.Storage ? _data.Player.Storage(_data.StationKey) : _data.Player.Inventory;

        private List<ItemInstance> Shown() => Container.All
            .Where(held => _place == Place.Storage || (GameData.Database.GetItem(held.ItemId)?.Storage == Contract) == (_place == Place.Mission))
            .ToList();

        private void Refresh()
        {
            bool isDocked = _data.StationKey != null;
            _shipLabel.text = $"{(_isShipOpen ? "-" : "+")}  Ship";
            _cargo.gameObject.SetActive(_isShipOpen);
            _mission.gameObject.SetActive(_isShipOpen);
            _stationHeader.gameObject.SetActive(isDocked);
            _stationLabel.text = $"{(_isStationOpen ? "-" : "+")}  {_data.Station}";
            _storage.gameObject.SetActive(isDocked && _isStationOpen);
            Tint(_cargo, Place.Cargo);
            Tint(_mission, Place.Mission);
            Tint(_storage, Place.Storage);

            ItemContainer hold = _data.Player.Inventory;
            int capacity = _data.Player.CargoCapacity(_data.Player.Ship.InstanceId);
            _room.text = _place == Place.Cargo ? $"{hold.Used} / {capacity}" : string.Empty;
            _fill.parent.gameObject.SetActive(_place == Place.Cargo);
            _fill.anchorMax = new Vector2(capacity > 0 ? Mathf.Clamp01(hold.Used / (float)capacity) : 0f, 1f);

            List<ItemInstance> items = Shown();
            foreach (Transform old in _grid)
                Destroy(old.gameObject);
            foreach (ItemInstance held in items)
            {
                int id = held.InstanceId;
                Instantiate(_slotPrefab, _grid).Show(GameData.Database.GetItem(held.ItemId)?.Name ?? held.ItemId, held.Quantity, id == _selected, () =>
                {
                    _selected = id;
                    Refresh();
                });
            }
            _count.text = items.Count == 1 ? "1 item" : $"{items.Count} items";
            _money.text = $"<sprite name=\"credit\" tint=1> {_data.Player.Credits:N0}";

            _move.gameObject.SetActive(isDocked && _place != Place.Mission && items.Any(held => held.InstanceId == _selected));
            _moveLabel.text = _place == Place.Storage ? "Move to ship" : "Move to station";
        }

        private void Tint(Button button, Place place) =>
            button.targetGraphic.GetComponent<PaletteTint>().Token = place == _place ? UIColorToken.Selection : UIColorToken.Side;

        private void Move()
        {
            ItemInstance held = Container.GetInstance(_selected);
            if (held == null)
                return;
            ItemContainer to = _place == Place.Storage ? _data.Player.Inventory : _data.Player.Storage(_data.StationKey);
            if (!Container.Move(_selected, to, held.Quantity))
                _count.text = "Cargo hold is full";
        }
        #endregion
    }
}
