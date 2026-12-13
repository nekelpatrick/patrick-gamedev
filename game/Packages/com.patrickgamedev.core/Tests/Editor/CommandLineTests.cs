using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class CommandLineTests
    {
        private static readonly string[] Args = { "game.exe", "-horde", "1000", "-Autopilot", "-perfSeconds", "2.5", "-name", "\"rust\"", "-last" };

        [Test]
        public void Value_NamePresent_ReturnsNextArgumentUnquoted()
        {
            Assert.AreEqual("1000", CommandLine.Value(Args, "-horde"));
            Assert.AreEqual("rust", CommandLine.Value(Args, "-name"));
        }

        [Test]
        public void Value_NameIsLastOrMissing_ReturnsNull()
        {
            Assert.IsNull(CommandLine.Value(Args, "-last"));
            Assert.IsNull(CommandLine.Value(Args, "-missing"));
        }

        [Test]
        public void Has_DifferentCase_ReturnsTrue()
        {
            Assert.IsTrue(CommandLine.Has(Args, "-autopilot"));
            Assert.IsFalse(CommandLine.Has(Args, "-autoshot"));
        }

        [Test]
        public void Float_InvariantText_ParsesAndFallsBackWhenInvalid()
        {
            Assert.AreEqual(2.5f, CommandLine.Float(Args, "-perfSeconds", 0f));
            Assert.AreEqual(7f, CommandLine.Float(Args, "-name", 7f));
        }

        [TestCase("NaN")]
        [TestCase("Infinity")]
        [TestCase("-Infinity")]
        [TestCase("1e40")]
        public void Float_NotFinite_FallsBack(string text)
        {
            var args = new[] { "game.exe", "-perfSeconds", text };
            Assert.AreEqual(3f, CommandLine.Float(args, "-perfSeconds", 3f));
        }

        [Test]
        public void Int_ValidText_Parses()
        {
            Assert.AreEqual(1000, CommandLine.Int(Args, "-horde", 0));
            Assert.AreEqual(3, CommandLine.Int(Args, "-missing", 3));
        }
    }
}
