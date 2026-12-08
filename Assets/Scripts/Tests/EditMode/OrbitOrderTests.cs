using AstralDeep.SystemView;
using NUnit.Framework;
using Unity.Mathematics;

namespace AstralDeep.Tests
{
    public sealed class OrbitOrderTests
    {
        private static readonly double3 Planet = new double3(1e11, 0d, 0d);

        private static OrbitOrder Create() =>
            new OrbitOrder("Planet", Planet, 10_000_000d, 10_100_000d, 11_000_000d, Planet + new double3(0d, 0d, -2e7));

        [Test]
        public void Drag_SetsAltitudeUnderPointer_InRoundSteps()
        {
            OrbitOrder order = Create();
            double step = MoveOrderGizmo.NiceStep(30_000d);

            order.Drag(Planet + new double3(12_512_345d, 1e7, 0d), new double3(0d, -1d, 0d), 10_000d, 1e12);

            Assert.AreEqual(2_512_345d, order.Altitude, step * 0.5d + 1d);
            Assert.AreEqual(0d, order.Altitude / step - math.round(order.Altitude / step), 1e-6);
            Assert.AreEqual(1d, order.Direction.x, 1e-9);
        }

        [Test]
        public void Drag_InsideMinimum_StaysAtMinimum()
        {
            OrbitOrder order = Create();

            order.Drag(Planet + new double3(5_000_000d, 1e7, 0d), new double3(0d, -1d, 0d), 10_000d, 1e12);

            Assert.IsTrue(order.IsAtMinimum);
            Assert.AreEqual(10_100_000d, order.Radius, 1d);
        }

        [Test]
        public void Drag_RayMissesPlane_KeepsRadius()
        {
            OrbitOrder order = Create();

            order.Drag(Planet + new double3(0d, 1e7, 0d), new double3(0d, 1d, 0d), 10_000d, 1e12);
            order.Drag(Planet + new double3(0d, 1e7, 0d), new double3(1d, 0d, 0d), 10_000d, 1e12);

            Assert.AreEqual(11_000_000d, order.Radius, 1d);
        }

        [Test]
        public void EntryFrom_IsNearestPointOnCircle()
        {
            double3 entry = Create().EntryFrom(Planet + new double3(0d, 500d, -2e7));

            Assert.AreEqual(0d, math.distance(entry, Planet + new double3(0d, 0d, -11_000_000d)), 1d);
        }
    }
}
