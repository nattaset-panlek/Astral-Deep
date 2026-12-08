using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// The jump black hole. Holds no timing of its own: an Animator clip drives the fields below and this applies them
    /// to the shader and to the ship being pulled in. The ship moves from wherever it was toward this object.
    /// </summary>
    [ExecuteAlways]
    public sealed class JumpRift : MonoBehaviour
    {
        #region Constants
        private static readonly int OpenId = Shader.PropertyToID("_RiftOpen");
        private static readonly int CollapseId = Shader.PropertyToID("_Collapse");
        private static readonly int FlashId = Shader.PropertyToID("_EntryFlash");
        private static readonly int RippleId = Shader.PropertyToID("_Ripple");
        #endregion

        #region Serialized Fields
        [SerializeField] private Renderer _hole;
        [Tooltip("Played at the far end instead: the hole opens, the ship bursts out, the hole closes.")]
        [SerializeField] private RuntimeAnimatorController _arrival;
        [Tooltip("Pulled in while playing; left alone in edit mode.")]
        [SerializeField] private Transform _ship;

        [Header("Driven by the clip")]
        [SerializeField, Range(0f, 1f)] private float _open;
        [SerializeField, Range(0f, 1f)] private float _collapse;
        [SerializeField, Range(0f, 1.5f)] private float _flash;
        [Tooltip("The wave left behind when the hole closes.")]
        [SerializeField, Range(0f, 1f)] private float _ripple;
        [Tooltip("0 = where the ship started, 1 = the centre of the hole.")]
        [SerializeField] private float _pull;
        [Tooltip("Multiplies the ship's scale.")]
        [SerializeField] private Vector3 _stretch = Vector3.one;
        #endregion

        #region State
        private MaterialPropertyBlock _block;
        private Transform _held;
        private Vector3 _startPosition;
        private Vector3 _startScale;
        #endregion

        #region Public API
        /// <summary>True once the clip has closed the hole.</summary>
        public bool IsClosed { get; private set; }

        /// <summary>The ship's pose now is where it starts from, or when arriving where it comes to rest.</summary>
        public void Play(Transform ship, bool isArriving = false)
        {
            _ship = ship;
            if (isArriving)
                GetComponent<Animator>().runtimeAnimatorController = _arrival;
        }

        // An event at the end of the clip calls this, so the clip alone says how long a jump takes.
        public void OnJumpClosed() => IsClosed = true;
        #endregion

        #region Unity Messages
        private void LateUpdate() => Apply();

        // The Animation window previews without a frame loop.
        private void OnDidApplyAnimationProperties() => Apply();

        private void OnDisable()
        {
            if (_held != null)
            {
                _held.position = _startPosition;
                _held.localScale = _startScale;
                _held = null;
            }
        }
        #endregion

        #region Private Methods
        private void Apply()
        {
            if (_hole != null)
            {
                _block ??= new MaterialPropertyBlock();
                _block.SetFloat(OpenId, _open);
                _block.SetFloat(CollapseId, _collapse);
                _block.SetFloat(FlashId, _flash);
                _block.SetFloat(RippleId, _ripple);
                _hole.SetPropertyBlock(_block);
                // The shader turns the quad to the camera, so cull by a box around it.
                _hole.localBounds = new Bounds(Vector3.zero, Vector3.one);
            }

            if (!Application.isPlaying || _ship == null)
                return;

            if (_held != _ship)
            {
                _held = _ship;
                _startPosition = _ship.position;
                _startScale = _ship.localScale;
            }

            _ship.position = Vector3.LerpUnclamped(_startPosition, transform.position, _pull);
            _ship.localScale = Vector3.Scale(_startScale, _stretch);
        }
        #endregion
    }
}
