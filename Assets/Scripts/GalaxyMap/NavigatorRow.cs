using System;
using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AstralDeep.GalaxyMap
{
    /// <summary>One system in the Navigator: a step or symbol, the name and two values.</summary>
    public sealed class NavigatorRow : MonoBehaviour, IPointerClickHandler
    {
        #region Types
        public enum Symbol
        {
            None,
            Here,
            Destination,
            Marked,
        }
        #endregion

        #region Inspector
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _step;
        [SerializeField] private GameObject _here;
        [SerializeField] private GameObject _destination;
        [SerializeField] private GameObject _marked;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _first;
        [SerializeField] private TMP_Text _second;
        #endregion

        #region State
        private Action _click;
        private Action<Vector2> _openMenu;
        #endregion

        #region Unity Lifecycle
        private void Awake() => _button.onClick.AddListener(() => _click?.Invoke());
        #endregion

        #region Public API
        public void Show(Symbol symbol, string step, string system, string first, string second, bool isPast,
            Action click, Action<Vector2> openMenu)
        {
            gameObject.SetActive(true);
            _here.SetActive(symbol == Symbol.Here);
            _destination.SetActive(symbol == Symbol.Destination);
            _marked.SetActive(symbol == Symbol.Marked);
            _step.text = step;
            _name.text = system;
            _first.text = first;
            _second.text = second;

            UIColorToken ink = isPast ? UIColorToken.Dim : UIColorToken.Ink;
            Tint(_step, isPast ? UIColorToken.Dim : UIColorToken.Mute);
            Tint(_name, ink);
            Tint(_first, ink);
            Tint(_second, second == "0" && symbol != Symbol.Here ? UIColorToken.Dim : ink);
            Tint(_button.targetGraphic, symbol == Symbol.Here ? UIColorToken.Selection : UIColorToken.Win);
            _click = click;
            _openMenu = openMenu;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
                _openMenu?.Invoke(eventData.position);
        }
        #endregion

        #region Private Methods
        private static void Tint(Graphic graphic, UIColorToken token) => graphic.GetComponent<PaletteTint>().Token = token;
        #endregion
    }
}
