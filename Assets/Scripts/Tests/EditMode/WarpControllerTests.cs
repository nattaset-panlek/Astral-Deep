using AstralDeep.Ships;
using AstralDeep.SystemView;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class WarpControllerTests
    {
        private GameObject _root;
        private Ship _ship;
        private SystemSpace _space;
        private WarpController _warp;
        private CelestialBody _planet;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("WarpControllerTest");
            _ship = _root.AddComponent<StandardShip>();
            _space = new SystemSpace();
            _warp = new WarpController(_space);
            _planet = new Planet("Target", new double3(0d, 0d, 1.5e11), 6_000_000d);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Warp_LandsAtSafeDistancePlusExtra_AndFliesOn()
        {
            _root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Assert.IsTrue(_warp.TryBegin(_ship, _planet, 10_000d, out _));

            for (int i = 0; i < 10_000 && _warp.IsActive; i++)
            {
                _warp.Tick(0.02f);
                if (_ship.enabled)
                    _ship.Tick(0.02f);
            }

            Assert.IsFalse(_warp.IsActive);
            Assert.IsTrue(_ship.enabled);
            Assert.AreEqual((float)WarpProfile.ExitSpeed, _ship.CurrentSpeed, 1f, "only an order stops the ship");
            double expected = _planet.LandingRadius + 10_000d;
            Assert.AreEqual(expected, math.length(_planet.Position - _space.ToSystem(_root.transform.position)), 10d);
        }

        [Test]
        public void Warp_ToPoint_StopsLandingShort()
        {
            var point = new double3(0d, 0d, 500_000d);
            Assert.IsTrue(_warp.TryBegin(_ship, point, "Locked point", 10_000d, out _));
            Assert.AreEqual("Locked point", _warp.TargetName);

            for (int i = 0; i < 10_000 && _warp.IsActive; i++)
                _warp.Tick(0.02f);

            Assert.IsFalse(_warp.IsActive);
            Assert.AreEqual(10_000d, math.length(point - _space.ToSystem(_root.transform.position)), 1d);
        }

        [Test]
        public void TryBegin_TooClose_IsRefused()
        {
            _space.Origin = _planet.Position - new double3(0d, 0d, _planet.LandingRadius + 1000d);

            Assert.IsFalse(_warp.TryBegin(_ship, _planet, 0d, out string reason));
            Assert.IsNotNull(reason);
            Assert.IsTrue(_ship.enabled);
        }
    }
}
