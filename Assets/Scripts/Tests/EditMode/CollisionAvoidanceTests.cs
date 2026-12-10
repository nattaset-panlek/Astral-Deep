using AstralDeep.Ships;
using AstralDeep.SystemView;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class CollisionAvoidanceTests
    {
        [TestCase(0f, 5000f, 261f)] // head-on at a station
        [TestCase(120f, 3000f, 261f)]
        [TestCase(0f, 60_000f, 50_000f)] // a planet's keep-out zone
        public void Ship_CurvesRoundWithoutStoppingOrTurningBack(float offset, float ahead, float radius)
        {
            var centre = new Vector3(offset, 0f, ahead);
            float slowest = Fly(centre, radius, null, out float closest, out float widest, out _);
            Assert.Greater(closest, radius * 0.97f);
            Assert.Less(widest, 120f, "never turns back");
            Assert.Greater(slowest, 10f);
        }

        [Test]
        public void Ship_ReachesAGoalBehindTheObstacle()
        {
            Fly(new Vector3(0f, 0f, 3000f), 261f, new Vector3(0f, 0f, 6000f), out float closest, out _, out bool isReached);
            Assert.Greater(closest, 261f * 0.97f);
            Assert.IsTrue(isReached);
        }

        private static float Fly(Vector3 centre, float radius, Vector3? goal, out float closest, out float widest, out bool isReached)
        {
            var root = new GameObject("AvoidanceTest");
            float slowest = float.MaxValue;
            closest = float.MaxValue;
            widest = 0f;
            try
            {
                var ship = root.AddComponent<StandardShip>();
                Transform at = root.transform;
                if (goal.HasValue)
                    ship.Move(goal.Value);
                for (int i = 0; i < 4000 && (!goal.HasValue || ship.HasDestination); i++)
                {
                    float look = ship.TurnRadius * 3f + ship.CurrentSpeed * 2f;
                    Vector3? toGoal = ship.HasDestination ? ship.Destination - at.position : (Vector3?)null;
                    bool isBlocked = CollisionAvoidance.TrySteer(centre - at.position, radius, at.forward, at.right, toGoal, look, out Vector3 direction);
                    ship.SteerOverride = isBlocked ? direction : (Vector3?)null;
                    ship.SpeedLimit = isBlocked
                        ? CollisionAvoidance.SpeedLimit(Vector3.Distance(centre, at.position) - radius, at.forward, direction, ship.Stats.TurnRate)
                        : float.PositiveInfinity;
                    ship.Tick(0.02f);
                    closest = Mathf.Min(closest, Vector3.Distance(centre, at.position));
                    widest = Mathf.Max(widest, Vector3.Angle(Vector3.forward, at.forward));
                    slowest = Mathf.Min(slowest, ship.CurrentSpeed);
                }
                isReached = !ship.HasDestination;
                return slowest;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
