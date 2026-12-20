using System.IO;
using NUnit.Framework;
using PatrickGamedev.Core.Editor;

namespace PatrickGamedev.Core.Tests
{
    public class BuildToolsTests
    {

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
    }
}
