using AstralDeep.Core;
using AstralDeep.SystemView;
using NUnit.Framework;

namespace AstralDeep.Tests
{
    public sealed class MoveOrderGizmoTests
    {
        [TestCase(0.9d, 1d)]
        [TestCase(2.6d, 2d)]
        [TestCase(4100d, 5000d)]
        [TestCase(8000d, 10000d)]
        public void NiceStep_RoundsToOneTwoFive(double value, double expected) =>
            Assert.That(MoveOrderGizmo.NiceStep(value), Is.EqualTo(expected).Within(1e-9));

        [Test]
        public void FormatRuler_SwitchesUnits()
        {
            Assert.That(MoveOrderGizmo.FormatRuler(500d), Is.EqualTo("500 m"));
            Assert.That(MoveOrderGizmo.FormatRuler(20000d), Is.EqualTo("20 km"));
            Assert.That(MoveOrderGizmo.FormatRuler(DistanceUnits.MetresPerAU * 1.5d), Is.EqualTo("1.5 AU"));
        }
    }
}
