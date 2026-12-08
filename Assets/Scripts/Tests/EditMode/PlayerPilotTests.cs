using AstralDeep.Ships;
using AstralDeep.SystemView;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class PlayerPilotTests
    {
        private const float Step = 0.02f;

        private GameObject _shipObject;
        private GameObject _pilotObject;
        private Ship _ship;
        private PlayerPilot _pilot;

        [SetUp]
        public void SetUp()
        {
            _shipObject = new GameObject("PilotTestShip");
            _ship = _shipObject.AddComponent<StandardShip>();
            _pilotObject = new GameObject("PilotTestPilot");
            _pilot = _pilotObject.AddComponent<PlayerPilot>();
            _pilot.Possess(_ship);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_shipObject);
            Object.DestroyImmediate(_pilotObject);
        }

        [Test]
        public void GetOrderPoint_TiltsAlongTheRadius()
        {
            Vector3 level = PlayerPilot.GetOrderPoint(Vector3.zero, Vector3.right, 10f, 0f);
            Vector3 up = PlayerPilot.GetOrderPoint(Vector3.zero, Vector3.right, 10f, 90f);

            Assert.Less(Vector3.Distance(level, new Vector3(10f, 0f, 0f)), 0.001f);
            Assert.Less(Vector3.Distance(up, new Vector3(0f, 10f, 0f)), 0.001f);
        }

        [Test]
        public void OrderThenTwoClicks_SendsShipToTiltedPoint()
        {
            // Pointer straight down onto a point 30 units right of the ship.
            var ray = new Ray(new Vector3(30f, 50f, 0f), Vector3.down);

            _pilot.Tick(Command(ray, isOrder: true), Step);
            Assert.AreEqual(MoveOrderPhase.Radius, _pilot.Phase);

            _pilot.Tick(Command(ray, isConfirm: true), Step);
            Assert.AreEqual(MoveOrderPhase.Height, _pilot.Phase);
            Assert.AreEqual(30f, _pilot.Radius, 0.001f);

            // Seen from the side, the line follows the pointer's direction from the ship, here inside the circle and behind it.
            Vector3 expected = PlayerPilot.GetOrderPoint(Vector3.zero, Vector3.right, 30f, 135f);
            var side = new Vector3(0f, 0f, -100f);
            var tilt = new Ray(side, expected * 0.4f - side);
            _pilot.Tick(Command(tilt), Step);
            // No pointer: the tilt stays.
            _pilot.Tick(Command(new Ray(Vector3.zero, Vector3.forward), isConfirm: true), Step);

            Assert.AreEqual(MoveOrderPhase.None, _pilot.Phase);
            Assert.IsTrue(_ship.HasDestination);
            Assert.Less(Vector3.Distance(expected, _ship.Destination), 0.2f);
        }

        [TestCase(20f, 30f)]
        [TestCase(160f, 150f)]
        public void ElevationAt_EdgeOnKeepsTheCurrentSide(float current, float expected)
        {
            // Almost edge-on: 30 and 150 degrees are both under the pointer.
            var ray = new Ray(new Vector3(-100f, 5f, 0f), Vector3.right);

            Assert.AreEqual(expected, PlayerPilot.ElevationAt(ray, Vector3.zero, Vector3.right, 10f, current), 0.5f);
        }

        [Test]
        public void Radius_CanExceedPreviousShipLimit()
        {
            var farRay = new Ray(new Vector3(10000f, 50f, 0f), Vector3.down);

            _pilot.Tick(Command(farRay, isOrder: true), Step);
            _pilot.Tick(Command(farRay), Step);

            Assert.AreEqual(10000f, _pilot.Radius, 0.001f);
        }

        [Test]
        public void Cancel_DropsOrderWithoutMovingShip()
        {
            var ray = new Ray(new Vector3(30f, 50f, 0f), Vector3.down);

            _pilot.Tick(Command(ray, isOrder: true), Step);
            _pilot.Tick(Command(ray, isCancel: true), Step);

            Assert.IsFalse(_pilot.IsOrdering);
            Assert.IsFalse(_ship.HasDestination);
        }

        [Test]
        public void ToggleArrival_SwitchesShipBetweenFlyThroughAndOrbit()
        {
            var ray = new Ray(Vector3.up, Vector3.down);

            _pilot.Tick(new PlayerPilotCommand(ray, false, false, false, isToggleArrivalPressed: true), Step);
            Assert.AreEqual(ArrivalMode.Orbit, _ship.ArrivalMode);

            _pilot.Tick(new PlayerPilotCommand(ray, false, false, false, isToggleArrivalPressed: true), Step);
            Assert.AreEqual(ArrivalMode.FlyThrough, _ship.ArrivalMode);
        }

        [Test]
        public void HoldingSlowDown_LowersThrottleAtThrottleRate()
        {
            var ray = new Ray(Vector3.up, Vector3.down);

            // Default rate 0.5 per second: one second held drops full throttle to half.
            _pilot.Tick(new PlayerPilotCommand(ray, false, false, false, throttle: -1f), 1f);

            Assert.AreEqual(0.5f, _ship.Throttle, 0.001f);
        }

        [Test]
        public void DistanceUnits_OneUnitIsOneMetre()
        {
            Assert.AreEqual("52 m", AstralDeep.Core.DistanceUnits.Format(52f));
            Assert.AreEqual("1.5 km", AstralDeep.Core.DistanceUnits.Format(1500f));
            Assert.AreEqual("2,000.0 km", AstralDeep.Core.DistanceUnits.Format(2_000_000d));
            Assert.AreEqual("3.4 AU", AstralDeep.Core.DistanceUnits.Format(3.4 * AstralDeep.Core.DistanceUnits.MetresPerAU));
        }

        private static PlayerPilotCommand Command(Ray ray, bool isOrder = false, bool isConfirm = false, bool isCancel = false)
        {
            return new PlayerPilotCommand(ray, isOrder, isConfirm, isCancel);
        }
    }
}
