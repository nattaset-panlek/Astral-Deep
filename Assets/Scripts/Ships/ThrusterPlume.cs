using UnityEngine;

namespace AstralDeep.Ships
{
    /// <summary>Stretches one thruster plume with its ship's speed: full length from normal top speed up, gone when standing.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class ThrusterPlume : MonoBehaviour
    {
        #region Constants
        private const float Off = 0.01f;
        #endregion

        #region State
        private Ship _ship;
        private MeshRenderer _renderer;
        private float _length;
        #endregion

        #region Unity Lifecycle
        // After the ship's own Update, so the plume matches this frame's speed.
        private void LateUpdate() => Refresh();
        #endregion

        #region Public API
        /// <summary>The scale z the plume has now is its full length.</summary>
        public void Follow(Ship ship)
        {
            _ship = ship;
            _renderer = GetComponent<MeshRenderer>();
            _length = transform.localScale.z;
            Refresh();
        }

        /// <summary>Called each frame; public so tests can drive it.</summary>
        public void Refresh()
        {
            // A disabled ship is being flown by a warp, which burns at full.
            float power = _ship.enabled ? Mathf.Clamp01(_ship.CurrentSpeed / _ship.Stats.MaxSpeed) : 1f;
            _renderer.enabled = power > Off;
            Vector3 scale = transform.localScale;
            scale.z = _length * power;
            transform.localScale = scale;
        }
        #endregion
    }
}
