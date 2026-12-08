using UnityEngine;
using UnityEngine.InputSystem;

namespace AstralDeep.Core
{
    /// <summary>Adds the orbit camera actions to a mode's action map and reads them as one command.</summary>
    public sealed class OrbitCameraInput
    {
        #region State
        private readonly InputAction _move;
        private readonly InputAction _elevate;
        private readonly InputAction _look;
        private readonly InputAction _lookHold;
        private readonly InputAction _zoom;
        #endregion

        #region Construction
        public OrbitCameraInput(InputActionMap map)
        {
            _move = map.AddAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");

            _elevate = map.AddAction("Elevate", InputActionType.Value);
            _elevate.AddCompositeBinding("1DAxis")
                .With("Positive", "<Keyboard>/q")
                .With("Negative", "<Keyboard>/e");

            _look = map.AddAction("Look", InputActionType.PassThrough, "<Mouse>/delta");
            _lookHold = map.AddAction("LookHold", InputActionType.Button, "<Mouse>/rightButton");
            _zoom = map.AddAction("Zoom", InputActionType.PassThrough, "<Mouse>/scroll/y");
        }
        #endregion

        #region Public API
        public OrbitCameraCommand Read()
        {
            return new OrbitCameraCommand(
                _move.ReadValue<Vector2>(),
                _elevate.ReadValue<float>(),
                _look.ReadValue<Vector2>(),
                _lookHold.IsPressed(),
                _zoom.ReadValue<float>());
        }
        #endregion
    }
}
