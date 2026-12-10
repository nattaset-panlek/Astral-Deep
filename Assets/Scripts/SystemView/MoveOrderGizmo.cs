using System.Collections.Generic;
using System.Globalization;
using AstralDeep.Core;
using TMPro;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Draws a move order being placed. Solid circles: a level one at the order radius, and while tilting a vertical one
    /// through the target so the angle reads off the circle. A dashed line runs from the ship to the target.
    /// Faint axes form a plus through the ship on world directions (west/east, south/north, and down/up while tilting),
    /// each arm as long as the current order radius. Ruler rings around the ship step 1-2-5 (m, km, AU) with the zoom.
    /// Widths and dashes are in screen pixels, and everything is drawn scaled about the real camera position,
    /// so the local camera shows the gizmo at the same size on screen at any zoom. The SystemLine shader keeps the
    /// far plane from cutting the lines; labels past it are pulled closer along the view ray instead.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MoveOrderGizmo : MonoBehaviour
    {
        #region Constants
        private const int CircleSegments = 256;
        private const int RulerRings = 4;
        private const float RulerSpacingFraction = 0.25f;
        private const float LabelFontSize = 10f;
        // Inside the local camera's 10 km far plane.
        private const float MaxLabelDistance = 8000f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int WidthPixelsId = Shader.PropertyToID("_WidthPixels");
        private static readonly int DashCountId = Shader.PropertyToID("_DashCount");
        #endregion

        #region Inspector
        [SerializeField, Tooltip("Must use the AstralDeep/SystemLine shader. Its color multiplies the colors below; widths here win.")]
        private Material _material;
        [SerializeField] private Color _color = Color.white;
        [SerializeField, Min(0.1f), Tooltip("Line width in screen pixels.")]
        private float _widthPixels = 1.5f;
        [SerializeField, Min(1f), Tooltip("Length of one dash plus one gap, in screen pixels.")]
        private float _dashPixels = 12f;

        [Header("Range Axes")]
        [SerializeField] private Color _axisColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField, Min(0.1f)] private float _axisWidthPixels = 1f;

        [Header("Ruler")]
        [SerializeField] private Color _rulerColor = new Color(1f, 1f, 1f, 0.18f);
        [SerializeField, Min(0.1f)] private float _rulerWidthPixels = 1f;
        [SerializeField] private Color _rulerLabelColor = new Color(1f, 1f, 1f, 0.55f);
        [SerializeField, Min(1f), Tooltip("Ruler label height in screen pixels.")]
        private float _rulerLabelPixels = 12f;

        [Header("Course and Trail")]
        [SerializeField, Tooltip("Line from the ship to where it is flying.")]
        private Color _courseColor = new Color(1f, 1f, 1f, 0.5f);
        [SerializeField, Min(0.1f)] private float _courseWidthPixels = 2f;
        [SerializeField] private Color _trailColor = new Color(0.545f, 0.424f, 1f, 0.8f);
        [SerializeField, Min(0.1f)] private float _trailWidthPixels = 4f;
        [SerializeField, Min(0.1f), Tooltip("Seconds of flight the trail shows.")]
        private float _trailSeconds = 20f;
        [SerializeField, Tooltip("Camera distance in metres at which the trail starts to show, and is fully shown.")]
        private Vector2 _trailFade = new Vector2(150f, 400f);
        #endregion

        #region State
        private MeshRenderer _lateralAxis;
        private MeshRenderer _longitudinalAxis;
        private MeshRenderer _verticalAxis;
        private MeshRenderer _levelCircle;
        private MeshRenderer _verticalCircle;
        private MeshRenderer _radiusLine;
        private readonly List<MeshRenderer> _rings = new List<MeshRenderer>();
        private readonly List<TextMeshPro> _labels = new List<TextMeshPro>();
        private Mesh _ringMesh;
        private Mesh _segmentMesh;
        private MaterialPropertyBlock _properties;
        private MeshRenderer _course;
        private MeshRenderer _trail;
        private Mesh _trailMesh;
        private readonly ShipTrail _trailPoints = new ShipTrail();

        private SystemSpace _space;
        private Vector3 _renderOrigin;
        private double3 _trueCamera;
        private double _scale = 1d;
        private float _pixel = 0.01f;
        private double _viewDistance;
        private Quaternion _viewRotation = Quaternion.identity;

        private bool _shown;
        private Vector3 _center;
        private float _radius;
        private Vector3 _levelDirection;
        private Vector3 _target;
        private bool _isHeightPhase;
        #endregion

        #region Properties
        public bool IsVisible => _levelCircle != null && _levelCircle.enabled;
        /// <summary>Ruler look, also used by <see cref="OrbitGizmo"/> so both are tuned here.</summary>
        internal Color RulerColor => _material.GetColor(BaseColorId) * _rulerColor;
        internal float RulerWidthPixels => _rulerWidthPixels;
        public bool IsVerticalCircleVisible => _verticalCircle != null && _verticalCircle.enabled;
        #endregion

        #region Unity Lifecycle
        private void OnDestroy()
        {
            Destroy(_ringMesh);
            Destroy(_segmentMesh);
            Destroy(_trailMesh);
        }
        #endregion

        #region Public API
        /// <summary>
        /// Sets how local points reach the screen: rendered = renderOrigin + (system - trueCamera) * scale.
        /// pixelSize is one screen pixel in rendered units at the ship; viewDistance is the real camera distance in metres.
        /// </summary>
        public void SetProjection(SystemSpace space, Vector3 renderOrigin, double3 trueCamera, double scale, float pixelSize,
            double viewDistance, Quaternion viewRotation)
        {
            _space = space;
            _renderOrigin = renderOrigin;
            _trueCamera = trueCamera;
            _scale = scale;
            _pixel = pixelSize;
            _viewDistance = viewDistance;
            _viewRotation = viewRotation;
            if (_shown)
                Redraw();
        }

        /// <summary>
        /// Draws the order around center. levelDirection is the order's level direction.
        /// isHeightPhase adds the vertical circle and the up/down axis.
        /// </summary>
        public void Show(Vector3 center, float radius, Vector3 levelDirection, Vector3 target, bool isHeightPhase)
        {
            _center = center;
            _radius = radius;
            _levelDirection = levelDirection;
            _target = target;
            _isHeightPhase = isHeightPhase;
            _shown = true;
            Redraw();
        }

        /// <summary>Hides every line.</summary>
        public void Hide()
        {
            _shown = false;
            if (_levelCircle == null)
                return;

            _lateralAxis.enabled = false;
            _longitudinalAxis.enabled = false;
            _verticalAxis.enabled = false;
            _levelCircle.enabled = false;
            _verticalCircle.enabled = false;
            _radiusLine.enabled = false;
            SetRulerCount(0);
        }

        /// <summary>Draws the line from the ship to where it is flying, ending rimPixels short of it on screen: at its marker's edge.</summary>
        public void ShowCourse(Camera camera, double3 ship, double3 target, float rimPixels)
        {
            EnsureLines();
            Transform view = camera.transform;
            Vector3 start = MapSystem(ship);
            float pixel = 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, camera.pixelHeight);
            _course.enabled = TryTrimCourse(view.InverseTransformPoint(start), view.InverseTransformPoint(MapSystem(target)),
                rimPixels * pixel, out Vector3 end);
            if (!_course.enabled)
                return;

            Vector3 offset = view.TransformPoint(end) - start;
            _course.transform.SetPositionAndRotation(start, Quaternion.FromToRotation(Vector3.forward, offset));
            _course.transform.localScale = Vector3.one * offset.magnitude;
            SetRawStyle(_course, _courseColor, _courseWidthPixels, 0f);
        }

        public void HideCourse()
        {
            if (_course != null)
                _course.enabled = false;
        }

        /// <summary>Records where the ship is and, once zoomed out, draws where it has been. Call every frame.</summary>
        public void ShowTrail(double3 ship)
        {
            EnsureLines();
            _trailPoints.Record(ship, Time.time, _trailSeconds);
            Color color = _trailColor;
            color.a *= Mathf.InverseLerp(_trailFade.x, _trailFade.y, (float)_viewDistance);
            _trail.enabled = color.a > 0f;
            if (!_trail.enabled)
                return;

            _trailPoints.Build(_trailMesh, _scale, Time.time, _trailSeconds);
            _trail.transform.position = MapSystem(ship);
            SetRawStyle(_trail, color, _trailWidthPixels, 0f);
        }

        /// <summary>Hides the trail and forgets it.</summary>
        public void ClearTrail()
        {
            _trailPoints.Clear();
            if (_trail != null)
                _trail.enabled = false;
        }

        /// <summary>
        /// Where a line from ship to target must end to touch a circle around the target on screen. Points are in view space;
        /// rim is the circle's radius at depth 1. False when the ship is inside the circle.
        /// </summary>
        public static bool TryTrimCourse(Vector3 ship, Vector3 target, float rim, out Vector3 end)
        {
            end = target;
            if (target.z <= 0f)
                return true; // behind the camera: no marker to stop at

            // The screen direction from target to ship, not divided by the ship's depth, so it also holds with the ship behind.
            Vector2 toShip = new Vector2(ship.x, ship.y) * target.z - new Vector2(target.x, target.y) * ship.z;
            float length = toShip.magnitude;
            if (length <= 0f || ship.z > 0f && length / ship.z <= rim * target.z)
                return false;
            end += (Vector3)(toShip / length * (rim * target.z));
            return true;
        }

        /// <summary>A round ruler step near value: 1, 2 or 5 times a power of ten.</summary>
        public static double NiceStep(double value)
        {
            if (value <= 0d)
                return 1d;
            double power = math.pow(10d, math.floor(math.log10(value)));
            double mantissa = value / power;
            return (mantissa < 1.5d ? 1d : mantissa < 3.5d ? 2d : mantissa < 7.5d ? 5d : 10d) * power;
        }

        /// <summary>Ruler label: "500 m", "20 km", "1.5 AU".</summary>
        public static string FormatRuler(double metres)
        {
            if (metres >= DistanceUnits.AUThreshold * DistanceUnits.MetresPerAU)
                return (metres / DistanceUnits.MetresPerAU).ToString("#,0.##", CultureInfo.InvariantCulture) + " AU";
            if (metres >= DistanceUnits.MetresPerKm)
                return (metres / DistanceUnits.MetresPerKm).ToString("#,0.##", CultureInfo.InvariantCulture) + " km";
            return metres.ToString("#,0.##", CultureInfo.InvariantCulture) + " m";
        }
        #endregion

        #region Private Methods
        private void Redraw()
        {
            EnsureLines();
            Vector3 center = _center;
            float radius = _radius;

            // Axes stay on world directions (+Z is north) so they read like a compass, and grow with the radius.
            DrawSegment(_lateralAxis, center - Vector3.right * radius, center + Vector3.right * radius);
            DrawSegment(_longitudinalAxis, center - Vector3.forward * radius, center + Vector3.forward * radius);
            DrawSegment(_verticalAxis, center - Vector3.up * radius, center + Vector3.up * radius);

            DrawCircle(_levelCircle, Map(center), Quaternion.identity, radius);
            if (_isHeightPhase)
                DrawCircle(_verticalCircle, Map(center), Quaternion.LookRotation(Vector3.up, Vector3.Cross(Vector3.up, _levelDirection)), radius);

            DrawSegment(_radiusLine, center, _target);
            float dashes = Vector3.Distance(center, _target) * (float)_scale / (_dashPixels * _pixel);
            // Set on every redraw, so colors and widths can be tuned while playing.
            SetStyle(_lateralAxis, _axisColor, _axisWidthPixels);
            SetStyle(_longitudinalAxis, _axisColor, _axisWidthPixels);
            SetStyle(_verticalAxis, _axisColor, _axisWidthPixels);
            SetStyle(_levelCircle, _color, _widthPixels);
            SetStyle(_verticalCircle, _color, _widthPixels);
            SetStyle(_radiusLine, _color, _widthPixels, Mathf.Max(1f, Mathf.Round(dashes)));

            _lateralAxis.enabled = true;
            _longitudinalAxis.enabled = true;
            _verticalAxis.enabled = _isHeightPhase;
            _levelCircle.enabled = true;
            _verticalCircle.enabled = _isHeightPhase;
            _radiusLine.enabled = true;
            DrawRuler();
        }

        private void DrawRuler()
        {
            if (_space == null || _viewDistance <= 0d)
            {
                SetRulerCount(0);
                return;
            }

            SetRulerCount(RulerRings);
            double step = NiceStep(_viewDistance * RulerSpacingFraction);
            double3 center = _space.ToSystem(_center);
            for (int r = 0; r < RulerRings; r++)
            {
                double ringRadius = step * (r + 1);
                DrawCircle(_rings[r], MapSystem(center), Quaternion.identity, ringRadius);
                SetStyle(_rings[r], _rulerColor, _rulerWidthPixels);

                TextMeshPro label = _labels[r];
                label.text = FormatRuler(ringRadius);
                Vector3 offset = MapSystem(center + new double3(ringRadius, 0d, 0d)) - _renderOrigin;
                float pull = Mathf.Min(1f, MaxLabelDistance / Mathf.Max(1f, offset.magnitude));
                label.transform.SetPositionAndRotation(_renderOrigin + offset * pull, _viewRotation);
                label.transform.localScale = LabelScale(_pixel * pull);
            }
        }

        private void SetRulerCount(int count)
        {
            while (_rings.Count < count)
            {
                _rings.Add(CreateLine($"RulerRing{_rings.Count + 1}", _ringMesh));
                _labels.Add(CreateLabel($"RulerLabel{_labels.Count + 1}", transform));
            }
            for (int i = 0; i < _rings.Count; i++)
            {
                _rings[i].enabled = i < count;
                _labels[i].gameObject.SetActive(i < count);
            }
        }

        /// <summary>Label scale for a given size of one screen pixel where the label stands.</summary>
        internal Vector3 LabelScale(float pixelSize) => Vector3.one * (_rulerLabelPixels * pixelSize / LabelFontSize * 10f);

        private Vector3 Map(Vector3 local) => _space == null ? local : MapSystem(_space.ToSystem(local));

        private Vector3 MapSystem(double3 system)
        {
            double3 offset = (system - _trueCamera) * _scale;
            return _renderOrigin + new Vector3((float)offset.x, (float)offset.y, (float)offset.z);
        }

        private void EnsureLines()
        {
            if (_levelCircle != null)
                return;

            _properties = new MaterialPropertyBlock();
            _ringMesh = SystemLineMesh.CreateRing("GizmoRing", 1f, CircleSegments, Color.white);
            _segmentMesh = SystemLineMesh.Create("GizmoSegment", new[] { Vector3.zero, Vector3.forward }, Color.white);
            _lateralAxis = CreateLine("LateralAxis", _segmentMesh);
            _longitudinalAxis = CreateLine("LongitudinalAxis", _segmentMesh);
            _verticalAxis = CreateLine("VerticalAxis", _segmentMesh);
            _levelCircle = CreateLine("LevelCircle", _ringMesh);
            _verticalCircle = CreateLine("VerticalCircle", _ringMesh);
            _radiusLine = CreateLine("RadiusLine", _segmentMesh);
            _course = CreateLine("Course", _segmentMesh);
            _trailMesh = ShipTrail.CreateMesh();
            _trail = CreateLine("ShipTrail", _trailMesh);
        }

        private void DrawSegment(MeshRenderer line, Vector3 from, Vector3 to)
        {
            Vector3 start = Map(from);
            Vector3 offset = Map(to) - start;
            line.transform.SetPositionAndRotation(start, Quaternion.FromToRotation(Vector3.forward, offset));
            line.transform.localScale = Vector3.one * offset.magnitude;
        }

        private void DrawCircle(MeshRenderer line, Vector3 center, Quaternion rotation, double radius)
        {
            line.transform.SetPositionAndRotation(center, rotation);
            line.transform.localScale = Vector3.one * (float)(radius * _scale);
        }

        private void SetStyle(MeshRenderer line, Color color, float widthPixels, float dashCount = 0f) =>
            SetRawStyle(line, _material.GetColor(BaseColorId) * color, widthPixels, dashCount);

        // The course and trail skip the material's color, which is tuned faint for the order gizmo.
        private void SetRawStyle(MeshRenderer line, Color color, float widthPixels, float dashCount)
        {
            _properties.SetColor(BaseColorId, color);
            _properties.SetFloat(WidthPixelsId, widthPixels);
            _properties.SetFloat(DashCountId, dashCount);
            line.SetPropertyBlock(_properties);
        }

        private MeshRenderer CreateLine(string lineName, Mesh mesh)
        {
            MeshRenderer line = SystemLineMesh.CreateLine(lineName, transform, mesh, _material);
            line.enabled = false;
            return line;
        }

        /// <summary>A ruler label on the parent's layer. Scale it with <see cref="LabelScale"/>.</summary>
        internal TextMeshPro CreateLabel(string labelName, Transform parent)
        {
            var go = new GameObject(labelName) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<TextMeshPro>();
            label.fontSize = LabelFontSize;
            label.color = _rulerLabelColor;
            label.alignment = TextAlignmentOptions.BottomLeft;
            label.enableWordWrapping = false;
            label.rectTransform.pivot = new Vector2(0f, 0f);
            label.rectTransform.sizeDelta = new Vector2(20f, 2f);
            return label;
        }
        #endregion
    }
}
