using AstralDeep.Core;
using TMPro;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Draws an <see cref="OrbitOrder"/>: the circle the ship will fly, the closest circle allowed, a line from the target to the
    /// pointer, and a dashed line from the ship to where it joins.
    /// Ruler rings step 1-2-5 outward from the target's surface. Lives in scaled space, so a planet hides the far side of its circle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OrbitGizmo : MonoBehaviour
    {
        #region Constants
        private const int CircleSegments = 512;
        private const float DashCount = 48f;
        private const int RulerRings = 4;
        private const double RulerSpacingFraction = 0.125d;
        // Past the scaled camera's near plane, which would cut the labels around a station.
        private const float MinLabelDistance = 1f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int WidthPixelsId = Shader.PropertyToID("_WidthPixels");
        private static readonly int DashCountId = Shader.PropertyToID("_DashCount");
        #endregion

        #region Inspector
        [SerializeField, Tooltip("Must use the AstralDeep/SystemLine shader. The colors and widths below replace its own.")]
        private Material _material;
        [SerializeField] private Color _orbitColor = new Color(0.55f, 0.45f, 1f, 1f);
        [SerializeField, Min(0.5f)] private float _orbitWidthPixels = 2.5f;
        [SerializeField, Tooltip("Closest orbit allowed.")]
        private Color _minimumColor = new Color(1f, 0.3f, 0.3f, 0.7f);
        [SerializeField, Tooltip("Target to pointer, and ship to where it joins the orbit.")]
        private Color _lineColor = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField, Min(0.5f)] private float _lineWidthPixels = 1.5f;
        #endregion

        #region State
        private Mesh _ringMesh;
        private Mesh _segmentMesh;
        private MaterialPropertyBlock _properties;
        private MeshRenderer _orbit;
        private MeshRenderer _minimum;
        private MeshRenderer _radius;
        private MeshRenderer _entry;
        private readonly MeshRenderer[] _rings = new MeshRenderer[RulerRings];
        private readonly TextMeshPro[] _labels = new TextMeshPro[RulerRings];
        #endregion

        #region Unity Lifecycle
        private void OnDestroy()
        {
            Destroy(_ringMesh);
            Destroy(_segmentMesh);
        }
        #endregion

        #region Public API
        /// <summary>
        /// Draws the order as seen from a camera at the given system position. Call every frame while it is being placed.
        /// pixelSize is one screen pixel at distance 1; style is the gizmo whose ruler look this one copies.
        /// </summary>
        public void Show(OrbitOrder order, double3 ship, double3 camera, Quaternion viewRotation, float pixelSize, MoveOrderGizmo style)
        {
            EnsureLines(style);
            gameObject.SetActive(true);
            DrawRing(_orbit, order.Center - camera, order.Radius, _orbitColor, _orbitWidthPixels);
            DrawRing(_minimum, order.Center - camera, order.MinRadius, _minimumColor, _lineWidthPixels);
            DrawSegment(_radius, order.Center - camera, order.Handle - camera, 0f);
            DrawSegment(_entry, ship - camera, order.EntryFrom(ship) - camera, DashCount);
            DrawRuler(order, camera, viewRotation, pixelSize, style);
        }

        public void Hide() => gameObject.SetActive(false);
        #endregion

        #region Private Methods
        private void EnsureLines(MoveOrderGizmo style)
        {
            if (_orbit != null)
                return;

            _properties = new MaterialPropertyBlock();
            _ringMesh = SystemLineMesh.CreateRing("OrbitGizmoRing", 1f, CircleSegments, Color.white);
            _segmentMesh = SystemLineMesh.Create("OrbitGizmoSegment", new[] { Vector3.zero, Vector3.forward }, Color.white);
            _orbit = SystemLineMesh.CreateLine("Orbit", transform, _ringMesh, _material);
            _minimum = SystemLineMesh.CreateLine("Minimum", transform, _ringMesh, _material);
            _radius = SystemLineMesh.CreateLine("Radius", transform, _segmentMesh, _material);
            _entry = SystemLineMesh.CreateLine("Entry", transform, _segmentMesh, _material);
            for (int i = 0; i < RulerRings; i++)
            {
                _rings[i] = SystemLineMesh.CreateLine($"RulerRing{i + 1}", transform, _ringMesh, _material);
                _labels[i] = style.CreateLabel($"RulerLabel{i + 1}", transform);
            }
        }

        private void DrawRuler(OrbitOrder order, double3 camera, Quaternion viewRotation, float pixelSize, MoveOrderGizmo style)
        {
            double3 center = order.Center - camera;
            double step = MoveOrderGizmo.NiceStep(math.length(center) * RulerSpacingFraction);
            for (int i = 0; i < RulerRings; i++)
            {
                double altitude = step * (i + 1);
                double radius = order.SurfaceRadius + altitude;
                DrawRing(_rings[i], center, radius, style.RulerColor, style.RulerWidthPixels);

                Vector3 point = SolarSystemBuilder.ToScaled(center + new double3(radius, 0d, 0d));
                point *= Mathf.Max(1f, MinLabelDistance / point.magnitude);
                _labels[i].text = MoveOrderGizmo.FormatRuler(altitude);
                _labels[i].transform.SetPositionAndRotation(point, viewRotation);
                float depth = Mathf.Max(0f, Vector3.Dot(point, viewRotation * Vector3.forward));
                _labels[i].transform.localScale = style.LabelScale(pixelSize * depth);
            }
        }

        private void DrawRing(MeshRenderer line, double3 center, double radius, Color color, float width)
        {
            line.transform.position = SolarSystemBuilder.ToScaled(center);
            line.transform.localScale = Vector3.one * (float)(radius * SolarSystemBuilder.Scale);
            SetStyle(line, color, width, 0f);
        }

        private void DrawSegment(MeshRenderer line, double3 from, double3 to, float dashCount)
        {
            double3 direction = to - from;
            double length = math.length(direction);
            line.enabled = length > 0d;
            if (!line.enabled)
                return;

            // Normalized in doubles: scaled lengths around a station are too small for Vector3.normalized.
            direction /= length;
            line.transform.position = SolarSystemBuilder.ToScaled(from);
            line.transform.rotation = Quaternion.LookRotation(new Vector3((float)direction.x, (float)direction.y, (float)direction.z));
            line.transform.localScale = Vector3.one * (float)(length * SolarSystemBuilder.Scale);
            SetStyle(line, _lineColor, _lineWidthPixels, dashCount);
        }

        private void SetStyle(MeshRenderer line, Color color, float width, float dashCount)
        {
            _properties.SetColor(BaseColorId, color);
            _properties.SetFloat(WidthPixelsId, width);
            _properties.SetFloat(DashCountId, dashCount);
            line.SetPropertyBlock(_properties);
        }
        #endregion
    }
}
