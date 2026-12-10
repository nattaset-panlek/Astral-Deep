using AstralDeep.Core;
using AstralDeep.SystemView;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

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

        [TestCase(10f)]
        [TestCase(-5f)]
        public void TryTrimCourse_EndsOnTheMarkersRim(float shipDepth)
        {
            var target = new Vector3(30f, 0f, 100f);
            Assert.That(MoveOrderGizmo.TryTrimCourse(new Vector3(0f, 2f, shipDepth), target, 0.01f, out Vector3 end), Is.True);
            Assert.That(Vector2.Distance((Vector2)end / end.z, (Vector2)target / target.z), Is.EqualTo(0.01f).Within(1e-5f));
        }

        [Test]
        public void TryTrimCourse_ShipInsideMarker_DrawsNothing() =>
            Assert.That(MoveOrderGizmo.TryTrimCourse(new Vector3(0.01f, 0f, 10f), new Vector3(0f, 0f, 100f), 0.01f, out _), Is.False);

        [Test]
        public void ShipTrail_KeepsOnlyItsLifetime()
        {
            var trail = new ShipTrail();
            for (int i = 0; i <= 3000; i++)
                trail.Record(new double3(i, 0d, 0d), i * 0.01f, 10f);
            Assert.That(trail.Count, Is.InRange(40, 65));
            Assert.That(trail.Oldest.x, Is.InRange(1990d, 2050d));
        }
    }
}
