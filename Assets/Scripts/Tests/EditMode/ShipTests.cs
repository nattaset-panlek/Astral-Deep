using AstralDeep.Ships;
using NUnit.Framework;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class ShipTests
    {
        private const float Step = 0.02f;

        private GameObject _root;
        private Ship _ship;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("ShipTest");
            _ship = _root.AddComponent<StandardShip>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Tick_WithoutOrder_FliesForwardAtMaxSpeed()
        {
            _ship.Tick(1f);

            Assert.AreEqual(_ship.Stats.MaxSpeed, _root.transform.position.z, 0.001f);
            Assert.AreEqual(0f, _root.transform.position.x, 0.001f);
        }

        [Test]
        public void Move_ReachablePoint_ShipPassesThroughIt()
        {
            var destination = new Vector3(800f, 400f, 1200f); // outside the 860 m turning circle at full speed
            _ship.Move(destination);

            float closest = float.MaxValue;
            for (int i = 0; i < 2000 && _ship.HasDestination; i++)
            {
                _ship.Tick(Step);
                closest = Mathf.Min(closest, Vector3.Distance(_root.transform.position, destination));
            }

            Assert.IsFalse(_ship.HasDestination);
            Assert.Less(closest, Ship.ArriveDistance + _ship.Stats.MaxSpeed * Step);
        }

        [Test]
        public void Orbit_SettlesOnCircleAroundPoint()
        {
            var destination = new Vector3(40f, 20f, 60f);
            _ship.ArrivalMode = ArrivalMode.Orbit;
            _ship.Move(destination);

            for (int i = 0; i < 3000; i++)
                _ship.Tick(Step);

            // Sample a full lap after settling: level distance stays near the orbit radius, height near the point's.
            float lapSeconds = 2f * Mathf.PI * _ship.OrbitRadius / _ship.Stats.MaxSpeed;
            for (int i = 0; i < lapSeconds / Step; i++)
            {
                _ship.Tick(Step);
                Vector3 offset = _root.transform.position - destination;
                float level = new Vector3(offset.x, 0f, offset.z).magnitude;
                Assert.AreEqual(_ship.OrbitRadius, level, _ship.OrbitRadius * 0.15f, "level distance");
                Assert.AreEqual(0f, offset.y, 2f, "height");
            }
            Assert.IsTrue(_ship.IsOrbiting);
        }

        [Test]
        public void SwitchToFlyThroughWhileOrbiting_FliesStraightOn()
        {
            _ship.ArrivalMode = ArrivalMode.Orbit;
            _ship.Move(new Vector3(0f, 0f, 5f));
            _ship.Tick(Step);
            Assert.IsTrue(_ship.IsOrbiting);

            _ship.ArrivalMode = ArrivalMode.FlyThrough;

            Assert.IsFalse(_ship.IsOrbiting);
            Assert.IsFalse(_ship.HasDestination);
        }

        [Test]
        public void Throttle_SpeedEasesTowardTargetAtAcceleration()
        {
            _ship.Tick(Step); // starts at full speed
            _ship.Throttle = 0f;

            _ship.Tick(1f);
            Assert.AreEqual(_ship.Stats.MaxSpeed - _ship.Stats.Acceleration, _ship.CurrentSpeed, 0.001f);

            for (int i = 0; i < 100; i++)
                _ship.Tick(1f);
            Assert.AreEqual(0f, _ship.CurrentSpeed, 0.001f);

            Vector3 stopped = _root.transform.position;
            _ship.Tick(1f);
            Assert.AreEqual(stopped, _root.transform.position);
        }

        [Test]
        public void Throttle_IsClampedBetweenStopAndFull()
        {
            _ship.Throttle = 5f;
            Assert.AreEqual(1f, _ship.Throttle);
            _ship.Throttle = -1f;
            Assert.AreEqual(0f, _ship.Throttle);
        }

        [Test]
        public void OrbitRadius_NeverTighterThanTurnRadius()
        {
            Assert.GreaterOrEqual(_ship.OrbitRadius, _ship.TurnRadius);
        }

        [Test]
        public void Move_PointInsideTurningCircle_SlowsDownAndReachesIt()
        {
            var destination = new Vector3(_ship.TurnRadius, 0f, 0f);
            _ship.Move(destination);

            float closest = float.MaxValue;
            for (int i = 0; i < 6000 && _ship.HasDestination; i++)
            {
                _ship.Tick(Step);
                closest = Mathf.Min(closest, Vector3.Distance(_root.transform.position, destination));
            }

            Assert.IsFalse(_ship.HasDestination);
            Assert.Less(closest, Ship.ArriveDistance + _ship.Stats.MaxSpeed * Step);
        }

        [Test]
        public void Orbit_TighterThanFullSpeedTurn_SlowsDownToHoldIt()
        {
            var destination = new Vector3(0f, 0f, 4000f);
            _ship.ArrivalMode = ArrivalMode.Orbit;
            _ship.Move(destination, orbitRadius: 250f);
            for (int i = 0; i < 6000; i++)
                _ship.Tick(Step);

            for (int i = 0; i < 3000; i++)
            {
                _ship.Tick(Step);
                Assert.AreEqual(250f, Vector3.Distance(destination, _root.transform.position), 15f);
            }
            Assert.IsTrue(_ship.IsOrbiting);
            Assert.Greater(_ship.CurrentSpeed, 30f);
        }

        [Test]
        public void Cruise_ChargesThenFliesFar_AndStopsAtThePoint()
        {
            _ship.Halt();
            _ship.Move(Vector3.forward * 150_000f, stopOnArrival: true);
            Assert.IsTrue(_ship.StartCruise());

            float peak = 0f, seconds = 0f;
            while (_ship.HasDestination && seconds < 120f)
            {
                _ship.Tick(Step);
                seconds += Step;
                peak = Mathf.Max(peak, _ship.CurrentSpeed);
                if (seconds < _ship.Stats.CruiseChargeTime - Step)
                    Assert.LessOrEqual(_ship.CurrentSpeed, _ship.Stats.MaxSpeed);
            }

            Assert.IsFalse(_ship.IsCruiseOn);
            Assert.AreEqual(150_000f, _root.transform.position.z, Ship.ArriveDistance);
            Assert.Greater(peak, 10_000f);
            Assert.Less(seconds, 45f);
        }

        [Test]
        public void Cruise_OrderBehindFastShip_TurnsBackAndArrives()
        {
            _ship.StartCruise();
            for (int i = 0; i < 1000; i++)
                _ship.Tick(Step);
            Assert.AreEqual(_ship.Stats.CruiseSpeed, _ship.CurrentSpeed, 0.1f);

            Vector3 destination = _root.transform.position + new Vector3(8000f, 0f, -3000f);
            _ship.Move(destination, stopOnArrival: true);
            for (int i = 0; i < 6000 && _ship.HasDestination; i++)
                _ship.Tick(Step);

            Assert.IsFalse(_ship.HasDestination);
            Assert.Less(Vector3.Distance(destination, _root.transform.position), 2f);
        }

        [Test]
        public void Cruise_ToOrbit_SettlesOnTheOrderedCircle()
        {
            _ship.ArrivalMode = ArrivalMode.Orbit;
            _ship.Move(new Vector3(0f, 0f, 200_000f), orbitRadius: 5000f);
            _ship.StartCruise();
            for (int i = 0; i < 10000; i++)
                _ship.Tick(Step);

            Assert.IsTrue(_ship.IsOrbiting);
            Assert.IsFalse(_ship.IsCruiseOn);
            Assert.AreEqual(5000f, Vector3.Distance(_ship.Destination, _root.transform.position), 750f);
        }

        [Test]
        public void StopCruise_BrakesToNormalSpeed()
        {
            _ship.StartCruise();
            for (int i = 0; i < 1000; i++)
                _ship.Tick(Step);
            _ship.StopCruise();
            for (int i = 0; i < 600; i++)
                _ship.Tick(Step);

            Assert.AreEqual(_ship.Stats.MaxSpeed, _ship.CurrentSpeed, 0.1f);
        }

        [Test]
        public void Stop_SlowsDownInsteadOfStoppingDead()
        {
            _ship.Tick(Step);
            _ship.Stop();
            _ship.Tick(1f);
            Assert.AreEqual(_ship.Stats.MaxSpeed - _ship.Stats.Acceleration, _ship.CurrentSpeed, 0.1f);
        }

        [Test]
        public void Turn_GathersSpeedAndSettlesWithoutSwingingPast()
        {
            _ship.Move(new Vector3(50_000f, 0f, 0f));
            Quaternion start = _root.transform.rotation;
            _ship.Tick(Step);
            Assert.Less(Quaternion.Angle(start, _root.transform.rotation), _ship.Stats.TurnRate * Step * 0.5f);

            float side = 0f;
            for (int i = 0; i < 1500; i++)
            {
                _ship.Tick(Step);
                side = Vector3.SignedAngle(_root.transform.forward, _ship.Destination - _root.transform.position, Vector3.up);
                Assert.Greater(side, -2f);
            }
            Assert.AreEqual(0f, side, 0.5f);
        }

        [Test]
        public void Move_StopsWithTheAttitudeItArrivedIn()
        {
            Vector3 along = new Vector3(0.5f, -0.7f, 1f).normalized;
            _ship.Move(along * 6000f, stopOnArrival: true);
            for (int i = 0; i < 6000 && _ship.HasDestination; i++)
                _ship.Tick(Step);

            Assert.IsFalse(_ship.HasDestination);
            Assert.Less(Vector3.Distance(along * 6000f, _root.transform.position), 3f);
            Assert.Less(Vector3.Angle(along, _root.transform.forward), 25f);
        }

        [Test]
        public void StartCruise_DestinationTooClose_IsRefused()
        {
            _ship.Move(Vector3.forward * 1000f);

            Assert.IsFalse(_ship.StartCruise());
            Assert.IsFalse(_ship.IsCruiseOn);
        }
    }
}
