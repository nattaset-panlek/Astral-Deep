using AstralDeep.Ships;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class ThrusterMeshTests
    {
        [Test]
        public void Plume_follows_speed_and_burns_full_in_warp()
        {
            var root = new GameObject();
            var plume = new GameObject("Thruster", typeof(MeshRenderer));
            try
            {
                var ship = root.AddComponent<StandardShip>();
                plume.transform.localScale = new Vector3(1f, 1f, 4f);
                var follower = plume.AddComponent<ThrusterPlume>();
                follower.Follow(ship);
                Assert.AreEqual(4f, plume.transform.localScale.z, 1e-4f, "full throttle");

                ship.Halt();
                follower.Refresh();
                Assert.IsFalse(plume.GetComponent<MeshRenderer>().enabled, "standing");

                ship.enabled = false;
                follower.Refresh();
                Assert.IsTrue(plume.GetComponent<MeshRenderer>().enabled);
                Assert.AreEqual(4f, plume.transform.localScale.z, 1e-4f, "warp");
            }
            finally
            {
                Object.DestroyImmediate(plume);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Closed_hexagon_with_every_face_outward()
        {
            Mesh mesh = ThrusterMesh.Create();
            try
            {
                Vector3[] v = mesh.vertices;
                int[] t = mesh.triangles;
                Assert.AreEqual(12, v.Length);
                Assert.AreEqual(20, t.Length / 3);
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 normal = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    Vector3 face = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                    Assert.Greater(Vector3.Dot(normal, face - mesh.bounds.center), 0f, $"triangle {i / 3}");
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
