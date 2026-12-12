using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class FrameProbeTests
    {
        [Test]
        public void PacedToRefresh_FramesAtTheRefreshRate_ReturnsTrue()
        {
            Assert.IsTrue(FrameProbe.PacedToRefresh(16.6f, 60d));
        }

        [Test]
        public void PacedToRefresh_FramesFarFasterThanTheRefresh_ReturnsFalse()
        {
            Assert.IsFalse(FrameProbe.PacedToRefresh(1.56f, 60d));
        }

        [Test]
        public void PacedToRefresh_UnknownRefreshRate_ReturnsFalse()
        {
            Assert.IsFalse(FrameProbe.PacedToRefresh(16.7f, 0d));
        }

        [Test]
        public void Span_HalfASecondOfTicks_ReturnsHalfASecond()
        {
            Assert.AreEqual(0.5f, FrameProbe.Span(1000L, 6000L, 10000L), 1e-6f);
        }

        [Test]
        public void Span_EndBeforeStart_ReturnsZero()
        {
            Assert.AreEqual(0f, FrameProbe.Span(6000L, 1000L, 10000L));
        }

        [Test]
        public void Span_NoFrequency_ReturnsZero()
        {
            Assert.AreEqual(0f, FrameProbe.Span(1000L, 6000L, 0L));
        }
    }
}
