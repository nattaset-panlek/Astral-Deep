using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>Canvas sorting orders and the reference resolution of every screen canvas.</summary>
    public static class UILayer
    {
        /// <summary>HUD canvases of the modes.</summary>
        public const int Hud = 0;
        /// <summary>Full-screen pages.</summary>
        public const int Page = 50;
        /// <summary>Floating windows.</summary>
        public const int Window = 100;
        /// <summary>Questions that block the rest.</summary>
        public const int Modal = 200;
        /// <summary>Context menus and tooltips.</summary>
        public const int Popup = 300;
        /// <summary>Loading screen.</summary>
        public const int Overlay = 400;

        /// <summary>Design size every canvas scales from.</summary>
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
    }
}
