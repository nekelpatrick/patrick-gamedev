using System;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class RagdollBudgetTests
    {
        [Test]
        public void Budget_UnderCapacity_AdmitsWithoutFreezing()
        {
            var budget = new RagdollBudget(2);
            var a = new FakeRagdoll();
            var b = new FakeRagdoll();
            Assert.IsNull(budget.Admit(a));
            Assert.IsNull(budget.Admit(b));
            Assert.AreEqual(2, budget.Count);
            Assert.AreEqual(0, a.Freezes + b.Freezes);
            Assert.AreSame(a, budget.Oldest);
            Assert.AreSame(b, budget.Newest);
        }

        [Test]
        public void Budget_OverCapacity_FreezesTheOldest()
        {
            var budget = new RagdollBudget(2);
            var a = new FakeRagdoll();
            var b = new FakeRagdoll();
            var c = new FakeRagdoll();
            budget.Admit(a);
            budget.Admit(b);
            Assert.AreSame(a, budget.Admit(c));
            Assert.AreEqual(1, a.Freezes);
            Assert.IsFalse(a.Simulating);
            Assert.AreEqual(0, b.Freezes + c.Freezes);
            Assert.IsFalse(budget.Contains(a));
            Assert.AreEqual(2, budget.Count);
            Assert.AreSame(b, budget.Oldest);
        }

        [Test]
        public void Budget_Readmit_MovesTheRagdollToNewest()
        {
            var budget = new RagdollBudget(3);
            var a = new FakeRagdoll();
            var b = new FakeRagdoll();
            budget.Admit(a);
            budget.Admit(b);
            Assert.IsNull(budget.Admit(a));
            Assert.AreEqual(2, budget.Count);
            Assert.AreSame(b, budget.Oldest);
            Assert.AreSame(a, budget.Newest);
        }

        [Test]
        public void Budget_Release_RemovesWithoutFreezing()
        {
            var budget = new RagdollBudget(2);
            var a = new FakeRagdoll();
            budget.Admit(a);
            Assert.IsTrue(budget.Release(a));
            Assert.IsFalse(budget.Release(a));
            Assert.AreEqual(0, budget.Count);
            Assert.AreEqual(0, a.Freezes);
        }

        [Test]
        public void Budget_ReleaseStill_DropsRagdollsThatStopped()
        {
            var budget = new RagdollBudget(4);
            var moving = new FakeRagdoll();
            var still = new FakeRagdoll { Simulating = false };
            budget.Admit(still);
            budget.Admit(moving);
            Assert.AreEqual(1, budget.ReleaseStill());
            Assert.AreEqual(1, budget.Count);
            Assert.AreSame(moving, budget.Oldest);
        }

        [Test]
        public void Budget_NoRoom_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RagdollBudget(0));
        }

        [Test]
        public void Budget_AdmitNull_ChangesNothing()
        {
            var budget = new RagdollBudget(1);
            Assert.IsNull(budget.Admit(null));
            Assert.AreEqual(0, budget.Count);
        }
    }
}
