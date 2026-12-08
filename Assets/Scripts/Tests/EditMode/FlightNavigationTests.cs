using AstralDeep.Ships;
using AstralDeep.SystemView;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace AstralDeep.Tests
{
    /// <summary>Verifies navigation behaviors used by the SystemView context menu.</summary>
    public sealed class FlightNavigationTests
    {
        [Test]
        public void Approach_BrakesAndStopsAtTheOrderedPoint()
        {
            var root = new GameObject("Approach test");
            try
            {
                var ship = root.AddComponent<StandardShip>();
                ship.Move(Vector3.forward * 2000f, stopOnArrival: true);
                for (int i = 0; i < 2000; i++)
                    ship.Tick(0.02f);

                Assert.That(ship.HasDestination, Is.False);
                Assert.That(ship.CurrentSpeed, Is.Zero);
                Assert.That(root.transform.position.z, Is.EqualTo(2000f).Within(Ship.ArriveDistance));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CancelWarp_KeepsTheCurrentPositionAndResumesNormalFlight()
        {
            var root = new GameObject("Warp exit test");
            try
            {
                var ship = root.AddComponent<StandardShip>();
                var space = new SystemSpace();
                var warp = new WarpController(space);
                var target = new Station("Station", new double3(0, 0, 10_000_000));
                Assert.That(warp.TryBegin(ship, target, 0d, out _), Is.True);
                warp.Tick(0.5f);
                warp.Tick(0.5f);
                double3 beforeExit = space.Origin;
                Assert.That(warp.Speed, Is.Positive);
                Assert.That(warp.Cancel(), Is.True);
                warp.Tick(1f);

                Assert.That(space.Origin, Is.EqualTo(beforeExit));
                Assert.That(warp.IsActive, Is.False);
                Assert.That(ship.enabled, Is.True);
                Assert.That(ship.CurrentSpeed, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}

