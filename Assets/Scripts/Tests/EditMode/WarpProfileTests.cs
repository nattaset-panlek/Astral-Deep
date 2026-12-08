using AstralDeep.Ships;
using NUnit.Framework;

namespace AstralDeep.Tests
{
    public sealed class WarpProfileTests
    {
        private const double AU = 149_597_870_700d;

        [TestCase(150_000d)]
        [TestCase(0.1 * AU)]
        [TestCase(1d * AU)]
        [TestCase(40d * AU)]
        public void DistanceAt_TotalTime_LandsExactly(double distance)
        {
            var profile = new WarpProfile(distance, 3d * AU, 4d, 2d);

            Assert.AreEqual(distance, profile.DistanceAt(profile.TotalTime), 1d);
            Assert.AreEqual(distance, profile.DistanceAt(profile.TotalTime + 10d), 1d);
        }

        [Test]
        public void DistanceAt_NeverGoesBack()
        {
            var profile = new WarpProfile(5d * AU, 3d * AU, 4d, 2d);
            double previous = 0d;
            for (double t = 0d; t <= profile.TotalTime; t += 0.05d)
            {
                double distance = profile.DistanceAt(t);
                Assert.GreaterOrEqual(distance, previous - 1e-3);
                previous = distance;
            }
        }

        [Test]
        public void ShortWarp_PeaksBelowTopSpeed()
        {
            var profile = new WarpProfile(150_000d, 3d * AU, 4d, 2d);

            Assert.Less(profile.PeakSpeed, 3d * AU);
            Assert.Greater(profile.PeakSpeed, WarpProfile.ExitSpeed);
        }

        // The times in Docs/Implement_SystemScaleAndWarp.md, section 6.3 (medium ship).
        [TestCase(0.1, 14.3)]
        [TestCase(1d, 16.1)]
        [TestCase(40d, 29.3)]
        public void TotalTime_MatchesDesignTable(double au, double seconds)
        {
            var profile = new WarpProfile(au * AU, 3d * AU, 4d, 2d);

            Assert.AreEqual(seconds, profile.TotalTime, 0.1d);
        }
    }
}
