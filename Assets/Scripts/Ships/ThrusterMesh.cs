using UnityEngine;

namespace AstralDeep.Ships
{
    /// <summary>Closed six-sided prism along +Z (0 to 1) that ShipThruster.shader marches through. Its flat sides sit 0.5 from the axis.</summary>
    public static class ThrusterMesh
    {
        #region Constants
        private const int Sides = 6;
        #endregion

        #region State
        private static Mesh _shared;
        #endregion

        #region Properties
        /// <summary>The one mesh every thruster uses. Scale it to the nozzle: x and y are its width and height, z the plume length.</summary>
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
        #endregion

        #region Public API
        /// <summary>A new copy of the prism; the caller destroys it.</summary>
        public static Mesh Create()
        {
            // Corners reach past 0.5 so the round glow is never cut by a flat side.
            float corner = 0.5f / Mathf.Cos(Mathf.PI / Sides);
            var vertices = new Vector3[Sides * 2];
            var triangles = new int[(Sides * 2 + (Sides - 2) * 2) * 3];
            int t = 0;
            for (int i = 0; i < Sides; i++)
            {
                float angle = i * Mathf.PI * 2f / Sides;
                vertices[i] = new Vector3(Mathf.Cos(angle) * corner, Mathf.Sin(angle) * corner, 0f);
                vertices[i + Sides] = vertices[i] + Vector3.forward;

                int next = (i + 1) % Sides;
                Add(i, next, i + Sides);
                Add(next, next + Sides, i + Sides);
            }
            for (int i = 1; i < Sides - 1; i++)
            {
                Add(0, i + 1, i);
                Add(Sides, Sides + i, Sides + i + 1);
            }
            var mesh = new Mesh { name = "Thruster", vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;

            void Add(int a, int b, int c)
            {
                triangles[t++] = a;
                triangles[t++] = b;
                triangles[t++] = c;
            }
        }
        #endregion
    }
}
