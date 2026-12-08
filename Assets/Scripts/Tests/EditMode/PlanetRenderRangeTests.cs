using AstralDeep.SystemView;
using NUnit.Framework;

namespace AstralDeep.Tests
{
    public sealed class PlanetRenderRangeTests
    {
        [Test]
        public void ScreenPixels_HalvesWhenDistanceDoubles()
        {
            float near = PlanetRenderRange.ScreenPixels(5f, 100f, 60f, 1080f);
            float far = PlanetRenderRange.ScreenPixels(5f, 200f, 60f, 1080f);
            Assert.AreEqual(near / 2f, far, 0.01f);
        }

        [Test]
        public void ScreenPixels_InsideTheBody_DoesNotExplode()
        {
            float inside = PlanetRenderRange.ScreenPixels(5f, 0f, 60f, 1080f);
            Assert.IsFalse(float.IsInfinity(inside) || float.IsNaN(inside));
        }

        [TestCase(500f, 0)]
        [TestCase(180f, 0)]
        [TestCase(179f, 1)]
        [TestCase(40f, 1)]
        [TestCase(39f, 2)]
        [TestCase(8f, 2)]
        [TestCase(7f, 3)]
        [TestCase(0f, 3)]
        public void TierFor_UsesTheFourBoundaries(float pixels, int expected)
        {
            Assert.AreEqual(expected, PlanetRenderRange.TierFor(pixels));
        }

        [Test]
        public void TierFor_Hysteresis_KeepsTheOldTierJustPastTheEdge()
        {
            Assert.AreEqual(0, PlanetRenderRange.TierFor(170f, 0)); // under 180 but inside the 10% band
            Assert.AreEqual(1, PlanetRenderRange.TierFor(150f, 0)); // clearly under
            Assert.AreEqual(1, PlanetRenderRange.TierFor(190f, 1)); // over 180 but not by 10%
            Assert.AreEqual(0, PlanetRenderRange.TierFor(200f, 1));
        }

        [Test]
        public void FocusWeight_FocusTargetIsAlwaysFull_EdgeIsZero()
        {
            Assert.AreEqual(1f, PlanetRenderRange.FocusWeight(0.9f, true));
            Assert.AreEqual(1f, PlanetRenderRange.FocusWeight(0.1f, false));
            Assert.AreEqual(0f, PlanetRenderRange.FocusWeight(1f, false), 1e-5f);
        }

        [Test]
        public void Evaluate_Hero_HasOctavesAndAtmosphere_Dot_HasNeither()
        {
            PlanetLodState hero = PlanetRenderRange.Evaluate(5f, 6f, 60f, 1080f, 0f, true, 1f, 10f);
            Assert.AreEqual(0, hero.DetailLevel);
            Assert.AreEqual(10f, hero.MaxOctaves);
            Assert.IsTrue(hero.ShouldRenderAtmosphere);

            PlanetLodState dot = PlanetRenderRange.Evaluate(5f, 100000f, 60f, 1080f, 0f, true, 1f, 10f);
            Assert.AreEqual(3, dot.DetailLevel);
            Assert.AreEqual(0f, dot.MaxOctaves);
            Assert.IsFalse(dot.ShouldRenderAtmosphere);
            Assert.IsFalse(dot.ShouldRenderRing);
        }

        [Test]
        public void Evaluate_QualityCap_LimitsOctaves()
        {
            PlanetLodState hero = PlanetRenderRange.Evaluate(5f, 6f, 60f, 1080f, 0f, true, 1f, 6f);
            Assert.AreEqual(6f, hero.MaxOctaves);
        }

        [Test]
        public void Evaluate_LowerRangeScale_DropsATier()
        {
            PlanetLodState full = PlanetRenderRange.Evaluate(5f, 30f, 60f, 1080f, 0f, true, 1f, 10f);
            PlanetLodState low = PlanetRenderRange.Evaluate(5f, 30f, 60f, 1080f, 0f, true, 0.3f, 10f);
            Assert.Greater(low.DetailLevel, full.DetailLevel);
        }
    }
}
