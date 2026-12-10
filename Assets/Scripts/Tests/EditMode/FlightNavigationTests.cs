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
        public void CancelWarp_SlowsDownOutOfTheWarpInsteadOfStoppingDead()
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
                double speed = warp.Speed;
                double3 at = space.Origin;
                Assert.That(speed, Is.Positive);
                Assert.That(warp.Cancel(), Is.True);
                for (int i = 0; i < 1000 && warp.IsActive; i++)
                {
                    warp.Tick(0.02f);
                    Assert.That(warp.Speed, Is.LessThanOrEqualTo(speed));
                    Assert.That(math.length(space.Origin - at), Is.LessThanOrEqualTo(speed * 0.0201d));
                    speed = warp.Speed;
                    at = space.Origin;
                }

                Assert.That(warp.IsActive, Is.False);
                Assert.That(ship.enabled, Is.True);
                Assert.That(ship.CurrentSpeed, Is.EqualTo((float)WarpProfile.ExitSpeed));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}

