using System;
using System.Collections.Generic;
using System.Globalization;
using AstralDeep.Data;
using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.MainMenu
{
    /// <summary>Asks for the pilot's name and starter ship, the first one selected. The opener starts the game.</summary>
    public sealed class NewGameWindow
        : WindowUI<(IReadOnlyList<(ShipItem item, ShipDefinition hull)> ships, Action<string, string> begin)>
    {
        #region Inspector
        [SerializeField] private TMP_InputField _name;
        [SerializeField] private Button _start;
        [SerializeField] private RectTransform _cards;
        [SerializeField] private ShipCardView _cardPrefab;
        [SerializeField, Tooltip("Named \"Ship_<first word of the ship's name>\".")]
        private Texture2D[] _pictures;
        #endregion

        #region State
        private readonly List<ShipCardView> _views = new List<ShipCardView>();
        private (IReadOnlyList<(ShipItem item, ShipDefinition hull)> ships, Action<string, string> begin) _data;
        private int _selected;
        #endregion

        #region Private Methods
        protected override void OnInitialize()
        {
            _name.onValueChanged.AddListener(_ => Validate());
            _name.onSubmit.AddListener(_ => Submit());
            _start.onClick.AddListener(Submit);
        }

        protected override void OnOpen((IReadOnlyList<(ShipItem item, ShipDefinition hull)> ships, Action<string, string> begin) data)
        {
            _data = data;
            ShowCards();
            Select(0);
            _name.text = string.Empty;
            Validate();
            _name.Select();
            _name.ActivateInputField();
        }

        private void ShowCards()
        {
            foreach (ShipCardView old in _views)
            {
                // Destroy waits for the end of the frame; hidden, it takes no space meanwhile.
                old.gameObject.SetActive(false);
                if (Application.isPlaying)
                    Destroy(old.gameObject);
                else
                    DestroyImmediate(old.gameObject);
            }

            _views.Clear();
            for (int i = 0; i < _data.ships.Count; i++)
            {
                (ShipItem item, ShipDefinition hull) = _data.ships[i];
                int index = i;
                ShipCardView card = Instantiate(_cardPrefab, _cards);
                card.name = item.Id;
                string pictureName = "Ship_" + item.Name.Split('-')[0];
                card.Bind(item.Name, item.Role,
                    string.Format(CultureInfo.InvariantCulture, "{0:0} m/s    {1:0.0} AU/s", hull.Flight.MaxSpeed, hull.Flight.WarpSpeed),
                    Array.Find(_pictures, texture => texture.name == pictureName), () => Select(index));
                _views.Add(card);
            }
        }

        private void Select(int index)
        {
            _selected = index;
            for (int i = 0; i < _views.Count; i++)
                _views[i].SetSelected(i == index);
        }

        private void Validate() => _start.interactable = _name.text.Trim().Length > 0 && _data.ships.Count > 0;

        private void Submit()
        {
            string pilot = _name.text.Trim();
            if (pilot.Length > 0 && _data.ships.Count > 0)
                _data.begin(pilot, _data.ships[_selected].item.Id);
        }
        #endregion
    }
}
