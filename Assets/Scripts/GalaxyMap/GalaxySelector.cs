using System;
using System.Collections.Generic;
using UnityEngine;

namespace AstralDeep.GalaxyMap
{
    /// <summary>Turns a screen point into a selected <see cref="GalaxyMarker"/>.</summary>
    [DisallowMultipleComponent]
    public sealed class GalaxySelector : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private Camera _camera;
        [SerializeField, Min(1f), Tooltip("How far from a star a click still picks it.")]
        private float _pickPixels = 14f;
        #endregion

        #region State
        private GalaxyMarker _selected;
        #endregion

        #region Properties
        public GalaxyMarker Selected => _selected;
        public bool HasSelection => _selected != null;
        #endregion

        #region Events
        /// <summary>The marker is null when the selection was cleared.</summary>
        public event Action<GalaxyMarker> SelectionChanged;
        #endregion

        #region Public API
        /// <summary>Finds the galaxy drawn nearest to the screen point. Returns false if none is close.</summary>
        public bool TryPick(Vector2 screenPoint, IReadOnlyList<GalaxyMarker> markers, out GalaxyMarker nearest)
        {
            // By screen distance, so a star stays clickable however far the camera is.
            nearest = null;
            float best = _pickPixels * _pickPixels;
            foreach (GalaxyMarker marker in markers)
            {
                Vector3 point = _camera.WorldToScreenPoint(marker.transform.position);
                float distance = ((Vector2)point - screenPoint).sqrMagnitude;
                if (point.z > 0f && distance <= best)
                {
                    nearest = marker;
                    best = distance;
                }
            }

            return nearest != null;
        }

        /// <summary>Null clears the selection.</summary>
        public void Select(GalaxyMarker marker)
        {
            if (marker == _selected)
                return;

            _selected = marker;
            SelectionChanged?.Invoke(marker);
        }
        #endregion
    }
}
