using System.Collections.Generic;
using AstralDeep.Data;
using UnityEngine;

namespace AstralDeep.GalaxyMap
{
    /// <summary>Places one <see cref="GalaxyMarker"/> per galaxy, as children of this object.</summary>
    [DisallowMultipleComponent]
    public sealed class GalaxyMapSpawner : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private GalaxyMarker _markerPrefab;
        #endregion

        #region State
        private readonly List<GalaxyMarker> _markers = new List<GalaxyMarker>();
        #endregion

        #region Properties
        public IReadOnlyList<GalaxyMarker> Markers => _markers;
        #endregion

        #region Public API
        /// <summary>Replaces any existing markers with one per galaxy in the database.</summary>
        public void Spawn(GalaxyDatabase database)
        {
            Clear();
            if (_markerPrefab == null)
            {
                Debug.LogError($"{nameof(GalaxyMapSpawner)}: Marker Prefab is not assigned.", this);
                return;
            }

            for (int i = 0; i < database.Count; i++)
            {
                GalaxyData galaxy = database.Get(i);
                GalaxyMarker marker = Instantiate(_markerPrefab, galaxy.MapPosition, Quaternion.identity, transform);
                marker.Bind(i, galaxy);
                _markers.Add(marker);
            }
        }

        public bool TryGetMarker(int galaxyIndex, out GalaxyMarker marker)
        {
            bool found = galaxyIndex >= 0 && galaxyIndex < _markers.Count;
            marker = found ? _markers[galaxyIndex] : null;
            return found;
        }

        public void Clear()
        {
            foreach (GalaxyMarker marker in _markers)
            {
                if (marker != null)
                    Destroy(marker.gameObject);
            }
            _markers.Clear();
        }
        #endregion
    }
}
