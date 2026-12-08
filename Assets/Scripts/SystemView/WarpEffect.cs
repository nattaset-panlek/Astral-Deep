using UnityEngine;
using UnityEngine.Rendering;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Warp visuals: straight shafts of light and starlight running out of the ship's heading, and a shaking camera.
    /// The picture is drawn by the scaled-space camera only, so the ship (overlay camera) always stays sharp.
    /// </summary>
    public sealed class WarpEffect : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private Material _stretchMaterial;
        [SerializeField, Range(0f, 2f)] private float _shake = 1f;
        [SerializeField, Range(0f, 2f), Tooltip("How long the starlight is drawn out.")]
        private float _length = 1f;
        [SerializeField, Min(0f), Tooltip("Camera distance in metres where zooming out starts to fade the effect.")]
        private float _fadeStart = 600f;
        [SerializeField, Min(0f), Tooltip("Camera distance in metres where the effect is gone.")]
        private float _fadeEnd = 3000f;
        [SerializeField, Min(1f), Tooltip("Metres left to the destination where the effect starts to fade out.")]
        private float _approachFadeFrom = 100000f;
        [SerializeField, Min(1f), Tooltip("Metres left to the destination where the ship has dropped out of warp.")]
        private float _dropOutAt = 5000f;

        [Header("Preview (Editor only)")]
        [SerializeField, Tooltip("In Play, holds the effect on without warping, to tune the material. Builds ignore it.")]
        private bool _preview;
        [SerializeField, Range(0f, 1f), Tooltip("0 off, 1 full warp speed; in between is spooling up or fading out.")]
        private float _previewStrength = 1f;
        [SerializeField] private bool _previewShake;
        #endregion

        #region State
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        private static readonly int LengthId = Shader.PropertyToID("_Length");
        private static readonly int TravelId = Shader.PropertyToID("_Travel");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int HeadingId = Shader.PropertyToID("_Heading");
        private static readonly int TanId = Shader.PropertyToID("_Tan");
        private static readonly int SideId = Shader.PropertyToID("_Side");
        private static readonly int UpId = Shader.PropertyToID("_Up");

        private readonly WarpEnvelope _envelope = new WarpEnvelope();
        private WarpController _warp;
        private MaterialPropertyBlock _properties;
        private Mesh _screen;
        private float _travel;
        #endregion

        #region Unity Lifecycle
        private void OnDisable() => _envelope.Reset();

        private void OnDestroy() => Destroy(_screen);
        #endregion

        #region Public API
        /// <summary>
        /// Call once a frame after both cameras are posed and before anything is projected through them.
        /// A null warp switches the effect off.
        /// </summary>
        public void Apply(WarpController warp, Camera view, Camera scaled, Transform ship, float cameraDistance)
        {
            if (warp != _warp)
            {
                _warp = warp;
                _travel = 0f;
                _envelope.Reset();
            }
            if (warp == null || ship == null)
                return;

            bool isPreview = _preview && Application.isEditor;
            if (isPreview)
                _envelope.Reset();
            else
                _envelope.Tick(warp.IsActive && !warp.IsAligning, warp.SpoolUp, warp.Intensity, Approach(warp.Remaining), Time.deltaTime, Time.time);

            float visible = 1f - Mathf.InverseLerp(_fadeStart, _fadeEnd, cameraDistance);
            if (visible <= 0f)
                return;

            float rumble = isPreview ? (_previewShake ? 0.45f * _previewStrength : 0f) : _envelope.Rumble;
            Shake(view.transform, scaled.transform, rumble, _envelope.Thud, visible * _shake);
            float strength = (isPreview ? _previewStrength : _envelope.Strength) * visible;
            float flash = _envelope.Flash * visible;
            if (strength <= 0.001f && flash <= 0.001f)
                return;

            Draw(scaled, ship, strength, flash);
        }
        #endregion

        #region Private Methods
        // Braking is exponential, so the log of the distance left falls evenly in time.
        private float Approach(double remaining) => Mathf.InverseLerp(
            Mathf.Log(_dropOutAt), Mathf.Log(Mathf.Max(_approachFadeFrom, _dropOutAt * 1.01f)), Mathf.Log(Mathf.Max((float)remaining, 1f)));

        // The orbit camera poses itself from its own angles every frame, so this offset never builds up.
        private static void Shake(Transform view, Transform scaled, float rumble, float thud, float amount)
        {
            float time = Time.time;
            float yaw = Wobble(time, 1f) * rumble * 0.45f * amount;
            float pitch = (Wobble(time, 4f) * rumble * 0.4f + thud * 2.4f) * amount;
            Quaternion offset = Quaternion.Euler(pitch, yaw, 0f);
            view.rotation *= offset;
            scaled.rotation = view.rotation;
        }

        private static float Wobble(float time, float seed) =>
            Mathf.Sin(time * 37f + seed) * 0.5f + Mathf.Sin(time * 61.3f + seed * 2.7f) * 0.3f + Mathf.Sin(time * 113f + seed * 5.1f) * 0.2f;

        private void Draw(Camera scaled, Transform ship, float strength, float flash)
        {
            if (_screen == null)
                Build();

            _travel += Time.deltaTime * strength;
            Transform eye = scaled.transform;
            float tan = Mathf.Tan(scaled.fieldOfView * 0.5f * Mathf.Deg2Rad);
            _properties.SetFloat(StrengthId, strength);
            _properties.SetFloat(LengthId, _length);
            _properties.SetFloat(TravelId, _travel);
            _properties.SetFloat(FlashId, flash);
            // The ship's own axes seen from the camera, so the pattern stays put in the world while the view orbits.
            _properties.SetVector(HeadingId, eye.InverseTransformDirection(ship.forward));
            _properties.SetVector(SideId, eye.InverseTransformDirection(ship.right));
            _properties.SetVector(UpId, eye.InverseTransformDirection(ship.up));
            _properties.SetVector(TanId, new Vector4(tan * scaled.aspect, tan));
            // The scaled-space layer is the only one that camera sees.
            int layer = Mathf.RoundToInt(Mathf.Log(scaled.cullingMask & -scaled.cullingMask, 2f));
            var parameters = new RenderParams(_stretchMaterial)
            {
                camera = scaled,
                layer = layer,
                matProps = _properties,
                shadowCastingMode = ShadowCastingMode.Off,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 10000f),
            };
            Graphics.RenderMesh(parameters, _screen, 0, Matrix4x4.identity);
        }

        private void Build()
        {
            _properties = new MaterialPropertyBlock();
            // One triangle covering the screen; the shader reads x and y as screen coordinates.
            _screen = new Mesh { name = "WarpScreen", hideFlags = HideFlags.DontSave };
            _screen.vertices = new[] { new Vector3(-1f, -1f), new Vector3(3f, -1f), new Vector3(-1f, 3f) };
            _screen.triangles = new[] { 0, 1, 2 };
        }
        #endregion
    }
}
