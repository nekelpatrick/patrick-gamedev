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
    }
}
