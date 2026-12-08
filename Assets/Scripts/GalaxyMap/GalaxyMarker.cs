using AstralDeep.Data;
using UnityEngine;

namespace AstralDeep.GalaxyMap
{
    /// <summary>A clickable galaxy on the map. Lives on the GalaxyMarker prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class GalaxyMarker : MonoBehaviour
    {
        #region State
        private int _galaxyIndex = -1;
        private string _displayName = string.Empty;
        #endregion

        #region Properties
        /// <summary>Index into <see cref="GalaxyDatabase"/>.</summary>
        public int GalaxyIndex => _galaxyIndex;
        public string DisplayName => _displayName;
        #endregion

        #region Public API
        public void Bind(int galaxyIndex, GalaxyData galaxy)
        {
            _galaxyIndex = galaxyIndex;
            _displayName = galaxy.Name ?? string.Empty;
            gameObject.name = _displayName;
        }
        #endregion
    }
}
