using System;
using System.Collections.Generic;
using AstralDeep.Core;
using UnityEngine.InputSystem;

namespace AstralDeep.GalaxyMap
{
    /// <summary>The "GalaxyMap" action map. Enabled only while the map mode is active.</summary>
    public sealed class GalaxyMapInput : IDisposable
    {
        #region State
        private readonly InputActionMap _map = new InputActionMap("GalaxyMap");
        #endregion

        #region Properties
        public OrbitCameraInput Camera { get; }
        public InputAction Point { get; }
        public InputAction Select { get; }
        /// <summary>Held to drag the map around.</summary>
        public InputAction Drag { get; }
        public InputAction EnterSystem { get; }
        public InputAction CloseMap { get; }
        public InputAction Navigator { get; }
        /// <summary>Esc: closes the topmost thing, the map last.</summary>
        public InputAction Back { get; }
        /// <summary>The camera turns while it is held; a short click opens the menu.</summary>
        public InputAction ContextClick { get; }
        #endregion

        #region Construction
        public GalaxyMapInput()
        {
            Camera = new OrbitCameraInput(_map);
            Point = _map.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position");
            Select = _map.AddAction("Select", InputActionType.Button, "<Mouse>/leftButton");
            Drag = _map.AddAction("Drag", InputActionType.Button, "<Mouse>/middleButton");
            EnterSystem = _map.AddAction("EnterSystem", InputActionType.Button, "<Keyboard>/f");
            CloseMap = _map.AddAction("CloseMap", InputActionType.Button, "<Keyboard>/m");
            Navigator = _map.AddAction("Navigator", InputActionType.Button, "<Keyboard>/n");
            Back = _map.AddAction("Back", InputActionType.Button, "<Keyboard>/escape");
            ContextClick = _map.AddAction("ContextClick", InputActionType.Button, "<Mouse>/rightButton");
        }
        #endregion

        #region Public API
        /// <summary>Takes the player's keys; map and "enter" are the flight keys for Map and Interact.</summary>
        public void ApplyKeys(IDictionary<string, string> overrides)
        {
            CloseMap.ApplyBindingOverride(0, KeyBindings.PathOf(overrides, "OpenMap"));
            EnterSystem.ApplyBindingOverride(0, KeyBindings.PathOf(overrides, "Interact"));
            Navigator.ApplyBindingOverride(0, KeyBindings.PathOf(overrides, "Navigator"));
        }

        public void Enable() => _map.Enable();
        public void Disable() => _map.Disable();
        public void Dispose() => _map.Dispose();
        #endregion
    }
}
