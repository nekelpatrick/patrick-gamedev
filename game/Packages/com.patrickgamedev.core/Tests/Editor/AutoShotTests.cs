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

        [Test]
        public void ShotPath_Index_IsTwoDigitPngInTheFolder()
        {
            Assert.AreEqual(System.IO.Path.Combine("runs", "shot-07.png"), AutoShot.ShotPath("runs", 7));
            Assert.AreEqual(System.IO.Path.Combine("runs", "shot-123.png"), AutoShot.ShotPath("runs", 123));
        }

        [Test]
        public void WrittenBytes_ShotMissingOrEmpty_ReturnsMinusOne()
        {
            var folder = TempFolder();
            try
            {
                System.IO.File.WriteAllBytes(AutoShot.ShotPath(folder, 0), new byte[] { 1, 2, 3 });
                Assert.AreEqual(-1L, AutoShot.WrittenBytes(folder, 2), "a missing shot counted as written");
                System.IO.File.WriteAllBytes(AutoShot.ShotPath(folder, 1), new byte[0]);
                Assert.AreEqual(-1L, AutoShot.WrittenBytes(folder, 2), "an empty shot counted as written");
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }

        [Test]
        public void WrittenBytes_EveryShotWritten_SumsTheirSizes()
        {
            var folder = TempFolder();
            try
            {
                System.IO.File.WriteAllBytes(AutoShot.ShotPath(folder, 0), new byte[3]);
                System.IO.File.WriteAllBytes(AutoShot.ShotPath(folder, 1), new byte[5]);
                Assert.AreEqual(8L, AutoShot.WrittenBytes(folder, 2));
                Assert.AreEqual(0L, AutoShot.WrittenBytes(folder, 0));
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }

        private static string TempFolder()
        {
            var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "core-autoshot-" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            return folder;
        }
    }
}
