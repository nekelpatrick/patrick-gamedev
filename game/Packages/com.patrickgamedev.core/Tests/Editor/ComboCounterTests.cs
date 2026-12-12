using System;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class ComboCounterTests
    {
        [Test]
        public void Hit_InsideTheWindow_ExtendsTheChain()
        {
            var combo = new ComboCounter(1f);
            Assert.AreEqual(1, combo.Hit(0f));
            Assert.AreEqual(2, combo.Hit(0.9f));
            Assert.AreEqual(3, combo.Hit(1.8f));
            Assert.AreEqual(3, combo.Count(2.5f));
        }

        [Test]
        public void Hit_AfterTheWindowCloses_StartsANewChainAndKeepsTheBest()
        {
            var combo = new ComboCounter(1f);
            combo.Hit(0f);
            combo.Hit(0.5f);
            combo.Hit(1f);
            Assert.AreEqual(0, combo.Count(2.01f));
            Assert.AreEqual(1, combo.Hit(2.5f));
            Assert.AreEqual(3, combo.Best);
        }

        [Test]
        public void WindowLeft_HalfTheWindowGone_IsHalf()
        {
            var combo = new ComboCounter(2f);
            Assert.AreEqual(0f, combo.WindowLeft(0f));
            combo.Hit(0f);
            Assert.AreEqual(1f, combo.WindowLeft(0f), 0.0001f);
            Assert.AreEqual(0.5f, combo.WindowLeft(1f), 0.0001f);
            Assert.AreEqual(0f, combo.WindowLeft(3f));
        }

        [Test]
        public void Reset_AfterAChain_ClearsCountAndBest()
        {
            var combo = new ComboCounter(1f);
            combo.Hit(0f);
            combo.Hit(0.1f);
            combo.Reset();
            Assert.AreEqual(0, combo.Count(0.2f));
            Assert.AreEqual(0, combo.Best);
        }

        [Test]
        public void Break_InsideTheWindow_EndsTheChainAndKeepsTheBest()
        {
            var combo = new ComboCounter(1f);
            combo.Hit(0f);
            combo.Hit(0.1f);
            combo.Break();
            Assert.AreEqual(0, combo.Count(0.2f));
            Assert.AreEqual(0f, combo.WindowLeft(0.2f));
            Assert.AreEqual(2, combo.Best);
        }

        [Test]
        public void Hit_AfterABreak_StartsAtOne()
        {
            var combo = new ComboCounter(1f);
            combo.Hit(0f);
            combo.Hit(0.1f);
            combo.Break();
            Assert.AreEqual(1, combo.Hit(0.2f));
            Assert.AreEqual(2, combo.Best);
        }

        [Test]
        public void Constructor_WindowNotPositive_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ComboCounter(0f));
        }
    }
}
