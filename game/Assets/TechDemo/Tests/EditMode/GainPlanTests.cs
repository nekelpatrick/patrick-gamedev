using NUnit.Framework;

namespace TechDemo.Tests
{
    public class GainPlanTests
    {
        [Test]
        public void ForLevel_BeforeLevelThree_GivesNothing()
        {
            Assert.AreEqual(CommanderGain.None, GainPlan.ForLevel(1));
            Assert.AreEqual(CommanderGain.None, GainPlan.ForLevel(2));
        }

        [Test]
        public void ForLevel_LevelsThreeToSix_GiveEachGainOnce()
        {
            Assert.AreEqual(CommanderGain.Reach, GainPlan.ForLevel(3));
            Assert.AreEqual(CommanderGain.Dash, GainPlan.ForLevel(4));
            Assert.AreEqual(CommanderGain.Strike, GainPlan.ForLevel(5));
            Assert.AreEqual(CommanderGain.Vigor, GainPlan.ForLevel(6));
        }

        [Test]
        public void ForLevel_PastSix_NeverAddsASecondExtraStrike()
        {
            for (var level = 7; level < 40; level++)
            {
                Assert.AreNotEqual(CommanderGain.Strike, GainPlan.ForLevel(level));
                Assert.AreNotEqual(CommanderGain.None, GainPlan.ForLevel(level));
            }
        }

        [Test]
        public void OldestPending_TwoLevelsQueuedAtFour_OpensLevelThreeWithItsReach()
        {
            var first = GainPlan.OldestPending(4, 2);
            Assert.AreEqual(3, first);
            Assert.AreEqual(CommanderGain.Reach, GainPlan.ForLevel(first));
            Assert.AreEqual(4, GainPlan.OldestPending(4, 1));
            Assert.AreEqual(CommanderGain.Dash, GainPlan.ForLevel(GainPlan.OldestPending(4, 1)));
        }

        [Test]
        public void OldestPending_NothingQueued_IsTheCurrentLevel()
        {
            Assert.AreEqual(5, GainPlan.OldestPending(5, 0));
        }

        [Test]
        public void DashCooldown_OneGain_Shortens()
        {
            Assert.AreEqual(0.37f, GainPlan.DashCooldown(0.45f, 1), 1e-5f);
        }

        [Test]
        public void DashCooldown_ManyGains_StopsAtTheFloor()
        {
            Assert.AreEqual(GainPlan.DashFloor, GainPlan.DashCooldown(0.45f, 20), 1e-5f);
        }
    }
}
