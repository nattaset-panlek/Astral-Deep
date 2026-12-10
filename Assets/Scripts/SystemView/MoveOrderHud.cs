using System.Globalization;
using AstralDeep.Core;
using AstralDeep.Ships;
using AstralDeep.UI;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using static AstralDeep.UI.FlightHudStyle;

namespace AstralDeep.SystemView
{
    /// <summary>Projects the ship controls and move-order readout into screen space.</summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class MoveOrderHud : MonoBehaviour
    {
        #region Inspector

        [SerializeField] private Camera _camera;
        [SerializeField] private Sprite _orbitSymbol;
        [SerializeField] private Sprite _throughSymbol;

        [SerializeField] private RectTransform _canvas;
        [SerializeField] private RectTransform _shipMarker;
        [SerializeField] private RectTransform _readout;
        [SerializeField] private RectTransform _order;
        [SerializeField] private RectTransform _mode;
        [SerializeField] private RectTransform _status;
        [SerializeField, Tooltip("Target position: the locked point that G warps to.")]
        private RectTransform _lockMarker;
        [SerializeField] private TMP_Text _lockLabel;
        [SerializeField] private CanvasGroup _readoutFade;
        [SerializeField] private CanvasGroup _arrivalFade;
        [SerializeField] private CanvasGroup _warpFade;
        [SerializeField] private RectTransform _speedSet;
        [SerializeField] private RectTransform _speedNow;
        [SerializeField] private TextMeshProUGUI _speed;
        [SerializeField] private TextMeshProUGUI _arrival;
        [SerializeField] private TextMeshProUGUI _distance;
        [SerializeField] private KeyHint _orderHint;
        [SerializeField] private KeyHint _cancelHint;
        [SerializeField] private FlightStatusView _statusView;
        [SerializeField] private Image _arrivalSymbol;
        [SerializeField] private RectTransform _throttleTrack;

        [Header("Screen offsets")]
        [SerializeField] private Vector2 _shipOffset = new Vector2(-16, 16);
        [SerializeField] private Vector2 _orderOffset = new Vector2(-8, 8);
        [SerializeField] private Vector2 _readoutOffset = new Vector2(46, 8);
        [SerializeField] private Vector2 _modeOffset = new Vector2(46, -6);
        [SerializeField] private Vector2 _modeWithReadoutOffset = new Vector2(46, -40);
        [SerializeField] private Vector2 _pinnedModeOffset = new Vector2(66, -17);
        [SerializeField, Min(0f)] private float _shipIconDistance = 240f;

        #endregion

        #region State

        private readonly HudFade _speedFade = new HudFade();
        private readonly HudFade _modeFade = new HudFade();
        private readonly HudFade _statusFade = new HudFade();
        private Transform _ship;
        private Vector3 _point;
        private Vector3? _lockPoint;
        private Camera _projectionCamera;
        private float _zoomDistance;
        private double3 _scaledOrigin;
        private bool _ordering;
        /// <summary>Set while placing an orbit: the order point is then in this camera's space, not near the ship.</summary>
        private Camera _orbitCamera;
        private bool _pinned;
        private bool _hasStatus;

        #endregion

        #region Properties


        #endregion

        #region Unity Lifecycle

        private void LateUpdate()
        {
            Camera camera = _projectionCamera != null ? _projectionCamera : _camera;
            bool visible = _ship != null && TryPlace(_shipMarker, _canvas, camera, Project(_ship.position), _shipOffset);
            _shipMarker.gameObject.SetActive(visible && _zoomDistance >= _shipIconDistance);
            bool isOrbit = _orbitCamera != null;
            _order.gameObject.SetActive(_ordering && TryPlace(_order, _canvas, isOrbit ? _orbitCamera : camera,
                isOrbit ? _point : Project(_point), _orderOffset, allowOffscreen: true));
            if (_order.gameObject.activeSelf)
                KeepInside(_order, _canvas);
            PlaceLockMarker(camera);

            float now = Time.unscaledTime;
            _readoutFade.alpha = _pinned ? 1 : _speedFade.Alpha(now);
            _arrivalFade.alpha = _pinned ? 1 : _modeFade.Alpha(now);
            _warpFade.alpha = _statusFade.Alpha(now);
            _readout.gameObject.SetActive(visible && _readoutFade.alpha > 0);
            _mode.gameObject.SetActive(visible && _arrivalFade.alpha > 0);
            // Warp status is fixed HUD: its RectTransform in the scene sets where it sits.
            _status.gameObject.SetActive(_hasStatus && _warpFade.alpha > 0);

            if (!visible)
                return;

            Vector2 ship = _shipMarker.anchoredPosition;
            _readout.anchoredPosition = ship + _readoutOffset;
            _mode.anchoredPosition = ship + (_pinned ? _pinnedModeOffset : _readout.gameObject.activeSelf ? _modeWithReadoutOffset : _modeOffset);
            KeepInside(_readout, _canvas);
            KeepInside(_mode, _canvas);
        }

        #endregion

        #region Public API

        /// <summary>Binds the ship's anchor and resets transient labels.</summary>
        public void SetShip(Transform anchor)
        {
            _ship = anchor;
            _ordering = false;
            _speedFade.Reset();
            _modeFade.Reset();
            _statusFade.Reset();
        }

        /// <summary>Supplies the current projection for the ship and order marker.</summary>
        public void SetProjection(Camera camera, double3 scaledOrigin, float zoomDistance)
        {
            _projectionCamera = camera;
            _scaledOrigin = scaledOrigin;
            _zoomDistance = zoomDistance;
        }

        /// <summary>Shows the target-position marker at a local-space point, or hides it with null.</summary>
        public void ShowLocked(Vector3? localPoint) => _lockPoint = localPoint;

        /// <summary>Shows distance, elevation and the next stage of the move order.</summary>
        public void ShowOrder(Vector3 target, float distance, bool isAtMaxRange, float elevation, bool showElevation)
        {
            _point = target;
            _orbitCamera = null;
            _ordering = true;
            _distance.text = DistanceUnits.Format(distance) + (isAtMaxRange ? " MAX" : "") +
                (showElevation ? "  " + elevation.ToString("+0;-0;0", CultureInfo.InvariantCulture) + "°" : "");
            _orderHint.Show(KeyHint.LeftMouse, showElevation ? "Fly" : "Lock");
            _cancelHint.Show(KeyHint.RightMouse, "Cancel");
        }

        /// <summary>
        /// Shows the distance of an orbit being placed beside its handle, given in the scaled camera's space:
        /// a station across the system is too far from the ship for local floats.
        /// </summary>
        public void ShowOrbit(Camera scaledCamera, Vector3 handle, string distance)
        {
            _point = handle;
            _orbitCamera = scaledCamera;
            _ordering = true;
            _distance.text = distance;
            _orderHint.Show(KeyHint.LeftMouse, "Set");
            _cancelHint.Show(KeyHint.RightMouse, "Cancel");
        }

        /// <summary>Hides the move order label.</summary>
        public void HideOrder() => _ordering = false;

        /// <summary>Applies speed values from the pilot and pings the readout on throttle input.</summary>
        public void ShowSpeed(float current, float target, float max, bool pressed)
        {
            float ratio = max > 0 ? 1f / max : 0f;
            Rect track = _throttleTrack.rect;
            Vector2 trackTop = _throttleTrack.anchoredPosition;
            Vector2 trackBottom = trackTop - Vector2.up * track.height;
            _speedSet.anchoredPosition = trackBottom;
            _speedSet.sizeDelta = new Vector2(track.width, track.height * Mathf.Clamp01(target * ratio));
            float tickX = trackTop.x + (track.width - _speedNow.rect.width) * 0.5f;
            float tickY = trackBottom.y + _speedNow.rect.height * 0.5f + track.height * Mathf.Clamp01(current * ratio);
            _speedNow.anchoredPosition = new Vector2(tickX, tickY);
            string targetLabel = Mathf.RoundToInt(current) != Mathf.RoundToInt(target)
                ? "  <size=13><color=#9A9AA4>→ " + DistanceUnits.Format(target) + "/s</color></size>" : "";
            _speed.text = DistanceUnits.Format(current) + "/s" + targetLabel;
            if (pressed)
                _speedFade.Ping(Time.unscaledTime);
        }

        /// <summary>Shows the current arrival mode and optionally pings the toast.</summary>
        public void ShowArrivalMode(ArrivalMode mode, bool pressed)
        {
            bool orbit = mode == ArrivalMode.Orbit;
            _arrival.text = orbit ? "Orbit" : "Fly through";
            _arrivalSymbol.sprite = orbit ? _orbitSymbol : _throughSymbol;
            if (pressed)
                _modeFade.Ping(Time.unscaledTime);
        }

        /// <summary>Sets the keys and distances of the warp landing choices.</summary>
        public void SetLandingChoices(string[] keys, string[] labels) => _statusView.SetLandingChoices(keys, labels);

        /// <summary>Shows warp, cruise, orbit or camera status, or hides it with null.</summary>
        public void ShowStatus(FlightStatus? status)
        {
            _hasStatus = status.HasValue;
            if (!_hasStatus)
                return;
            _statusFade.Ping(Time.unscaledTime);
            _statusView.Show(status.Value);
        }


        /// <summary>Keeps the readout beside the ship for the current session.</summary>
        public void SetPinned(bool pinned) => _pinned = pinned;

        /// <summary>Whether the readout stays beside the ship instead of showing on input.</summary>
        public bool IsPinned => _pinned;

        /// <summary>Radius of the target-position circle, in screen pixels.</summary>
        public float LockMarkerRadius => _lockMarker != null ? _lockMarker.rect.width * 0.5f * _lockMarker.lossyScale.x : 0f;

        #endregion
        private void PlaceLockMarker(Camera camera)
        {
            if (_lockMarker == null)
                return;
            bool show = _lockPoint.HasValue && TryPlace(_lockMarker, _canvas, camera, Project(_lockPoint.Value), Vector2.zero);
            _lockMarker.gameObject.SetActive(show);
            if (!show || _ship == null || _lockLabel == null)
                return;
            Vector3 offset = _lockPoint.Value - _ship.position;
            float distance = offset.magnitude;
            float angle = distance > 0f ? Mathf.Asin(Mathf.Clamp(offset.y / distance, -1f, 1f)) * Mathf.Rad2Deg : 0f;
            _lockLabel.text = $"{DistanceUnits.Format(distance)}  {angle.ToString("0", CultureInfo.InvariantCulture)}°";
        }

        private Vector3 Project(Vector3 point)
        {
            if (_projectionCamera == null)
                return point;
            double3 scaled = (_scaledOrigin + new double3(point.x, point.y, point.z)) * SolarSystemBuilder.Scale;
            return new Vector3((float)scaled.x, (float)scaled.y, (float)scaled.z);
        }
    }
}
