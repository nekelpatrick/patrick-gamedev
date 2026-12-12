using System;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class VoiceAllocatorTests
    {
        [Test]
        public void Claim_FreeVoices_TakesTheLowestFreeVoice()
        {
            var voices = new VoiceAllocator(3, new[] { 3, 3 });
            Assert.AreEqual(0, voices.Claim(0, 0f, 1f));
            Assert.AreEqual(1, voices.Claim(1, 0f, 1f));
            Assert.AreEqual(2, voices.Claim(0, 0f, 1f));
        }

        [Test]
        public void Claim_KeyAtItsLimit_StealsItsOwnOldestVoiceEvenWithFreeVoices()
        {
            var voices = new VoiceAllocator(4, new[] { 2, 4 });
            voices.Claim(0, 0f, 5f);
            voices.Claim(1, 0.1f, 5f);
            voices.Claim(0, 0.2f, 5f);
            Assert.AreEqual(0, voices.Claim(0, 0.3f, 5f));
            Assert.AreEqual(2, voices.CountPlaying(0, 0.3f));
            Assert.IsFalse(voices.IsBusy(3, 0.3f));
            Assert.AreEqual(2, voices.Claim(0, 0.4f, 5f));
        }

        [Test]
        public void Claim_AllVoicesBusy_StealsTheVoiceEndingSoonest()
        {
            var voices = new VoiceAllocator(3, new[] { 3, 3, 3 });
            voices.Claim(0, 0f, 4f);
            voices.Claim(1, 0f, 1f);
            voices.Claim(2, 0f, 2f);
            Assert.AreEqual(1, voices.Claim(0, 0.5f, 3f));
            Assert.AreEqual(0, voices.KeyOf(1, 0.5f));
            Assert.AreEqual(0, voices.CountPlaying(1, 0.5f));
        }

        [Test]
        public void Claim_AfterAVoiceEnds_ReusesIt()
        {
            var voices = new VoiceAllocator(2, new[] { 2 });
            voices.Claim(0, 0f, 1f);
            voices.Claim(0, 0f, 3f);
            Assert.IsFalse(voices.IsBusy(0, 1f));
            Assert.AreEqual(0, voices.Claim(0, 1.5f, 1f));
        }

        [Test]
        public void Claim_ZeroSeconds_LeavesTheVoiceFree()
        {
            var voices = new VoiceAllocator(2, new[] { 2 });
            Assert.AreEqual(0, voices.Claim(0, 1f, 0f));
            Assert.IsFalse(voices.IsBusy(0, 1f));
            Assert.AreEqual(0, voices.Claim(0, 1f, 1f));
        }

        [Test]
        public void Claim_NegativeOrNaNSeconds_ActsAsZero()
        {
            var voices = new VoiceAllocator(1, new[] { 1 });
            voices.Claim(0, 1f, -2f);
            Assert.IsFalse(voices.IsBusy(0, 1f));
            voices.Claim(0, 1f, float.NaN);
            Assert.IsFalse(voices.IsBusy(0, 1f));
        }

        [Test]
        public void Claim_NonFiniteTime_ThrowsAndKeepsTheBusyVoice()
        {
            var voices = new VoiceAllocator(1, new[] { 1 });
            voices.Claim(0, 0.0, 5f);
            Assert.Throws<ArgumentOutOfRangeException>(() => voices.Claim(0, double.NaN, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => voices.Claim(0, double.PositiveInfinity, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => voices.Claim(0, double.NegativeInfinity, 1f));
            Assert.IsTrue(voices.IsBusy(0, 1.0));
            Assert.AreEqual(0, voices.KeyOf(0, 1.0));
        }

        [Test]
        public void Claim_LongUptime_KeepsAShortVoiceBusy()
        {
            var voices = new VoiceAllocator(1, new[] { 1 });
            voices.Claim(0, 262144.0, 0.01f);
            Assert.IsTrue(voices.IsBusy(0, 262144.005));
            Assert.IsFalse(voices.IsBusy(0, 262144.02));
        }

        [Test]
        public void Claim_KeyOutOfRange_Throws()
        {
            var voices = new VoiceAllocator(2, new[] { 1, 1 });
            Assert.Throws<ArgumentOutOfRangeException>(() => voices.Claim(-1, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => voices.Claim(2, 0f, 1f));
        }

        [Test]
        public void Constructor_LimitBelowOne_ActsAsOne()
        {
            var voices = new VoiceAllocator(3, new[] { 0, -4 });
            Assert.AreEqual(1, voices.LimitOf(0));
            Assert.AreEqual(1, voices.LimitOf(1));
            voices.Claim(0, 0f, 5f);
            Assert.AreEqual(0, voices.Claim(0, 1f, 5f));
            Assert.AreEqual(1, voices.CountPlaying(0, 1f));
        }

        [Test]
        public void Constructor_NoVoices_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceAllocator(0, new[] { 1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceAllocator(-1, new[] { 1 }));
        }

        [Test]
        public void Constructor_NoKeys_Throws()
        {
            Assert.Throws<ArgumentException>(() => new VoiceAllocator(2, null));
            Assert.Throws<ArgumentException>(() => new VoiceAllocator(2, new int[0]));
        }

        [Test]
        public void Constructor_LimitArrayChangedLater_KeepsItsOwnCopy()
        {
            var limits = new[] { 2 };
            var voices = new VoiceAllocator(2, limits);
            limits[0] = 9;
            Assert.AreEqual(2, voices.LimitOf(0));
            Assert.AreEqual(2, voices.VoiceCount);
            Assert.AreEqual(1, voices.KeyCount);
        }

        [Test]
        public void IsBusy_VoiceOutOfRange_Throws()
        {
            var voices = new VoiceAllocator(2, new[] { 1 });
            Assert.Throws<ArgumentOutOfRangeException>(() => voices.IsBusy(-1, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => voices.IsBusy(2, 0f));
        }

        [Test]
        public void Release_VoiceOutOfRange_Throws()
        {
            var voices = new VoiceAllocator(2, new[] { 1 });
            Assert.Throws<ArgumentOutOfRangeException>(() => voices.Release(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => voices.Release(2));
        }

        [Test]
        public void IsBusy_ClockWentBackwards_IsFalse()
        {
            var voices = new VoiceAllocator(1, new[] { 1 });
            voices.Claim(0, 10f, 5f);
            Assert.IsTrue(voices.IsBusy(0, 12f));
            Assert.IsFalse(voices.IsBusy(0, 2f));
            Assert.AreEqual(-1, voices.KeyOf(0, 2f));
        }

        [Test]
        public void KeyOf_BusyVoice_ReturnsItsKey()
        {
            var voices = new VoiceAllocator(2, new[] { 1, 1 });
            var voice = voices.Claim(1, 0f, 2f);
            Assert.AreEqual(1, voices.KeyOf(voice, 1f));
            Assert.AreEqual(-1, voices.KeyOf(voice, 2f));
        }

        [Test]
        public void Release_BusyVoice_FreesItAtOnce()
        {
            var voices = new VoiceAllocator(2, new[] { 2 });
            voices.Claim(0, 0f, 5f);
            voices.Claim(0, 0f, 5f);
            voices.Release(0);
            Assert.AreEqual(1, voices.CountPlaying(0, 1f));
            Assert.AreEqual(0, voices.Claim(0, 1f, 5f));
        }

        [Test]
        public void Clear_BusyVoices_FreesThemAll()
        {
            var voices = new VoiceAllocator(2, new[] { 2 });
            voices.Claim(0, 0f, 5f);
            voices.Claim(0, 0f, 5f);
            voices.Clear();
            Assert.AreEqual(0, voices.CountPlaying(0, 1f));
            Assert.AreEqual(-1, voices.KeyOf(1, 1f));
        }
    }
}
