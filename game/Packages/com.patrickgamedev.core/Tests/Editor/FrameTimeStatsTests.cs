using System;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class FrameTimeStatsTests
    {
        [Test]
        public void AverageMs_ThreeSamples_ReturnsMeanInMilliseconds()
        {
            var stats = new FrameTimeStats(8);
            stats.Add(0.010f);
            stats.Add(0.020f);
            stats.Add(0.030f);
            Assert.AreEqual(20f, stats.AverageMs(), 0.001f);
            Assert.AreEqual(30f, stats.MaxMs(), 0.001f);
        }

        [Test]
        public void Add_PastCapacity_KeepsOnlyNewestSamples()
        {
            var stats = new FrameTimeStats(2);
            stats.Add(1f);
            stats.Add(2f);
            stats.Add(3f);
            Assert.AreEqual(2, stats.Count);
            Assert.AreEqual(2500f, stats.AverageMs(), 0.01f);
            Assert.AreEqual(3000f, stats.MaxMs(), 0.01f);
        }

        [Test]
        public void PercentileMs_HundredSamples_ReturnsNearestRank()
        {
            var stats = new FrameTimeStats(128);
            for (var i = 100; i >= 1; i--)
            {
                stats.Add(i / 1000f);
            }
            Assert.AreEqual(99f, stats.PercentileMs(99f), 0.001f);
            Assert.AreEqual(50f, stats.PercentileMs(50f), 0.001f);
            Assert.AreEqual(100f, stats.PercentileMs(100f), 0.001f);
        }

        [Test]
        public void CountOverMs_MixedSamples_CountsOnlySlowerFrames()
        {
            var stats = new FrameTimeStats(8);
            stats.Add(0.010f);
            stats.Add(0.016f);
            stats.Add(0.020f);
            stats.Add(0.040f);
            Assert.AreEqual(2, stats.CountOverMs(16.7f));
            Assert.AreEqual(1, stats.CountOverMs(33.3f));
            Assert.AreEqual(0, stats.CountOverMs(50f));
        }

        [Test]
        public void Clear_AfterSamples_ReportsZero()
        {
            var stats = new FrameTimeStats(4);
            stats.Add(0.5f);
            stats.Clear();
            Assert.AreEqual(0, stats.Count);
            Assert.AreEqual(0f, stats.AverageMs());
            Assert.AreEqual(0f, stats.PercentileMs(99f));
        }

        [Test]
        public void Total_PastCapacity_CountsEverySample()
        {
            var stats = new FrameTimeStats(4);
            for (var i = 0; i < 10; i++)
            {
                stats.Add(0.010f);
            }
            Assert.AreEqual(4, stats.Count);
            Assert.AreEqual(10L, stats.Total);
        }

        [Test]
        public void TotalAverageAndMax_SlowFrameLeftTheWindow_StillCountIt()
        {
            var stats = new FrameTimeStats(2);
            stats.Add(0.100f);
            stats.Add(0.010f);
            stats.Add(0.010f);
            stats.Add(0.010f);
            Assert.AreEqual(10f, stats.MaxMs(), 0.001f);
            Assert.AreEqual(100f, stats.TotalMaxMs(), 0.001f);
            Assert.AreEqual(32.5f, stats.TotalAverageMs(), 0.001f);
        }

        [Test]
        public void Clear_AfterSamples_ResetsTheTotals()
        {
            var stats = new FrameTimeStats(2);
            stats.Add(0.5f);
            stats.Add(0.5f);
            stats.Add(0.5f);
            stats.Clear();
            Assert.AreEqual(0L, stats.Total);
            Assert.AreEqual(0f, stats.TotalAverageMs());
            Assert.AreEqual(0f, stats.TotalMaxMs());
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        [TestCase(-0.01f)]
        public void Add_InvalidSample_IsRejectedAndLeavesTheTotals(float sample)
        {
            var stats = new FrameTimeStats(4);
            stats.Add(0.01f);
            Assert.IsFalse(stats.Add(sample));
            Assert.AreEqual(1L, stats.Total);
            Assert.AreEqual(1, stats.Count);
            Assert.AreEqual(10f, stats.TotalAverageMs(), 0.001f);
            Assert.AreEqual(10f, stats.TotalMaxMs(), 0.001f);
        }

        [Test]
        public void Constructor_ZeroCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FrameTimeStats(0));
        }
    }
}
