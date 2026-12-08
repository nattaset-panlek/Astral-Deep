using System;
using UnityEngine.InputSystem;

namespace AstralDeep.MainMenu
{
    /// <summary>The "MainMenu" action map. Arrows and Enter come from the EventSystem.</summary>
    public sealed class MainMenuInput : IDisposable
    {
        #region State
        private readonly InputActionMap _map = new InputActionMap("MainMenu");
        #endregion

        #region Properties
        public InputAction Cancel { get; }
        #endregion

        #region Construction
        public MainMenuInput() => Cancel = _map.AddAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
        #endregion

        #region Public API
        public void Enable() => _map.Enable();

        public void Disable() => _map.Disable();

        public void Dispose() => _map.Dispose();
        #endregion
    }
}
