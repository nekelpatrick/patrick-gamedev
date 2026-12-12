using System;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class KeyedCooldownTests
    {
        [Test]
        public void TryUse_FirstUse_Succeeds()
        {
            var cooldown = new KeyedCooldown(2, 0.5f);
            Assert.IsTrue(cooldown.TryUse(0, 3f));
            Assert.AreEqual(2, cooldown.KeyCount);
        }

        [Test]
        public void TryUse_InsideTheCooldown_FailsAndKeepsTheFirstUse()
        {
            var cooldown = new KeyedCooldown(1, 0.5f);
            cooldown.TryUse(0, 1f);
            Assert.IsFalse(cooldown.TryUse(0, 1.4f));
            Assert.IsTrue(cooldown.TryUse(0, 1.5f));
        }

        [Test]
        public void TryUse_OtherKey_IsNotBlocked()
        {
            var cooldown = new KeyedCooldown(2, 1f);
            cooldown.TryUse(0, 0f);
            Assert.IsTrue(cooldown.TryUse(1, 0.1f));
            Assert.IsFalse(cooldown.IsReady(0, 0.1f));
        }

        [Test]
        public void TryUse_KeyOutOfRange_Throws()
        {
            var cooldown = new KeyedCooldown(2, 1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => cooldown.TryUse(2, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => cooldown.IsReady(-1, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => cooldown.Remaining(5, 0f));
        }

        [Test]
        public void IsReady_ZeroSeconds_IsReadyAtTheSameInstant()
        {
            var cooldown = new KeyedCooldown(1, 0f);
            cooldown.Use(0, 2f);
            Assert.IsTrue(cooldown.IsReady(0, 2f));
        }

        [Test]
        public void IsReady_Checked_DoesNotStartTheCooldown()
        {
            var cooldown = new KeyedCooldown(1, 1f);
            Assert.IsTrue(cooldown.IsReady(0, 0f));
            Assert.IsTrue(cooldown.IsReady(0, 0.1f));
        }

        [Test]
        public void IsReady_ClockWentBackwards_IsReady()
        {
            var cooldown = new KeyedCooldown(1, 1f);
            cooldown.Use(0, 10f);
            Assert.IsFalse(cooldown.IsReady(0, 10.5f));
            Assert.IsTrue(cooldown.IsReady(0, 2f));
            Assert.AreEqual(0f, cooldown.Remaining(0, 2f));
        }

        [Test]
        public void IsReady_LongUptime_KeepsAShortCooldown()
        {
            var cooldown = new KeyedCooldown(1, 0.25f);
            cooldown.Use(0, 1048576.0);
            Assert.IsFalse(cooldown.IsReady(0, 1048576.2));
            Assert.IsTrue(cooldown.IsReady(0, 1048576.25));
        }

        [Test]
        public void Remaining_InsideTheCooldown_CountsDown()
        {
            var cooldown = new KeyedCooldown(1, 0.5f);
            cooldown.Use(0, 1f);
            Assert.AreEqual(0.3f, cooldown.Remaining(0, 1.2f), 0.0001f);
            Assert.AreEqual(0f, cooldown.Remaining(0, 2f));
        }

        [Test]
        public void Remaining_NeverUsed_IsZero()
        {
            Assert.AreEqual(0f, new KeyedCooldown(1, 0.5f).Remaining(0, 0f));
        }

        [Test]
        public void Use_InsideTheCooldown_RestartsIt()
        {
            var cooldown = new KeyedCooldown(1, 1f);
            cooldown.Use(0, 0f);
            cooldown.Use(0, 0.5f);
            Assert.IsFalse(cooldown.IsReady(0, 1.2f));
            Assert.IsTrue(cooldown.IsReady(0, 1.5f));
        }

        [Test]
        public void Use_NonFiniteTime_IsIgnored()
        {
            var cooldown = new KeyedCooldown(1, 1f);
            cooldown.Use(0, double.NaN);
            Assert.IsTrue(cooldown.IsReady(0, 5f));
            cooldown.Use(0, 5f);
            cooldown.Use(0, double.NaN);
            cooldown.Use(0, double.PositiveInfinity);
            Assert.IsFalse(cooldown.IsReady(0, 5.5f));
            Assert.IsTrue(cooldown.IsReady(0, 6f));
        }

        [Test]
        public void TryUse_NonFiniteTime_FailsAndRecordsNothing()
        {
            var cooldown = new KeyedCooldown(1, 1f);
            Assert.IsFalse(cooldown.TryUse(0, double.NaN));
            Assert.IsFalse(cooldown.TryUse(0, double.PositiveInfinity));
            Assert.IsFalse(cooldown.TryUse(0, double.NegativeInfinity));
            Assert.IsTrue(cooldown.TryUse(0, 3f));
            Assert.IsFalse(cooldown.IsReady(0, 3.5f));
        }

        [Test]
        public void Reset_UsedKey_IsReadyAgainAndLeavesOthers()
        {
            var cooldown = new KeyedCooldown(2, 1f);
            cooldown.Use(0, 0f);
            cooldown.Use(1, 0f);
            cooldown.Reset(0);
            Assert.IsTrue(cooldown.IsReady(0, 0.1f));
            Assert.IsFalse(cooldown.IsReady(1, 0.1f));
        }

        [Test]
        public void Clear_UsedKeys_AreAllReady()
        {
            var cooldown = new KeyedCooldown(2, 1f);
            cooldown.Use(0, 0f);
            cooldown.Use(1, 0f);
            cooldown.Clear();
            Assert.IsTrue(cooldown.IsReady(0, 0.1f));
            Assert.IsTrue(cooldown.IsReady(1, 0.1f));
        }

        [Test]
        public void Constructor_NegativeSeconds_ActsAsZero()
        {
            var cooldown = new KeyedCooldown(1, -3f);
            Assert.AreEqual(0f, cooldown.Seconds);
            cooldown.Use(0, 2f);
            Assert.IsTrue(cooldown.IsReady(0, 2f));
        }

        [Test]
        public void Constructor_NoKeys_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new KeyedCooldown(0, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KeyedCooldown(-2, 1f));
        }

        [Test]
        public void Constructor_NonFiniteSeconds_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new KeyedCooldown(1, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KeyedCooldown(1, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new KeyedCooldown(1, float.NegativeInfinity));
        }
    }
}
