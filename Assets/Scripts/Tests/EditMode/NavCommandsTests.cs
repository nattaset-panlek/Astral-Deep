using System;
using AstralDeep.Core;
using AstralDeep.Data;
using NUnit.Framework;

namespace AstralDeep.Tests
{
    /// <summary>The route, the marks and the travel history follow the pilot.</summary>
    public sealed class NavCommandsTests
    {
        // A straight line 0-1-2 through a lawless 1, a detour 0-3-2, and 4 on its own.
        private const string Systems = "[{\"X\":0,\"Y\":0,\"SecurityLevel\":1},{\"X\":1,\"Y\":0,\"SecurityLevel\":-1},"
            + "{\"X\":2,\"Y\":0,\"SecurityLevel\":1},{\"X\":1,\"Y\":5,\"SecurityLevel\":1},{\"X\":9,\"Y\":9}]";
        private const string Lanes = "{\"systems\":5,\"lanes\":[[0,3],[3,2],[0,1],[1,2]]}";

        private NavRouteState _state;
        private NavCommands _navigation;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            _state = new NavRouteState();
            _navigation = Create(_state);
            _changes = 0;
            _navigation.Changed += () => _changes++;
        }

        [Test]
        public void A_safer_way_avoids_low_security_and_replans_the_set_route()
        {
            Assert.IsTrue(_navigation.SetDestination(2));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, _navigation.Route);

            _navigation.Prefer(RoutePreference.Safer);
            CollectionAssert.AreEqual(new[] { 0, 3, 2 }, _navigation.Route);

            _navigation.Prefer(RoutePreference.LessSecure);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, _navigation.Route);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 1, int.MaxValue }, _navigation.JumpsFromHere());
            Assert.AreEqual(3, _changes);
        }

        [Test]
        public void A_system_without_a_way_is_no_destination()
        {
            Assert.IsFalse(_navigation.SetDestination(4));
            Assert.IsFalse(_navigation.SetDestination(0));
            Assert.AreEqual(-1, _navigation.Destination);
        }

        [Test]
        public void Arriving_moves_along_the_route_until_it_ends()
        {
            _navigation.SetDestination(2);
            _navigation.Arrive(1);
            Assert.AreEqual(1, _navigation.JumpsDone);
            Assert.AreEqual(2, _navigation.Destination);

            _navigation.Arrive(2);
            Assert.IsNull(_navigation.Route);

            _navigation.Arrive(1);
            CollectionAssert.AreEqual(new[] { 1, 2 }, new[] { _navigation.Visited[0].System, _navigation.Visited[1].System });
            Assert.AreEqual(2, _navigation.Visited.Count);
        }

        [Test]
        public void Leaving_the_route_plans_it_again()
        {
            _navigation.SetDestination(2);
            _navigation.Arrive(3);
            CollectionAssert.AreEqual(new[] { 3, 2 }, _navigation.Route);

            _navigation.Arrive(4);
            Assert.IsNull(_navigation.Route);
        }

        [Test]
        public void Saved_systems_the_galaxy_lacks_are_forgotten()
        {
            _state.Marked.AddRange(new[] { 1, 99 });
            _state.Visited.Add(new SystemVisit { System = -1 });
            _state.ActiveRoute = new[] { 0, 99 };

            NavCommands navigation = Create(_state);
            CollectionAssert.AreEqual(new[] { 1 }, navigation.Marked);
            Assert.AreEqual(0, navigation.Visited.Count);
            Assert.IsNull(navigation.Route);

            navigation.ToggleMark(1);
            Assert.IsFalse(navigation.IsMarked(1));
        }

        private static NavCommands Create(NavRouteState state)
        {
            GalaxyDatabase database = GalaxyDatabase.FromJson(Systems);
            return new NavCommands(state, database, GalaxyLanes.FromJson(Lanes, database.Count));
        }
    }
}
