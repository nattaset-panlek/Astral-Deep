using System.Collections.Generic;
using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>Icosphere of diameter 1 (radius 0.5) with exact normals. The shaders need no UVs, so none are made.</summary>
    public static class ProceduralSphereMesh
    {
        // Subdivision per detail tier (0 hero .. 3 dot): 10242, 2562, 642, 162 vertices. A far planet is a few pixels, so its triangles are wasted.
        private static readonly int[] TierSubdivisions = { 5, 4, 3, 2 };
        private static readonly Mesh[] TierMeshes = new Mesh[4];

#if UNITY_EDITOR
        // A script reload forgets the static array but not the meshes: drop them first or every recompile leaves another set in memory.
        static ProceduralSphereMesh()
        {
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += () =>
            {
                foreach (Mesh mesh in TierMeshes)
                    if (mesh != null)
                        Object.DestroyImmediate(mesh);
            };
        }
#endif

        /// <summary>The shared mesh for a detail tier. Built once, never destroyed by callers.</summary>
        public static Mesh ForTier(int tier)
        {
            tier = Mathf.Clamp(tier, 0, TierMeshes.Length - 1);
            if (TierMeshes[tier] == null)
            {
                TierMeshes[tier] = Create(TierSubdivisions[tier]);
                TierMeshes[tier].hideFlags = HideFlags.HideAndDontSave;
            }
            return TierMeshes[tier];
        }

        /// <summary>Subdivision 0 is 12 vertices; each level quadruples the faces: 3 = 642, 4 = 2562, 5 = 10242 vertices.</summary>
        public static Mesh Create(int subdivisions)
        {
            subdivisions = Mathf.Clamp(subdivisions, 0, 6);
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < verts.Count; i++)
                verts[i] = verts[i].normalized;
            var tris = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int level = 0; level < subdivisions; level++)
            {
                var mid = new Dictionary<long, int>();
                var next = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Midpoint(verts, mid, a, b), bc = Midpoint(verts, mid, b, c), ca = Midpoint(verts, mid, c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }

            var normals = new Vector3[verts.Count];
            var positions = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                normals[i] = verts[i];
                positions[i] = verts[i] * 0.5f;
            }
            var mesh = new Mesh { name = "PlanetSphere" + subdivisions, vertices = positions, normals = normals, triangles = tris.ToArray() };
            if (positions.Length > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = positions; // index format must be set before the data on big meshes
            mesh.triangles = tris.ToArray();
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int Midpoint(List<Vector3> verts, Dictionary<long, int> cache, int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int index))
                return index;
            verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
            index = verts.Count - 1;
            cache[key] = index;
            return index;
        }
    }
}
