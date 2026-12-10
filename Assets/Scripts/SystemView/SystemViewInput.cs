using System;
using System.Collections.Generic;
using AstralDeep.Core;
using UnityEngine.InputSystem;

namespace AstralDeep.SystemView
{
    /// <summary>The "SystemView" action map. Enabled only while inside a star system.</summary>
    public sealed class SystemViewInput : IDisposable
    {
        #region State
        private readonly InputActionMap _map = new InputActionMap("SystemView");
        #endregion

        #region Properties
        /// <summary>Only look and zoom are used here: the camera follows the ship, and A is the move-order key.</summary>
        public OrbitCameraInput Camera { get; }
        public InputAction Point { get; }
        public InputAction PointerDelta { get; }
        public InputAction OrderMove { get; }
        public InputAction Confirm { get; }
        public InputAction ContextClick { get; }
        public InputAction ToggleArrival { get; }
        public InputAction Throttle { get; }
        public InputAction Cancel { get; }
        public InputAction OpenMap { get; }
        public InputAction Interact { get; }
        public InputAction Inventory { get; }
        public InputAction PreviousTarget { get; }
        public InputAction NextTarget { get; }
        public InputAction Warp { get; }
        public InputAction Jump { get; }
        public InputAction Cruise { get; }
        public InputAction PanCamera { get; }
        public InputAction FollowShip { get; }
        public InputAction Orbit { get; }

        /// <summary>Keys 1-4 pick the warp landing distance; index matches <see cref="WarpLandingKeys"/>.</summary>
        public InputAction[] LandingDistance { get; }

        public static readonly string[] WarpLandingKeys = { "1", "2", "3", "4" };
        #endregion

        #region Construction
        public SystemViewInput()
        {
            Camera = new OrbitCameraInput(_map);
            Point = _map.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position");
            PointerDelta = _map.AddAction("PointerDelta", InputActionType.PassThrough, "<Mouse>/delta");
            OrderMove = _map.AddAction("OrderMove", InputActionType.Button, "<Keyboard>/a");
            Confirm = _map.AddAction("Confirm", InputActionType.Button, "<Mouse>/leftButton");
            ContextClick = _map.AddAction("ContextClick", InputActionType.Button, "<Mouse>/rightButton");
            Throttle = _map.AddAction("Throttle", InputActionType.Value);
            Throttle.AddCompositeBinding("1DAxis")
                .With("Positive", "<Keyboard>/w")
                .With("Negative", "<Keyboard>/s");
            ToggleArrival = _map.AddAction("ToggleArrival", InputActionType.Button, "<Keyboard>/tab");
            Cancel = _map.AddAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
            OpenMap = _map.AddAction("OpenMap", InputActionType.Button, "<Keyboard>/m");
            Interact = _map.AddAction("Interact", InputActionType.Button, "<Keyboard>/f");
            Inventory = _map.AddAction("Inventory", InputActionType.Button, "<Keyboard>/i");
            PreviousTarget = _map.AddAction("PreviousTarget", InputActionType.Button, "<Keyboard>/leftBracket");
            NextTarget = _map.AddAction("NextTarget", InputActionType.Button, "<Keyboard>/rightBracket");
            Warp = _map.AddAction("Warp", InputActionType.Button, "<Keyboard>/g");
            Jump = _map.AddAction("Jump", InputActionType.Button, "<Keyboard>/j");
            Cruise = _map.AddAction("Cruise", InputActionType.Button, "<Keyboard>/c");
            PanCamera = _map.AddAction("PanCamera", InputActionType.Button, "<Mouse>/middleButton");
            FollowShip = _map.AddAction("FollowShip", InputActionType.Button, "<Keyboard>/x");
            Orbit = _map.AddAction("Orbit", InputActionType.Button, "<Keyboard>/o");
            LandingDistance = new InputAction[WarpLandingKeys.Length];
            for (int i = 0; i < LandingDistance.Length; i++)
                LandingDistance[i] = _map.AddAction($"Landing{i + 1}", InputActionType.Button, $"<Keyboard>/{WarpLandingKeys[i]}");
        }
        #endregion

        #region Public API
        /// <summary>Puts the player's keys on the actions.</summary>
        public void ApplyKeys(IDictionary<string, string> overrides)
        {
            Bind(Throttle, 1, "ThrottleUp");
            Bind(Throttle, 2, "ThrottleDown");
            Bind(OrderMove, 0, "OrderMove");
            Bind(ToggleArrival, 0, "ToggleArrival");
            Bind(Cruise, 0, "Cruise");
            Bind(Warp, 0, "Warp");
            Bind(Jump, 0, "Jump");
            Bind(Orbit, 0, "Orbit");
            Bind(Interact, 0, "Interact");
            Bind(Inventory, 0, "Inventory");
            Bind(PreviousTarget, 0, "PreviousTarget");
            Bind(NextTarget, 0, "NextTarget");
            Bind(FollowShip, 0, "FollowShip");
            Bind(OpenMap, 0, "OpenMap");
            for (int i = 0; i < LandingDistance.Length; i++)
                Bind(LandingDistance[i], 0, $"Landing{i + 1}");

            void Bind(InputAction action, int index, string id) => action.ApplyBindingOverride(index, KeyBindings.PathOf(overrides, id));
        }

        public void Enable() => _map.Enable();
        public void Disable() => _map.Disable();
        public void Dispose() => _map.Dispose();
        #endregion
    }
}
