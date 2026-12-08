using UnityEngine;

namespace AstralDeep.Core
{
    /// <summary>
    /// Camera that orbits a pivot point: pan the pivot, hold to rotate, scroll to zoom, and glide to a point.
    /// It reads no input itself; the owning mode calls <see cref="Tick"/> every frame.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class OrbitCamera : MonoBehaviour
    {
        #region Constants
        // Mouse delta and scroll are scaled to match the old Input Manager axes, so the tuning values below keep their feel.
        private const float LookScale = 0.1f;
        private const float ZoomStep = 0.1f;
        private const float FocusArriveDistance = 0.1f;
        #endregion

        #region Inspector
        [Header("Distance")]
        [SerializeField, Min(0.1f)] private float _distance = 100f;
        [SerializeField, Min(0.1f)] private float _minDistance = 30f;
        [SerializeField, Min(0.1f)] private float _maxDistance = 700f;
        [SerializeField, Min(0f), Tooltip("Zoom speed close to Min Distance.")]
        private float _zoomSpeed = 3f;
        [SerializeField, Min(0f), Tooltip("How much faster zoom gets per unit of distance.")]
        private float _zoomDistanceFactor = 0.1f;

        [Header("Rotation")]
        [SerializeField, Range(-89f, 89f), Tooltip("Pitch when play starts. Positive looks down.")]
        private float _startPitch = 0f;
        [SerializeField, Min(0f)] private float _rotateSensitivity = 5f;
        [SerializeField, Range(-89f, 89f)] private float _pitchMin = -40f;
        [SerializeField, Range(-89f, 89f)] private float _pitchMax = 80f;

        [Header("Pivot")]
        [SerializeField, Min(0f), Tooltip("Units per second.")]
        private float _panSpeed = 60f;
        [SerializeField, Min(0f), Tooltip("Distance at which panning runs at Pan Speed; farther out it is faster. 0 = same speed at any distance.")]
        private float _panReferenceDistance;
        [SerializeField, Min(0f), Tooltip("Units per second.")]
        private float _elevateSpeed = 42f;
        [SerializeField, Tooltip("The pivot is kept within +/- these values on each axis.")]
        private Vector3 _pivotBounds = new Vector3(600f, 30f, 600f);
        [SerializeField, Min(0f), Tooltip("How fast the pivot glides to a focus point.")]
        private float _focusSpeed = 10f;
        [SerializeField, Min(0f), Tooltip("How fast logarithmic zoom eases to the scrolled distance. 0 = instant.")]
        private float _zoomSmoothing = 10f;
        #endregion

        #region State
        private Vector3 _pivot;
        private float _yaw;
        private float? _glideYaw;
        private float _pitch;
        private float _logZoomStep;
        private float _targetDistance = -1f;
        private Vector3 _focusTarget;
        private bool _isFocusing;
        private float? _glidePitch;
        private float _closestZoom;
        #endregion

        #region Properties
        public Vector3 PivotPosition => _pivot;
        public bool IsFocusing => _isFocusing;
        /// <summary>Current orbit distance in metres.</summary>
        public float Distance => _distance;
        /// <summary>The distance zoom is easing to.</summary>
        public float TargetDistance => _targetDistance > 0f ? _targetDistance : _distance;
        /// <summary>Degrees; positive looks down.</summary>
        public float Pitch => _pitch;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _pitch = Mathf.Clamp(_startPitch, _pitchMin, _pitchMax);
        }
        #endregion

