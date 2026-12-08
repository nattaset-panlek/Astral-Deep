using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>Default HUD state colors and screen-space placement.</summary>
    public static class FlightHudStyle
    {
        /// <summary>Primary text and selected brackets.</summary>
        public static Color Ink => new Color32(233, 233, 236, 255);
        /// <summary>Secondary text and resting symbols.</summary>
        public static Color Mute => new Color32(154, 154, 164, 255);
        /// <summary>Tracked markers, prompts and gauge fill.</summary>
        public static Color Accent => new Color32(139, 108, 255, 255);
        /// <summary>Secondary action background.</summary>
        public static Color Secondary => new Color32(38, 38, 44, 255);

        /// <summary>Key icon face: the design's 18% white over space, near opaque because linear blending would turn real 18% white too bright.</summary>
        public static Color KeyFace => new Color32(54, 54, 58, 230);
        /// <summary>Only for the reason an action can't be done.</summary>
        public static Color Refused => new Color32(224, 122, 106, 255);

        /// <summary>Positions a HUD rectangle beside a world point and hides it outside the view.</summary>
        public static bool TryPlace(RectTransform rect, RectTransform canvas, Camera camera, Vector3 point, Vector2 offset, bool allowOffscreen = false)
        {
            Vector3 pixel = camera.WorldToScreenPoint(point);
            if (pixel.z <= 0 || (!allowOffscreen && !camera.pixelRect.Contains(pixel)))
                return false;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, pixel, null, out Vector2 local);
            rect.anchoredPosition = local - new Vector2(canvas.rect.xMin, canvas.rect.yMax) + offset;
            return true;
        }

        /// <summary>Keeps a temporary panel inside its canvas.</summary>
        public static void KeepInside(RectTransform rect, RectTransform canvas)
        {
            Vector2 position = rect.anchoredPosition;
            rect.anchoredPosition = new Vector2(
                Mathf.Clamp(position.x, 0, Mathf.Max(0, canvas.rect.width - rect.rect.width)),
                Mathf.Clamp(position.y, Mathf.Min(0, rect.rect.height - canvas.rect.height), 0));
        }
    }
}

