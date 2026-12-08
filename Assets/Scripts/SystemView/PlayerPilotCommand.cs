using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>One frame of player input, read by <see cref="SystemViewMode"/> and passed to <see cref="PlayerPilot.Tick"/>.</summary>
    public readonly struct PlayerPilotCommand
    {
        public PlayerPilotCommand(Ray pointerRay, bool isOrderPressed, bool isConfirmPressed, bool isCancelPressed,
            bool isToggleArrivalPressed = false, float throttle = 0f)
        {
            Throttle = throttle;
            PointerRay = pointerRay;
            IsOrderPressed = isOrderPressed;
            IsConfirmPressed = isConfirmPressed;
            IsCancelPressed = isCancelPressed;
            IsToggleArrivalPressed = isToggleArrivalPressed;
        }

        /// <summary>World ray from the camera through the mouse.</summary>
        public Ray PointerRay { get; }

        /// <summary>The move-order key went down this frame.</summary>
        public bool IsOrderPressed { get; }

        /// <summary>The confirm button went down this frame.</summary>
        public bool IsConfirmPressed { get; }

        /// <summary>The cancel key went down this frame.</summary>
        public bool IsCancelPressed { get; }

        /// <summary>The key that switches between fly-through and orbit went down this frame.</summary>
        public bool IsToggleArrivalPressed { get; }

        /// <summary>-1 (slow down) .. 1 (speed up), held this frame.</summary>
        public float Throttle { get; }
    }
}
