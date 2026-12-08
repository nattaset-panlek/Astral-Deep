using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.UI
{
    /// <summary>Remembers a canvas' own reference size, so the interface size can be chosen again and again.</summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class CanvasScaleBase : MonoBehaviour
    {
        #region State
        private Vector2 _reference;
        #endregion

        #region Public API
        /// <summary>Sizes every screen-scaled canvas below the root; 100 is the canvas as authored.</summary>
        public static void Apply(Transform root, int percent)
        {
            foreach (CanvasScaler scaler in root.GetComponentsInChildren<CanvasScaler>(true))
            {
                if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
                    continue;

                if (!scaler.TryGetComponent(out CanvasScaleBase memory))
                {
                    memory = scaler.gameObject.AddComponent<CanvasScaleBase>();
                    memory._reference = scaler.referenceResolution;
                }

                scaler.referenceResolution = memory._reference * (100f / Mathf.Clamp(percent, 50, 200));
            }
        }
        #endregion
    }
}
