using NUnit.Framework;

namespace TechDemo.Tests
{
    public class BannerHoldTests
    {
        [Test]
        public void Time_HeldPastItsFadeOut_StaysAtFullStrength()
        {
            Assert.AreEqual(2.4f, BannerHold.Time(5f, 2.8f, 0.25f, 0.4f, true), 1e-5f);
        }

        [Test]
        public void Time_HeldBeforeItsFadeOut_RunsOn()
        {
            Assert.AreEqual(1f, BannerHold.Time(1f, 2.8f, 0.25f, 0.4f, true), 1e-5f);
        }

        [Test]
        public void Time_NotHeld_RunsOnToItsEnd()
        {
            Assert.AreEqual(5f, BannerHold.Time(5f, 2.8f, 0.25f, 0.4f, false), 1e-5f);
        }

        [Test]
        public void Time_HeldWithAFadeLongerThanTheBanner_NeverGoesBelowTheFadeIn()
        {
            Assert.AreEqual(0.25f, BannerHold.Time(3f, 0.3f, 0.25f, 0.4f, true), 1e-5f);
        }

        [Test]
        public void Holds_ShownBanner_MatchesOnlyTheOneAsked()
        {
            Assert.IsTrue(BannerHold.Holds("Estava vivo", "Estava vivo"));
            Assert.IsFalse(BannerHold.Holds("Um templário chega", "Estava vivo"));
            Assert.IsFalse(BannerHold.Holds("Estava vivo", null));
            Assert.IsFalse(BannerHold.Holds(null, "Estava vivo"));
        }
    }
}
