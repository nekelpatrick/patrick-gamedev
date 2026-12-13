using System.IO;
using NUnit.Framework;
using PatrickGamedev.Core.Editor;

namespace PatrickGamedev.Core.Tests
{
    public class BuildToolsTests
    {
        [Test]
        public void ArgValue_PathAfterTheFlag_ReadsItWithoutQuotes()
        {
            var args = new[] { "Unity.exe", "-buildOutput", "\"C:/out dir\"", "-quit" };
            Assert.AreEqual("C:/out dir", BuildTools.ArgValue(args, "-BUILDOUTPUT"));
        }

        [Test]
        public void ArgValue_NextTokenIsAnotherFlag_ReturnsNull()
        {
            var args = new[] { "Unity.exe", "-buildOutput", "-productName", "Game" };
            Assert.IsNull(BuildTools.ArgValue(args, "-buildOutput"));
            Assert.AreEqual("Game", BuildTools.ArgValue(args, "-productName"));
        }

        [Test]
        public void ArgValue_FlagLastOrMissing_ReturnsNull()
        {
            Assert.IsNull(BuildTools.ArgValue(new[] { "Unity.exe", "-buildOutput" }, "-buildOutput"));
            Assert.IsNull(BuildTools.ArgValue(new[] { "Unity.exe" }, "-buildOutput"));
        }

        [TestCase("Assets", "Assets")]
        [TestCase("assets/Build", "Assets")]
        [TestCase("Library/Out", "Library")]
        [TestCase("Packages/com.example/Builds", "Packages")]
        [TestCase("ProjectSettings", "ProjectSettings")]
        [TestCase("UserSettings/x", "UserSettings")]
        [TestCase("Temp/Build", "Temp")]
        public void ReservedFolder_OutputInsideAUnityFolder_NamesIt(string relative, string expected)
        {
            var root = Path.Combine(Path.GetTempPath(), "BuildToolsProject");
            Assert.AreEqual(expected, BuildTools.ReservedFolder(root, Path.Combine(root, relative)));
            Assert.AreEqual(expected, BuildTools.ReservedFolder(root, relative));
        }

        [TestCase("Builds")]
        [TestCase("AssetsBuild")]
        [TestCase("../Builds")]
        [TestCase("")]
        public void ReservedFolder_OutputElsewhere_ReturnsNull(string relative)
        {
            var root = Path.Combine(Path.GetTempPath(), "BuildToolsProject");
            Assert.IsNull(BuildTools.ReservedFolder(root, Path.Combine(root, relative)));
        }

        [Test]
        public void DefaultOutput_ProjectRoot_IsItsBuildsFolder()
        {
            var root = Path.Combine(Path.GetTempPath(), "BuildToolsProject");
            Assert.AreEqual(Path.Combine(root, "Builds"), BuildTools.DefaultOutput(root));
        }

        [TestCase("Assets /Build")]
        [TestCase("Assets./Build")]
        [TestCase("Assets . /Build")]
        [TestCase("Assets ")]
        public void ReservedFolder_SegmentWithTrailingSpaceOrDot_IsStillReserved(string relative)
        {
            if (Path.DirectorySeparatorChar != '\\')
            {
                Assert.Ignore("Windows strips trailing spaces and dots from path segments");
            }
            var root = Path.Combine(Path.GetTempPath(), "BuildToolsProject");
            Assert.AreEqual("Assets", BuildTools.ReservedFolder(root, Path.Combine(root, relative)));
            Assert.AreEqual("Assets", BuildTools.ReservedFolder(root, relative));
        }

        [Test]
        public void ReservedFolder_DevicePathIntoAssets_IsStillReserved()
        {
            if (Path.DirectorySeparatorChar != '\\')
            {
                Assert.Ignore("device paths are a Windows form");
            }
            var root = Path.Combine(Path.GetTempPath(), "BuildToolsProject");
            Assert.AreEqual("Assets", BuildTools.ReservedFolder(root, @"\\?\" + Path.Combine(root, "Assets", "Build")));
            Assert.AreEqual("Library", BuildTools.ReservedFolder(root, @"\\.\" + Path.Combine(root, "Library")));
            Assert.IsNull(BuildTools.ReservedFolder(root, @"\\?\" + Path.Combine(root, "Builds")));
        }
    }
}
