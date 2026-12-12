using System.Diagnostics;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class SectionTimerTests
    {
        [Test]
        public void End_AfterABusySection_MeasuresAtLeastItsLength()
        {
            var timer = new SectionTimer();
            timer.Begin();
            Spin(2.0);
            var ms = timer.End();
            Assert.GreaterOrEqual(ms, 2f);
            Assert.AreEqual(ms, timer.LastMs);
        }

        [Test]
        public void End_ALongThenAShortSection_KeepsTheLongerAsMax()
        {
            var timer = new SectionTimer();
            timer.Begin();
            Spin(2.0);
            var longer = timer.End();
            timer.Begin();
            var shorter = timer.End();
            Assert.Less(shorter, longer);
            Assert.AreEqual(longer, timer.MaxMs);
            Assert.AreEqual(shorter, timer.LastMs);
        }

        [Test]
        public void Reset_AfterASection_ClearsLastAndMax()
        {
            var timer = new SectionTimer();
            timer.Begin();
            Spin(1.0);
            timer.End();
            timer.Reset();
            Assert.AreEqual(0f, timer.LastMs);
            Assert.AreEqual(0f, timer.MaxMs);
        }

        private static void Spin(double ms)
        {
            var until = Stopwatch.GetTimestamp() + (long)(Stopwatch.Frequency * ms / 1000.0);
            while (Stopwatch.GetTimestamp() < until)
            {
            }
        }
    }
}
