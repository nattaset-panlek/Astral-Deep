using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>Spins a star, planet or moon around its own axis.</summary>
    [DisallowMultipleComponent]
    public sealed class CelestialSpin : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private Vector3 _axis = Vector3.up;
        [SerializeField] private float _degreesPerSecond = 5f;
        #endregion

        #region Properties
        public float DegreesPerSecond => _degreesPerSecond;
        #endregion

        #region Unity Lifecycle
        private void Update()
        {
            transform.Rotate(_axis, _degreesPerSecond * Time.deltaTime, Space.Self);
        }
        #endregion

        #region Public API
        public void Initialize(float degreesPerSecond)
        {
            _degreesPerSecond = degreesPerSecond;
        }
        #endregion
    }
}
