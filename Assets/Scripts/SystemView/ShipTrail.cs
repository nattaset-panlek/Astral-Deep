using System;
using System.Collections.Generic;
using AstralDeep.Core;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Where the ship has just been, as a line that fades toward its old end. Points are kept in system space,
    /// so origin shifts and the camera's scaled view do not move it.
    /// </summary>
    public sealed class ShipTrail
    {
        #region Constants
        private const int MaxPoints = 64;
        #endregion

        #region State
        // Oldest first; the last one is the ship itself and moves with it until the next sample.
        private readonly List<(double3 position, float time)> _points = new List<(double3, float)>();
        private readonly Vector3[] _vertices = new Vector3[MaxPoints * 4];
        private readonly Vector3[] _toOtherEnd = new Vector3[MaxPoints * 4];
        private readonly Color[] _colors = new Color[MaxPoints * 4];
        #endregion

        #region Properties
        public int Count => _points.Count;
        public double3 Oldest => _points[0].position;
        #endregion

        #region Public API
        /// <summary>A mesh for <see cref="Build"/> to fill.</summary>
        public static Mesh CreateMesh() => SystemLineMesh.Create("ShipTrail", new Vector3[MaxPoints + 1], Color.white);

        public void Clear() => _points.Clear();

        /// <summary>Adds the ship's position now and drops what is older than lifetime seconds.</summary>
        public void Record(double3 ship, float time, float lifetime)
        {
            while (_points.Count > 0 && time - _points[0].time > lifetime)
                _points.RemoveAt(0);
            // Between samples the newest point only follows the ship.
            if (_points.Count > 1 && time - _points[_points.Count - 2].time < lifetime / (MaxPoints - 2))
                _points.RemoveAt(_points.Count - 1);
            if (_points.Count > MaxPoints)
                _points.RemoveAt(0);
            _points.Add((ship, time));
        }

        /// <summary>Fills the mesh with the trail, relative to the ship and times scale.</summary>
        public void Build(Mesh mesh, double scale, float time, float lifetime)
        {
            double3 ship = _points[_points.Count - 1].position;
            for (int i = 0; i < MaxPoints; i++)
            {
                // Segments past the end collapse onto the ship and draw nothing.
                (Vector3 from, Color fromColor) = PointAt(i, ship, scale, time, lifetime);
                (Vector3 to, Color toColor) = PointAt(i + 1, ship, scale, time, lifetime);
                int v = i * 4;
                _vertices[v] = _vertices[v + 1] = from;
                _vertices[v + 2] = _vertices[v + 3] = to;
                _toOtherEnd[v] = _toOtherEnd[v + 1] = to - from;
                _toOtherEnd[v + 2] = _toOtherEnd[v + 3] = from - to;
                _colors[v] = _colors[v + 1] = fromColor;
                _colors[v + 2] = _colors[v + 3] = toColor;
            }
            mesh.SetVertices(_vertices, 0, _vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetUVs(0, _toOtherEnd);
            mesh.SetColors(_colors);
        }
        #endregion

        #region Private Methods
        private (Vector3, Color) PointAt(int index, double3 ship, double scale, float time, float lifetime)
        {
            (double3 position, float at) = _points[Math.Min(index, _points.Count - 1)];
            double3 offset = (position - ship) * scale;
            return (new Vector3((float)offset.x, (float)offset.y, (float)offset.z), new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((time - at) / lifetime)));
        }
        #endregion
    }
}
