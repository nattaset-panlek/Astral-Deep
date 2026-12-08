using UnityEngine;

namespace AstralDeep.Core
{
    /// <summary>One frame of camera input, read by a mode and passed to <see cref="OrbitCamera.Tick"/>.</summary>
    public readonly struct OrbitCameraCommand
    {
        public OrbitCameraCommand(Vector2 move, float elevate, Vector2 look, bool isLooking, float zoom)
        {
            Move = move;
            Elevate = elevate;
            Look = look;
            IsLooking = isLooking;
            Zoom = zoom;
        }

        /// <summary>x = right, y = forward, each -1..1.</summary>
        public Vector2 Move { get; }

        /// <summary>-1 (down) .. 1 (up).</summary>
        public float Elevate { get; }

        /// <summary>Mouse movement this frame, in pixels.</summary>
        public Vector2 Look { get; }

        /// <summary>True while the rotate button is held.</summary>
        public bool IsLooking { get; }

        /// <summary>Raw scroll value: positive zooms in.</summary>
        public float Zoom { get; }
    }
}
