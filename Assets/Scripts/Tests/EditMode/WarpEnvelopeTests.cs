using AstralDeep.SystemView;
using NUnit.Framework;

namespace AstralDeep.Tests
{
    public sealed class WarpEnvelopeTests
    {
        private const float Step = 0.02f;

        [Test]
        public void Idle_ShowsNothing()
        {
            var envelope = new WarpEnvelope();
            envelope.Tick(false, -1f, 0f, 1f, Step, 0f);
            AssertOff(envelope);
        }

        [Test]
        public void Braking_HoldsAFloorUntilTheWarpEnds()
        {
            var envelope = new WarpEnvelope();
            envelope.Tick(true, 1f, 1f, 1f, Step, 0f);
            envelope.Tick(true, -1f, 0.05f, 1f, Step, 0f);
            Assert.AreEqual(0.4f, envelope.Strength, 1e-4f);
        }

        [Test]
        public void ReachingPeak_FlashesOnce()
        {
            var envelope = new WarpEnvelope();
            envelope.Tick(true, 0.9f, 0.9f, 1f, Step, 0f);
            Assert.AreEqual(0f, envelope.Flash);
            envelope.Tick(true, -1f, 1f, 1f, Step, 0f);
            Assert.Greater(envelope.Flash, 0f);
            for (int i = 0; i < 40; i++)
                envelope.Tick(true, -1f, 1f, 1f, Step, 0f);
            Assert.AreEqual(0f, envelope.Flash);
        }

        [Test]
        public void Ending_ThudsOnceThenClears()
        {
            var envelope = new WarpEnvelope();
            envelope.Tick(true, 0.8f, 0.8f, 1f, Step, 0f);
            envelope.Tick(false, -1f, 0f, 1f, Step, 0f);
            Assert.Greater(envelope.Thud, 0f);
            Assert.Greater(envelope.Flash, 0f);

            for (int i = 0; i < 60; i++)
                envelope.Tick(false, -1f, 0f, 1f, Step, 0f);
            AssertOff(envelope);
        }

        [Test]
        public void Approaching_FadesOutThenKicksOnceShortOfTheDestination()
        {
            var envelope = new WarpEnvelope();
            envelope.Tick(true, -1f, 1f, 1f, Step, 0f);
            envelope.Tick(true, -1f, 0.2f, 0.5f, Step, 0f);
            Assert.AreEqual(0.2f, envelope.Strength, 1e-4f);

            envelope.Tick(true, -1f, 0.1f, 0f, Step, 0f);
            Assert.Greater(envelope.Thud, 0f);
            for (int i = 0; i < 60; i++)
                envelope.Tick(true, -1f, 0.05f, 0f, Step, 0f);
            AssertOff(envelope);

            // The warp ending afterwards is not a second drop-out.
            envelope.Tick(false, -1f, 0f, 0f, Step, 0f);
            AssertOff(envelope);
        }

        [Test]
        public void Reset_ClearsWithoutThud()
        {
            var envelope = new WarpEnvelope();
            envelope.Tick(true, 1f, 1f, 1f, Step, 0f);
            envelope.Reset();
            envelope.Tick(false, -1f, 0f, 1f, Step, 0f);
            AssertOff(envelope);
        }

        private static void AssertOff(WarpEnvelope envelope)
        {
            Assert.AreEqual(0f, envelope.Strength);
            Assert.AreEqual(0f, envelope.Rumble);
            Assert.AreEqual(0f, envelope.Thud);
            Assert.AreEqual(0f, envelope.Flash);
        }
    }
}
