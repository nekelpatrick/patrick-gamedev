using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class AutoShotTests
    {
        [Test]
        public void ShotTime_FirstShot_IsTheDelay()
        {
            Assert.AreEqual(3f, AutoShot.ShotTime(3f, 4f, 0), 1e-5f);
        }

        [Test]
        public void ShotTime_ThirdShot_IsDelayPlusTwoIntervals()
        {
            Assert.AreEqual(11f, AutoShot.ShotTime(3f, 4f, 2), 1e-5f);
        }

        [Test]
        public void ShotTime_SlowLoad_CountsFromTheFirstPlayedFrame()
        {
            Assert.AreEqual(20f, AutoShot.ShotTime(9f, 3f, 4f, 2), 1e-5f);
            Assert.AreEqual(AutoShot.ShotTime(3f, 4f, 2), AutoShot.ShotTime(0f, 3f, 4f, 2), 1e-5f);
        }
    }
}
