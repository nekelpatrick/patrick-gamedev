using System;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class ChargeMeterTests
    {
        [Test]
        public void TryUse_AllChargesSpent_RefusesUntilOneRefills()
        {
            var meter = new ChargeMeter(2, 1f);
            Assert.IsTrue(meter.TryUse(0f));
            Assert.IsTrue(meter.TryUse(0.1f));
            Assert.IsFalse(meter.TryUse(0.5f));
            Assert.IsTrue(meter.TryUse(1f));
        }

        [Test]
        public void Available_ChargesSpentTogether_RefillOneAtATime()
        {
            var meter = new ChargeMeter(2, 1f);
            meter.TryUse(0f);
            meter.TryUse(0f);
            Assert.AreEqual(0, meter.Available(0.99f));
            Assert.AreEqual(1, meter.Available(1f));
            Assert.AreEqual(1, meter.Available(1.99f));
            Assert.AreEqual(2, meter.Available(2f));
            Assert.AreEqual(2, meter.Available(50f));
        }

        [Test]
        public void TryUse_FromFull_StartsTheRefillClockAtThatUse()
        {
            var meter = new ChargeMeter(2, 1f);
            Assert.IsTrue(meter.TryUse(10f));
            Assert.AreEqual(1, meter.Available(10.5f));
            Assert.AreEqual(2, meter.Available(11f));
        }

        [Test]
        public void NextChargeProgress_HalfwayThroughARefill_IsHalf()
        {
            var meter = new ChargeMeter(1, 2f);
            Assert.AreEqual(1f, meter.NextChargeProgress(0f));
            meter.TryUse(0f);
            Assert.AreEqual(0f, meter.NextChargeProgress(0f), 0.0001f);
            Assert.AreEqual(0.5f, meter.NextChargeProgress(1f), 0.0001f);
            Assert.AreEqual(1f, meter.NextChargeProgress(2f));
        }

        [Test]
        public void SecondsToNext_FullOrRefilling_CountsDownToTheNextCharge()
        {
            var meter = new ChargeMeter(1, 20f);
            Assert.AreEqual(0f, meter.SecondsToNext(0f));
            meter.TryUse(5f);
            Assert.AreEqual(20f, meter.SecondsToNext(5f), 0.0001f);
            Assert.AreEqual(12.5f, meter.SecondsToNext(12.5f), 0.0001f);
            Assert.AreEqual(0f, meter.SecondsToNext(25f));
        }

        [Test]
        public void SecondsToNext_TwoChargesSpent_CountsOnlyTheNextOne()
        {
            var meter = new ChargeMeter(2, 1f);
            meter.TryUse(0f);
            meter.TryUse(0f);
            Assert.AreEqual(1f, meter.SecondsToNext(0f), 0.0001f);
            Assert.AreEqual(0.5f, meter.SecondsToNext(1.5f), 0.0001f);
        }

        [Test]
        public void Reset_AfterSpending_RestoresEveryCharge()
        {
            var meter = new ChargeMeter(3, 5f);
            meter.TryUse(0f);
            meter.TryUse(0f);
            meter.Reset();
            Assert.AreEqual(3, meter.Available(0f));
        }

        [Test]
        public void Constructor_NoChargesOrNoRefillTime_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChargeMeter(0, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChargeMeter(1, 0f));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Constructor_NonFiniteRefillTime_Throws(float refillSeconds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChargeMeter(1, refillSeconds));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void AnyQuery_NonFiniteTime_ThrowsAndKeepsEveryCharge(float now)
        {
            var meter = new ChargeMeter(2, 1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => meter.TryUse(now));
            Assert.Throws<ArgumentOutOfRangeException>(() => meter.Available(now));
            Assert.Throws<ArgumentOutOfRangeException>(() => meter.NextChargeProgress(now));
            Assert.Throws<ArgumentOutOfRangeException>(() => meter.SecondsToNext(now));
            Assert.AreEqual(2, meter.Available(0f));
            Assert.IsTrue(meter.TryUse(0f));
            Assert.AreEqual(2, meter.Available(1f));
        }
    }
}
