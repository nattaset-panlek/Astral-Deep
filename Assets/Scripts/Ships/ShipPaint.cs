using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AstralDeep.Ships
{
    /// <summary>Dresses one ship in a skin, on its own material copies so the material files are never written.</summary>
    public sealed class ShipPaint : MonoBehaviour
    {
        #region Constants
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int DecorationMap = Shader.PropertyToID("_Skin1Map");
        private static readonly int DecorationTint = Shader.PropertyToID("_Skin1Tint");
        private static readonly int PanelMap = Shader.PropertyToID("_Skin2Map");
        private static readonly int GlowMask = Shader.PropertyToID("_GlowMask");
        private static readonly int WindowColor = Shader.PropertyToID("_WindowColor");
        #endregion

        #region State
        private readonly List<Material> _copies = new List<Material>();
        #endregion

        #region Unity Lifecycle
        private void OnDestroy()
        {
            foreach (Material copy in _copies)
                Destroy(copy);
        }
        #endregion

        #region Public API
        /// <summary>A null texture keeps the material's; the tint multiplies the colour already set.</summary>
        public void Apply(Texture baseMap, Texture decoration, Texture panels, Texture glow, Color window, Color tint)
        {
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                if (!part.sharedMaterials.Any(material => material != null && material.HasProperty(DecorationMap)))
                    continue;

                foreach (Material material in part.materials)
                {
                    _copies.Add(material);
                    if (!material.HasProperty(DecorationMap))
                        continue;

                    Set(material, BaseMap, baseMap);
                    Set(material, DecorationMap, decoration);
                    Set(material, PanelMap, panels);
                    Set(material, GlowMask, glow);
                    material.SetColor(WindowColor, window);
                    material.SetColor(DecorationTint, material.GetColor(DecorationTint) * tint);
                }
            }
        }
        #endregion

        #region Private Methods
        private static void Set(Material material, int property, Texture texture)
        {
            if (texture != null)
                material.SetTexture(property, texture);
        }
        #endregion
    }
}