        #region Public API
        /// <summary>Applies one frame of input and moves the camera.</summary>
        public void Tick(in OrbitCameraCommand command, float deltaTime)
        {
            if (command.IsLooking)
            {
                _glidePitch = null;
                _glideYaw = null;
                _yaw += command.Look.x * LookScale * _rotateSensitivity;
                _pitch = Mathf.Clamp(_pitch - command.Look.y * LookScale * _rotateSensitivity, _pitchMin, _pitchMax);
            }

            if (_glidePitch is float pitch)
            {
                _pitch = Mathf.Lerp(_pitch, pitch, 1f - Mathf.Exp(-_focusSpeed * deltaTime));
                if (Mathf.Abs(_pitch - pitch) < 0.05f)
                    _glidePitch = null;
            }

            if (_glideYaw is float yaw)
            {
                _yaw = Mathf.LerpAngle(_yaw, yaw, 1f - Mathf.Exp(-_focusSpeed * deltaTime));
                if (Mathf.Abs(Mathf.DeltaAngle(_yaw, yaw)) < 0.05f)
                    _glideYaw = null;
            }

            float scroll = Mathf.Clamp(command.Zoom, -1f, 1f);
            if (_logZoomStep > 0f)
            {
                if (_targetDistance <= 0f)
                    _targetDistance = _distance;
                _targetDistance = Mathf.Clamp(_targetDistance * Mathf.Exp(-scroll * _logZoomStep), _closestZoom, _maxDistance);
                // Ease in log space so the glide feels the same at 10 m and at 50 AU.
                float t = _zoomSmoothing > 0f ? 1f - Mathf.Exp(-_zoomSmoothing * deltaTime) : 1f;
                _distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(_distance), Mathf.Log(_targetDistance), t));
            }
            else
            {
                float zoomSpeed = _zoomSpeed * (1f + (_distance - _minDistance) * _zoomDistanceFactor);
                _distance = Mathf.Clamp(_distance - scroll * ZoomStep * zoomSpeed, _minDistance, _maxDistance);
            }

            if (_isFocusing)
                MoveTowardsFocus(deltaTime);
            else
                Pan(command, deltaTime);

            ApplyTransform();
        }

        /// <summary>Moves the pivot so that what was grabbed follows a mouse drag.</summary>
        public void Drag(Vector2 pixels)
        {
            if (pixels == Vector2.zero)
                return;

            _isFocusing = false;
            Camera view = GetComponent<Camera>();
            float perPixel = 2f * _distance * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) / view.pixelHeight;
            // Seen at a low angle a pixel upwards covers more ground; the floor stops it running away near level.
            float slope = Mathf.Max(0.35f, Mathf.Abs(Mathf.Sin(_pitch * Mathf.Deg2Rad))) * (_pitch < 0f ? -1f : 1f);
            MovePivot(new Vector2(-pixels.x, -pixels.y / slope) * perPixel);
            ApplyTransform();
        }

        /// <summary>
        /// Configures proportional zoom for cameras that span several orders of magnitude.
        /// closest keeps zoom outside a large object at the pivot; a camera already nearer eases out to it.
        /// </summary>
        public void SetLogarithmicZoom(float maxDistance, float step, float closest = 0f)
        {
            _closestZoom = Mathf.Clamp(closest, _minDistance, Mathf.Max(_minDistance, maxDistance));
            _maxDistance = Mathf.Max(_minDistance, maxDistance);
            _distance = Mathf.Clamp(_distance, _minDistance, _maxDistance);
            _targetDistance = Mathf.Clamp(_targetDistance > 0f ? _targetDistance : _distance, _closestZoom, _maxDistance);
            _logZoomStep = step;
        }

        /// <summary>Eases round to look along this heading, until the player looks.</summary>
        public void TurnTo(float yaw) => _glideYaw = yaw;

        /// <summary>Eases to a distance, and to a pitch if given, until the player zooms or looks. Needs logarithmic zoom.</summary>
        public void GlideTo(float distance, float? pitch = null)
        {
            _targetDistance = Mathf.Clamp(distance, _minDistance, _maxDistance);
            _glidePitch = pitch.HasValue ? Mathf.Clamp(pitch.Value, _pitchMin, _pitchMax) : null;
        }

        /// <summary>Like <see cref="GlideTo"/>, at once.</summary>
        public void JumpTo(float distance, float pitch, float? yaw = null)
        {
            if (yaw.HasValue)
            {
                _yaw = yaw.Value;
                _glideYaw = null;
            }
            GlideTo(distance);
            _distance = _targetDistance;
            _pitch = Mathf.Clamp(pitch, _pitchMin, _pitchMax);
        }

        /// <summary>Glides the pivot to a point. Panning is ignored until it arrives.</summary>
        public void FocusOn(Vector3 point)
        {
            _focusTarget = ClampToBounds(point);
            _isFocusing = true;
        }

        /// <summary>Moves the pivot at once and cancels any focus.</summary>
        public void SetPivot(Vector3 point)
        {
            _pivot = ClampToBounds(point);
            _isFocusing = false;
            ApplyTransform();
        }
        #endregion

        #region Private Methods
        private void Pan(in OrbitCameraCommand command, float deltaTime)
        {
            float speed = _panSpeed * (_panReferenceDistance > 0f ? _distance / _panReferenceDistance : 1f);
            MovePivot(command.Move * (speed * deltaTime));
            _pivot = ClampToBounds(_pivot + Vector3.up * (command.Elevate * _elevateSpeed * deltaTime));
        }

        // x = to the right on screen, y = away from the viewer, both on the level plane.
        private void MovePivot(Vector2 ground)
        {
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.ProjectOnPlane(transform.up, Vector3.up); // looking straight down
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            _pivot = ClampToBounds(_pivot + forward * ground.y + right * ground.x);
        }

        private void MoveTowardsFocus(float deltaTime)
        {
            _pivot = Vector3.Lerp(_pivot, _focusTarget, deltaTime * _focusSpeed);
            if (Vector3.Distance(_pivot, _focusTarget) < FocusArriveDistance)
            {
                _pivot = _focusTarget;
                _isFocusing = false;
            }
        }

        private void ApplyTransform()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.SetPositionAndRotation(_pivot + rotation * Vector3.back * _distance, rotation);
        }

        private Vector3 ClampToBounds(Vector3 point)
        {
            return new Vector3(
                Mathf.Clamp(point.x, -_pivotBounds.x, _pivotBounds.x),
                Mathf.Clamp(point.y, -_pivotBounds.y, _pivotBounds.y),
                Mathf.Clamp(point.z, -_pivotBounds.z, _pivotBounds.z));
        }
        #endregion
    }
}
