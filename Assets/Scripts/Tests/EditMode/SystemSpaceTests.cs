using AstralDeep.Ships;
using AstralDeep.SystemView;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class SystemSpaceTests
    {
        private GameObject _root;
        private Ship _ship;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("SystemSpaceTest");
            _ship = _root.AddComponent<StandardShip>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Rebase_FarShip_MovesOriginAndKeepsEverythingInPlace()
        {
            var space = new SystemSpace { Origin = new double3(1e12, 0d, 0d) };
            _root.transform.position = new Vector3(6000f, 0f, 0f);
            _ship.Move(new Vector3(6100f, 0f, 0f));
            double3 before = space.ToSystem(_root.transform.position);

            Assert.IsTrue(space.Rebase(_ship));

            Assert.AreEqual(Vector3.zero, _root.transform.position);
            Assert.AreEqual(new Vector3(100f, 0f, 0f), _ship.Destination);
            Assert.AreEqual(before, space.ToSystem(_root.transform.position));
        }

        [Test]
        public void Rebase_NearShip_DoesNothing()
        {
            var space = new SystemSpace();
            _root.transform.position = new Vector3(100f, 0f, 0f);

            Assert.IsFalse(space.Rebase(_ship));
            Assert.AreEqual(new Vector3(100f, 0f, 0f), _root.transform.position);
        }
    }
}
