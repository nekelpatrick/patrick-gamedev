using System;
using System.Globalization;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class IntStringsTests
    {
        private const string Plain = "{0}";
        private const string Seconds = "{0} s";
        private const int Size = 4096;
        private const string Underflow = "-";
        private const string Overflow = "4095+";

        [Test]
        public void Of_EveryValueBelowCount_ReturnsInvariantDigits()
        {
            var strings = new IntStrings(Plain, Size, Underflow, Overflow);
            Assert.AreEqual(Size, strings.Count);
            for (var i = 0; i < Size; i++)
            {
                Assert.AreEqual(i.ToString(CultureInfo.InvariantCulture), strings.Of(i));
            }
        }

        [Test]
        public void Of_FormatWithText_ReturnsFormattedEntries()
        {
            var strings = new IntStrings(Seconds, 128, Underflow, "127+ s");
            Assert.AreEqual("0 s", strings.Of(0));
            Assert.AreEqual("42 s", strings.Of(42));
            Assert.AreEqual("127 s", strings.Of(127));
        }

        [Test]
        public void Of_ValueAtOrAboveCount_ReturnsOverflowText()
        {
            var strings = new IntStrings(Plain, Size, Underflow, Overflow);
            Assert.AreEqual("4095", strings.Of(4095));
            Assert.AreEqual("4095+", strings.Of(4096));
            Assert.AreSame(Overflow, strings.Of(int.MaxValue));
        }

        [Test]
        public void Of_NegativeValue_ReturnsUnderflowText()
        {
            var strings = new IntStrings(Plain, Size, Underflow, Overflow);
            Assert.AreEqual("-", strings.Of(-1));
            Assert.AreSame(Underflow, strings.Of(int.MinValue));
        }

        [Test]
        public void Clamped_ValueAtOrAboveCount_ReturnsLastEntry()
        {
            var strings = IntStrings.Clamped(Seconds, 128);
            Assert.AreEqual("127 s", strings.Of(128));
            Assert.AreSame(strings.Of(127), strings.Of(int.MaxValue));
        }

        [Test]
        public void Clamped_NegativeValue_ReturnsFirstEntry()
        {
            var strings = IntStrings.Clamped(Seconds, 128);
            Assert.AreEqual("0 s", strings.Of(-1));
            Assert.AreSame(strings.Of(0), strings.Of(int.MinValue));
        }

        [Test]
        public void Of_SameValueTwice_ReturnsSameInstance()
        {
            var strings = new IntStrings(Plain, Size, Underflow, Overflow);
            Assert.AreSame(strings.Of(1234), strings.Of(1234));
        }

        [Test]
        public void Of_CurrentCultureGroupsWithDots_UsesInvariantCommas()
        {
            var previous = CultureInfo.CurrentCulture;
            var dots = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            dots.NumberFormat.NumberGroupSeparator = ".";
            try
            {
                CultureInfo.CurrentCulture = dots;
                Assert.AreEqual("1.234", string.Format("{0:N0}", 1234));
                Assert.AreEqual("1,234", IntStrings.Clamped("{0:N0}", 2000).Of(1234));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Test]
        public void Constructor_CountBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new IntStrings(Plain, 0, Underflow, Overflow));
            Assert.Throws<ArgumentOutOfRangeException>(() => IntStrings.Clamped(Plain, 0));
        }

        [Test]
        public void Constructor_NullFormatOrText_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new IntStrings(null, Size, Underflow, Overflow));
            Assert.Throws<ArgumentNullException>(() => new IntStrings(Plain, Size, null, Overflow));
            Assert.Throws<ArgumentNullException>(() => new IntStrings(Plain, Size, Underflow, null));
            Assert.Throws<ArgumentNullException>(() => IntStrings.Clamped(null, Size));
        }
    }
}
