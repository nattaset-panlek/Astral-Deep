using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>Flat annulus in the XZ plane, in model units (the planet is 1 unit across). One mesh covers every ring: PlanetRing.shader trims it to the look's inner and outer radius.</summary>
    public static class PlanetRingMesh
    {
        public const float InnerRadius = 0.55f;
        public const float OuterRadius = 1.5f;

        private static Mesh _shared;

        /// <summary>The one ring mesh every planet uses. Built once, never destroyed by callers (and never saved into a prefab).</summary>
        public static Mesh Shared
        {
            get
            {
                if (_shared == null)
                {
                    _shared = Create();
                    _shared.hideFlags = HideFlags.HideAndDontSave;
                }
                return _shared;
            }
        }

        public static Mesh Create(int segments = 96)
        {
            var vertices = new Vector3[segments * 2];
            var normals = new Vector3[segments * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i * 2] = dir * InnerRadius;
                vertices[i * 2 + 1] = dir * OuterRadius;
                normals[i * 2] = normals[i * 2 + 1] = Vector3.up;
                int a = i * 2, b = i * 2 + 1, c = (i + 1) % segments * 2, d = c + 1;
                int t = i * 6;
                triangles[t] = a; triangles[t + 1] = b; triangles[t + 2] = c;
                triangles[t + 3] = c; triangles[t + 4] = b; triangles[t + 5] = d;
            }
            return new Mesh { name = "PlanetRing", vertices = vertices, normals = normals, triangles = triangles };
        }
    }
}
