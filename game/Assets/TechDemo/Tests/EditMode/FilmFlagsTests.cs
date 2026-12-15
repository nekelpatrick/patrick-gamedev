using NUnit.Framework;

namespace TechDemo.Tests
{
    public sealed class FilmFlagsTests
    {
        [Test]
        public void FilmFlags_NoFilmFlags_KeepsPlayAsItIs()
        {
            var flags = FilmFlags.Parse(new[] { "game.exe", "-autopilot", "-burnat", "4" });
            Assert.IsFalse(flags.Still);
            Assert.AreEqual(FilmFlags.NoFocus, flags.FocusRegion);
            Assert.IsFalse(flags.NoDepthOfField);
            Assert.IsFalse(flags.AutoRecruit);
        }

        [Test]
        public void FilmFlags_NullArgs_AreNone()
        {
            var flags = FilmFlags.Parse(null);
            Assert.IsFalse(flags.Still);
            Assert.IsFalse(flags.NoDepthOfField);
            Assert.IsFalse(flags.AutoRecruit);
        }

        [TestCase("campos", 0)]
        [TestCase("Aldeia", 1)]
        [TestCase("ABADIA", 2)]
        [TestCase("1", 1)]
        public void FilmFlags_FocusOnARegion_PutsTheStillCameraThere(string key, int region)
        {
            var flags = FilmFlags.Parse(new[] { "game.exe", "-focus", key, "-nodof" });
            Assert.IsTrue(flags.Still);
            Assert.AreEqual(region, flags.FocusRegion);
            Assert.IsTrue(flags.NoDepthOfField);
        }

        [TestCase("floresta")]
        [TestCase("3")]
        [TestCase("-1")]
        [TestCase("-nodof")]
        public void FilmFlags_UnknownFocus_KeepsTheFollowCamera(string key)
        {
            var flags = FilmFlags.Parse(new[] { "game.exe", "-focus", key });
            Assert.IsFalse(flags.Still);
            Assert.AreEqual(FilmFlags.NoFocus, flags.FocusRegion);
        }

        [Test]
        public void FilmFlags_FocusWithoutAValue_KeepsTheFollowCamera()
        {
            Assert.IsFalse(FilmFlags.Parse(new[] { "game.exe", "-focus" }).Still);
        }

        [Test]
        public void FilmFlags_NoDofAndAutoRecruit_AreReadOnTheirOwn()
        {
            var flags = FilmFlags.Parse(new[] { "game.exe", "-NODOF", "-autorecruit" });
            Assert.IsTrue(flags.NoDepthOfField);
            Assert.IsTrue(flags.AutoRecruit);
            Assert.IsFalse(flags.Still);
        }

        [Test]
        public void FilmFlags_StandIn_OnlyWithAFocus()
        {
            Assert.IsTrue(FilmFlags.Parse(new[] { "game.exe", "-focus", "campos", "-standin" }).StandIn);
            Assert.IsFalse(FilmFlags.Parse(new[] { "game.exe", "-standin" }).StandIn, "a stand-in without a still camera moved the commander's start");
            Assert.IsFalse(FilmFlags.Parse(new[] { "game.exe", "-focus", "campos" }).StandIn);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void FilmFlags_StandInPoint_StandsInTheGrowthsReachOutsideTheMouth(int region)
        {
            var point = FilmFlags.StandInPoint(region);
            var mouth = WorldLayout.MouthPosition(region);
            var distance = UnityEngine.Vector2.Distance(point, new UnityEngine.Vector2(mouth.x, mouth.z));
            Assert.Greater(distance, WorldLayout.MouthRadius(region) + 1f, "the stand-in stands in the mouth");
            Assert.Less(distance, WorldLayout.MouthRadius(region) + 4f, "the stand-in stands out of the growth's reach");
            Assert.Less(point.y, mouth.z, "the stand-in stands behind the mouth, out of the still camera's view");
            Assert.AreEqual(region, WorldLayout.RegionAt(new UnityEngine.Vector3(point.x, 0f, point.y)), "the stand-in stands in another region");
        }

        [TestCase("near", 0f)]
        [TestCase("FAR", 1f)]
        [TestCase("0.25", 0.25f)]
        [TestCase("3", 1f)]
        public void FilmFlags_Zoom_SetsTheStartingFraming(string key, float zoom)
        {
            var flags = FilmFlags.Parse(new[] { "game.exe", "-zoom", key });
            Assert.IsTrue(flags.HasZoom);
            Assert.AreEqual(zoom, flags.Zoom, 1e-5f);
        }

        [TestCase("wide")]
        [TestCase("-0.5")]
        public void FilmFlags_UnknownZoom_KeepsTheSessionFraming(string key)
        {
            Assert.IsFalse(FilmFlags.Parse(new[] { "game.exe", "-zoom", key }).HasZoom);
        }

        [Test]
        public void FilmFlags_NoZoomFlag_KeepsTheSessionFraming()
        {
            Assert.IsFalse(FilmFlags.Parse(new[] { "game.exe", "-autopilot" }).HasZoom);
        }

        [Test]
        public void FilmFlags_OutOfRangeRegion_IsNoFocus()
        {
            Assert.AreEqual(FilmFlags.NoFocus, new FilmFlags(WorldLayout.RegionCount, false, false).FocusRegion);
            Assert.AreEqual(FilmFlags.NoFocus, new FilmFlags(-4, false, false).FocusRegion);
        }
    }
}
