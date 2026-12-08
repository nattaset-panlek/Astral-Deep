using AstralDeep.UI;
using NUnit.Framework;

namespace AstralDeep.Tests
{
    /// <summary>Verifies the contextual HUD readout hold and fade.</summary>
    public sealed class HudFadeTests
    {
        [Test]
        public void Ping_ExtendsHoldThenFadesOverFourTenths()
        {
            var fade = new HudFade();
            Assert.That(fade.Alpha(5f), Is.Zero);
            fade.Ping(5f);
            fade.Ping(6f);

            Assert.That(fade.Alpha(8f), Is.EqualTo(1f));
            Assert.That(fade.Alpha(8.2f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(fade.Alpha(8.41f), Is.Zero);
        }
    }
}

