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
    }
}
