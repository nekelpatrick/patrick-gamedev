using System;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class PhaseClockTests
    {
        [Test]
        public void Tick_CrossesTwoBoundaries_ReturnsTwoAndCarriesRemainder()
        {
            var clock = new PhaseClock(new[] { 1f, 1f, 5f });
            Assert.AreEqual(2, clock.Tick(2.5f));
            Assert.AreEqual(2, clock.Index);
            Assert.AreEqual(0.5f, clock.TimeInPhase, 0.0001f);
            Assert.AreEqual(0.1f, clock.PhaseProgress, 0.0001f);
        }

        [Test]
        public void Tick_PastTheLastPhase_IsFinished()
        {
            var clock = new PhaseClock(new[] { 1f, 2f });
            clock.Tick(10f);
            Assert.IsTrue(clock.IsFinished);
            Assert.AreEqual(0, clock.Tick(1f));
            Assert.AreEqual(1f, clock.PhaseProgress);
        }

        [Test]
        public void Restart_AfterFinishing_StartsAtFirstPhase()
        {
            var clock = new PhaseClock(new[] { 1f });
            clock.Tick(3f);
            clock.Restart();
            Assert.IsFalse(clock.IsFinished);
            Assert.AreEqual(0, clock.Index);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Tick_NonFiniteDelta_LeavesTheClockWhereItWas(float deltaTime)
        {
            var clock = new PhaseClock(new[] { 1f, 2f });
            clock.Tick(0.5f);
            Assert.AreEqual(0, clock.Tick(deltaTime));
            Assert.AreEqual(0, clock.Index);
            Assert.AreEqual(0.5f, clock.TimeInPhase);
            Assert.AreEqual(1, clock.Tick(0.75f));
            Assert.AreEqual(0.25f, clock.TimeInPhase, 0.0001f);
        }

        [Test]
        public void Constructor_NoPhases_Throws()
        {
            Assert.Throws<ArgumentException>(() => new PhaseClock(new float[0]));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void Constructor_NegativeOrNonFiniteDuration_Throws(float duration)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PhaseClock(new[] { 1f, duration, 2f }));
        }
    }
}
