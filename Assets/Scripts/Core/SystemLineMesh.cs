using UnityEngine;

namespace AstralDeep.Core
{
    /// <summary>Builds meshes for the AstralDeep/SystemLine shader, which gives lines their width on screen.</summary>
    public static class SystemLineMesh
    {
        #region Constants
        // Unity culls by bounds before the shader runs; these always reach the camera, so the far plane never hides a line.
        private const float BoundsSize = 1e9f;
        #endregion

        #region Public API
        /// <summary>A closed level circle around the origin.</summary>
        public static Mesh CreateRing(string name, float radius, int segments, Color color)
        {
            var points = new Vector3[segments + 1];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i % segments * Mathf.PI * 2f / segments;
                points[i] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }
            return Create(name, points, color);
        }

        /// <summary>A line through the points, one quad per segment.</summary>
        public static Mesh Create(string name, Vector3[] points, Color color)
        {
            int segmentCount = points.Length - 1;
            var vertices = new Vector3[segmentCount * 4];
            var colors = new Color[vertices.Length];
            var toOtherEnd = new Vector3[vertices.Length];
            var segments = new Vector3[vertices.Length];
            var indices = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                int corner = i % 4;
                bool isEnd = corner >= 2;
                int point = i / 4 + (isEnd ? 1 : 0);
                vertices[i] = points[point];
                colors[i] = color;
                toOtherEnd[i] = points[isEnd ? point - 1 : point + 1] - points[point];
                segments[i] = new Vector3(corner == 0 || corner == 3 ? -1f : 1f, isEnd ? -1f : 1f, (float)point / segmentCount);
                indices[i] = i;
            }

            var mesh = new Mesh { name = name, vertices = vertices, colors = colors };
            mesh.SetUVs(0, toOtherEnd);
            mesh.SetUVs(1, segments);
            mesh.SetIndices(indices, MeshTopology.Quads, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * BoundsSize);
            return mesh;
        }

        /// <summary>Separate lines, one for each pair of points.</summary>
        public static Mesh CreateSegments(string name, Vector3[] ends, Color color)
        {
            var parts = new CombineInstance[ends.Length / 2];
            for (int i = 0; i < parts.Length; i++)
                parts[i].mesh = Create(name, new[] { ends[i * 2], ends[i * 2 + 1] }, color);

            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(parts, true, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * BoundsSize);
            foreach (CombineInstance part in parts)
                Object.DestroyImmediate(part.mesh);
            return mesh;
        }

        /// <summary>A child object on the parent's layer that draws the mesh.</summary>
        public static MeshRenderer CreateLine(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var line = go.AddComponent<MeshRenderer>();
            line.sharedMaterial = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }
        #endregion
    }
}
