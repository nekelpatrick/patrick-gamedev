using System;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class DuckEnvelopeTests
    {
        [Test]
        public void Step_NeverDucked_StaysAtOne()
        {
            var duck = new DuckEnvelope(0.3f, 0.2f, 1f);
            Assert.AreEqual(1f, duck.Step(5f, 0.1f));
        }

        [Test]
        public void Duck_AfterAttackTime_ReachesDepth()
        {
            var duck = new DuckEnvelope(0.3f, 0.2f, 1f);
            duck.Duck(0f, 5f);
            duck.Step(0.1f, 0.1f);
            Assert.Greater(duck.Level, 0.3f);
            duck.Step(0.2f, 0.1f);
            Assert.AreEqual(0.3f, duck.Level, 1e-5f);
        }

        [Test]
        public void Duck_HoldEnds_ReleasesBackToOneOverReleaseTime()
        {
            var duck = new DuckEnvelope(0.4f, 0f, 2f);
            duck.Duck(0f, 1f);
            duck.Step(0.5f, 0.5f);
            Assert.AreEqual(0.4f, duck.Level, 1e-5f);
            duck.Step(2f, 1f);
            Assert.AreEqual(0.7f, duck.Level, 1e-5f);
            duck.Step(3f, 1f);
            Assert.AreEqual(1f, duck.Level, 1e-5f);
        }

        [Test]
        public void Duck_SecondCallBeforeHoldEnds_ExtendsTheHold()
        {
            var duck = new DuckEnvelope(0.5f, 0f, 0f);
            duck.Duck(0f, 1f);
            duck.Duck(0.5f, 2f);
            Assert.AreEqual(0.5f, duck.Step(2f, 0.1f), 1e-5f);
            Assert.AreEqual(1f, duck.Step(2.6f, 0.1f), 1e-5f);
        }

        [Test]
        public void Duck_ShorterSecondCall_KeepsTheLongerHold()
        {
            var duck = new DuckEnvelope(0.5f, 0f, 0f);
            duck.Duck(0f, 3f);
            duck.Duck(0.5f, 0.5f);
            Assert.AreEqual(0.5f, duck.Step(2f, 0.1f), 1e-5f);
        }

        [Test]
        public void ReplaceHold_ShorterThanTheCurrentHold_KeepsLevelAndEndsAtTheNewDeadline()
        {
            var duck = new DuckEnvelope(0.3f, 0.2f, 0f);
            duck.Duck(0f, 5f);
            duck.Step(0.1f, 0.1f);
            var level = duck.Level;
            duck.ReplaceHold(0.1f, 0.5f);
            Assert.AreEqual(level, duck.Level);
            Assert.AreEqual(1f, duck.Step(0.7f, 0.1f), 1e-5f);
        }

        [Test]
        public void Constructor_DepthOutOfRange_Clamped()
        {
            Assert.AreEqual(1f, new DuckEnvelope(4f, 0f, 0f).Depth);
            Assert.AreEqual(0f, new DuckEnvelope(-1f, 0f, 0f).Depth);
        }

        [Test]
        public void Constructor_NonFiniteArgument_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DuckEnvelope(float.NaN, 0.1f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DuckEnvelope(0.3f, float.NaN, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DuckEnvelope(0.3f, 0.1f, float.PositiveInfinity));
        }

        [Test]
        public void Step_NaNHoldOrDeltaTime_EnvelopeStillDucks()
        {
            var duck = new DuckEnvelope(0.5f, 0.2f, 0.2f);
            duck.Duck(0f, float.NaN);
            duck.Duck(0f, 1f);
            duck.Step(0.1f, float.NaN);
            Assert.AreEqual(1f, duck.Level);
            duck.Step(0.3f, 0.2f);
            Assert.AreEqual(0.5f, duck.Level, 1e-5f);
        }

        [Test]
        public void Reset_WhileDucked_ReturnsToOneAtOnce()
        {
            var duck = new DuckEnvelope(0.2f, 0f, 5f);
            duck.Duck(0f, 10f);
            duck.Step(0.1f, 0.1f);
            duck.Reset();
            Assert.AreEqual(1f, duck.Level);
            Assert.AreEqual(1f, duck.Step(0.2f, 0.1f));
        }

        [Test]
        public void Step_HitchAcrossTheHoldEnd_ReleasesOnlyForTheTimeAfterIt()
        {
            var duck = new DuckEnvelope(0.2f, 0f, 1f);
            duck.Duck(0f, 1f);
            duck.Step(0.5f, 0.5f);
            Assert.AreEqual(0.2f, duck.Level, 1e-5f);
            duck.Step(1.1f, 0.6f);
            Assert.AreEqual(0.28f, duck.Level, 1e-5f);
        }
    }
}
