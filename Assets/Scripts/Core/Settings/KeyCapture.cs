using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AstralDeep.Core
{
    /// <summary>Waits for the next key press, for changing a binding. Esc gives up.</summary>
    public sealed class KeyCapture
    {
        #region State
        private InputActionRebindingExtensions.RebindingOperation _operation;
        private InputAction _action;
        private int _endFrame = -1;
        #endregion

        #region Properties
        /// <summary>True while waiting and in the frame it ends, so the modes ignore that key.</summary>
        public bool BlocksInput => _operation != null || _endFrame == Time.frameCount;
        #endregion

        #region Public API
        /// <summary>Calls back with the control path of the pressed key, or null when given up.</summary>
        public void Begin(Action<string> done)
        {
            Cancel();
            _action = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/f12");
            _operation = _action.PerformInteractiveRebinding()
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(_ =>
                {
                    string path = _action.bindings[0].effectivePath;
                    End();
                    done(path);
                })
                .OnCancel(_ =>
                {
                    End();
                    done(null);
                })
                .Start();
        }

        /// <summary>Stops waiting without calling back.</summary>
        public void Cancel()
        {
            if (_operation != null)
                End();
        }
        #endregion

        #region Private Methods
        private void End()
        {
            _operation.Dispose();
            _operation = null;
            _action.Dispose();
            _action = null;
            _endFrame = Time.frameCount;
        }
        #endregion
    }
}
