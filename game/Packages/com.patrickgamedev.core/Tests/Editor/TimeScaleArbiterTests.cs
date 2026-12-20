using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class TimeScaleArbiterTests
    {
        [Test]
        public void Evaluate_NoPauseNoHitstop_ReturnsBaseScale()
        {
            var arbiter = new TimeScaleArbiter { BaseScale = 2f };
            Assert.AreEqual(2f, arbiter.Evaluate(10f));
        }

        [Test]
        public void Evaluate_AnyOwnerPaused_ReturnsZero()
        {
            var arbiter = new TimeScaleArbiter();
            arbiter.SetPaused("menu", true);
            arbiter.SetPaused("levelup", true);
            arbiter.SetPaused("menu", false);
            Assert.AreEqual(0f, arbiter.Evaluate(0f));
            arbiter.SetPaused("levelup", false);
            Assert.AreEqual(1f, arbiter.Evaluate(0f));
        }

        [Test]
        public void SetPaused_NullOwner_ThrowsAndLeavesTimeRunning()
        {
            var arbiter = new TimeScaleArbiter();
            Assert.Throws<System.ArgumentNullException>(() => arbiter.SetPaused(null, true));
            Assert.IsFalse(arbiter.IsPaused);
        }

        [Test]
        public void Evaluate_InsideHitstopWindow_ReturnsHitstopScale()
        {
            var arbiter = new TimeScaleArbiter { HitstopScale = 0.05f };
            arbiter.RequestHitstop(1f, 0.1f);
            Assert.AreEqual(0.05f, arbiter.Evaluate(1.05f));
            Assert.AreEqual(1f, arbiter.Evaluate(1.2f));
        }

        [Test]
        public void RequestHitstop_ShorterRequest_DoesNotShortenLongerOne()
        {
            var arbiter = new TimeScaleArbiter();
            arbiter.RequestHitstop(0f, 0.3f);
            arbiter.RequestHitstop(0.1f, 0.05f);
            Assert.IsTrue(arbiter.InHitstop(0.25f));
        }

        [Test]
        public void ClearPausesAndHitstop_AfterPauseAndHitstop_RestoresBaseScale()
        {
            var arbiter = new TimeScaleArbiter { BaseScale = 3f };
            arbiter.SetPaused(this, true);
            arbiter.RequestHitstop(0f, 5f);
            arbiter.ClearPausesAndHitstop();
            Assert.AreEqual(3f, arbiter.Evaluate(1f));
        }
    }
}
