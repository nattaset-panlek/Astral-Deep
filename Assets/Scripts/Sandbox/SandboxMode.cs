using AstralDeep.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AstralDeep.Sandbox
{
    /// <summary>
    /// Drives the orbit camera in Scenes/_NotInBuild/Sandbox.unity (WASD pan, Q/E height, RMB look, scroll zoom).
    /// The scene has no game modes: it is a bare stage for trying ships, materials, shaders and VFX.
    /// </summary>
    public sealed class SandboxMode : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private OrbitCamera _camera;
        #endregion

        #region State
        private InputActionMap _map;
        private OrbitCameraInput _input;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _map = new InputActionMap("Sandbox");
            _input = new OrbitCameraInput(_map);
        }

        private void OnEnable() => _map.Enable();

        private void OnDisable() => _map.Disable();

        private void OnDestroy() => _map.Dispose();

        private void Update()
        {
            _camera.Tick(_input.Read(), Time.unscaledDeltaTime);
        }
        #endregion
    }
}
