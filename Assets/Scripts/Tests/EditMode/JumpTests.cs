using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.SystemView;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Tests
{
    /// <summary>Jump range, which lanes it allows, and where the jump point sits.</summary>
    public sealed class JumpTests
    {
        // 0-1 is 10 units, 1-2 is 50.
        private const string Systems = "[{\"X\":0},{\"X\":10},{\"X\":60}]";
        private const string Lanes = "{\"systems\":3,\"lanes\":[[0,1],[1,2]]}";

        [TestCase("JumpRift_Enter")]
        [TestCase("JumpRift_Exit")]
        public void The_jump_clip_says_when_it_is_over(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"Assets/AstralDeep/SystemView/Animations/{name}.anim");
            Assert.That(System.Array.Exists(AnimationUtility.GetAnimationEvents(clip), e => e.functionName == nameof(JumpRift.OnJumpClosed)),
                "Without this event the ship never arrives.");
        }

        [Test]
        public void Load_shortens_the_jump_by_its_square_root()
        {
            Assert.AreEqual(40f, JumpMath.Range(40, 100, 0), 1e-4f);
            Assert.AreEqual(20f, JumpMath.Range(40, 100, 300), 1e-4f);
        }

        [Test]
        public void A_short_range_ship_gets_no_route_over_a_long_lane()
        {
            GalaxyDatabase database = GalaxyDatabase.FromJson(Systems);
            float range = 40f;
            var navigation = new NavCommands(new NavRouteState(), database, GalaxyLanes.FromJson(Lanes, 3), () => range);

            Assert.IsFalse(navigation.SetDestination(2));
            range = 55f;
            Assert.IsTrue(navigation.SetDestination(2));
            Assert.AreEqual(1, navigation.NextHop);
            Assert.IsTrue(navigation.CanJump);

            navigation.Arrive(1);
            Assert.AreEqual(2, navigation.NextHop);
            range = 40f;
            Assert.IsFalse(navigation.CanJump, "A ship that lost range since the route was set cannot take the lane.");
            navigation.Arrive(2);
            Assert.AreEqual(-1, navigation.NextHop);
        }

        [Test]
        public void The_jump_point_stays_put_inside_the_boundary_toward_the_destination()
        {
            GalaxyDatabase database = GalaxyDatabase.FromJson(Systems);
            double3 point = JumpPoint.Place(database.Get(0), database.Get(1), 1000d);

            Assert.AreEqual(point, JumpPoint.Place(database.Get(0), database.Get(1), 1000d));
            Assert.That(math.length(point), Is.InRange(700d, 850d));
            Assert.Greater(point.x, 0.9d * math.length(point));
        }
    }
}
