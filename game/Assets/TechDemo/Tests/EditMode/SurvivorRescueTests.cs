using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class SurvivorRescueTests
    {
        private const float Health = 100f;
        private const float HitRadius = 0.8f;
        private const float Split = 0.8f;
        private const float Kneel = 1.5f;
        private const float Rise = 1f;
        private const float Rest = 3f;

        private static SurvivorRescue NewRescue()
        {
            return new SurvivorRescue(new Vector2(6f, 26f), Health, HitRadius, Split, Kneel, Rise, Rest);
        }

        private static void Run(SurvivorRescue rescue, float seconds)
        {
            var steps = Mathf.CeilToInt(seconds / 0.05f);
            for (var i = 0; i < steps; i++)
            {
                rescue.Tick(0.05f);
            }
        }

        [Test]
        public void Rescue_New_IsHeldAtFullHealthAndStanding()
        {
            var rescue = NewRescue();
            Assert.AreEqual(SurvivorStage.Held, rescue.Stage);
            Assert.AreEqual(1f, rescue.Health01, 1e-5f);
            Assert.AreEqual(0f, rescue.Kneel, 1e-5f);
            Assert.IsFalse(rescue.Tick(5f), "a held cocoon does not move on by itself");
            Assert.AreEqual(SurvivorStage.Held, rescue.Stage);
        }

        [Test]
        public void Strike_OutOfReach_DoesNotWound()
        {
            var rescue = NewRescue();
            Assert.IsFalse(rescue.Strike(new Vector2(6f, 20f), Vector2.up, 2.6f, 140f, 30f));
            Assert.AreEqual(1f, rescue.Health01, 1e-5f);
        }

        [Test]
        public void Strike_FacingAway_Misses()
        {
            var rescue = NewRescue();
            Assert.IsFalse(rescue.Strike(new Vector2(6f, 24f), Vector2.down, 2.6f, 140f, 30f));
            Assert.AreEqual(1f, rescue.Health01, 1e-5f);
        }

        [Test]
        public void Strike_InArc_WoundsButHolds()
        {
            var rescue = NewRescue();
            Assert.IsTrue(rescue.Strike(new Vector2(6f, 24f), Vector2.up, 2.6f, 140f, 30f));
            Assert.AreEqual(0.7f, rescue.Health01, 1e-4f);
            Assert.AreEqual(SurvivorStage.Held, rescue.Stage);
        }

        [Test]
        public void Strike_DamagePastHealth_SplitsTheCocoon()
        {
            var rescue = NewRescue();
            for (var i = 0; i < 4; i++)
            {
                rescue.Strike(new Vector2(6f, 24f), Vector2.up, 2.6f, 140f, 30f);
            }
            Assert.AreEqual(SurvivorStage.Splitting, rescue.Stage);
            Assert.IsFalse(rescue.Burned, "steel frees him, not fire");
            Assert.IsFalse(rescue.Strike(new Vector2(6f, 24f), Vector2.up, 2.6f, 140f, 30f), "an open cocoon takes no more blows");
        }

        [Test]
        public void Burn_FireTouchesTheCocoon_FreesHimByFire()
        {
            var rescue = NewRescue();
            Assert.IsFalse(rescue.Burn(new Vector2(6f, 21f), 1.5f, 200f), "fire out of reach still burned the cocoon");
            Assert.IsTrue(rescue.Burn(new Vector2(6f, 24.5f), 1.5f, 200f));
            Assert.AreEqual(SurvivorStage.Splitting, rescue.Stage);
            Assert.IsTrue(rescue.Burned);
        }

        [Test]
        public void Release_Held_OpensOnceOnly()
        {
            var rescue = NewRescue();
            Assert.IsTrue(rescue.Release());
            Assert.AreEqual(SurvivorStage.Splitting, rescue.Stage);
            Assert.IsFalse(rescue.Release(), "a freed man was freed twice");
        }

        [Test]
        public void Tick_AfterRelease_KneelsRisesThenWalks()
        {
            var rescue = NewRescue();
            rescue.Release();
            Run(rescue, Split + 0.05f);
            Assert.AreEqual(SurvivorStage.Kneeling, rescue.Stage);
            Run(rescue, Kneel * 0.5f);
            Assert.Greater(rescue.Kneel, 0.95f, "he does not drop to his knees");
            Run(rescue, Kneel * 0.5f + 0.05f);
            Assert.AreEqual(SurvivorStage.Rising, rescue.Stage);
            Run(rescue, Rise * 0.5f);
            Assert.Greater(rescue.Kneel, 0.05f, "he springs up instead of rising");
            Assert.Less(rescue.Kneel, 0.95f, "he does not rise");
            Run(rescue, Rise * 0.5f + 0.05f);
            Assert.AreEqual(SurvivorStage.Walking, rescue.Stage);
            Assert.AreEqual(0f, rescue.Kneel, 1e-5f, "he walks bent");
        }

        [Test]
        public void Arrive_AtCamp_RestsThenLeavesThenGoes()
        {
            var rescue = NewRescue();
            Assert.IsFalse(rescue.Arrive(), "a held man arrived at the camp");
            rescue.Release();
            Run(rescue, Split + Kneel + Rise + 0.3f);
            Assert.AreEqual(SurvivorStage.Walking, rescue.Stage);
            Assert.IsFalse(rescue.Depart(), "he left before reaching the camp");
            Assert.IsTrue(rescue.Arrive());
            Assert.AreEqual(SurvivorStage.Resting, rescue.Stage);
            Run(rescue, Rest + 0.1f);
            Assert.AreEqual(SurvivorStage.Leaving, rescue.Stage);
            Assert.IsTrue(rescue.Depart());
            Assert.AreEqual(SurvivorStage.Gone, rescue.Stage);
        }

        [Test]
        public void InArc_InsideTheRadius_AlwaysHits()
        {
            Assert.IsTrue(SurvivorRescue.InArc(new Vector2(0f, 0.3f), Vector2.down, 2f, 10f, Vector2.zero, 0.5f));
            Assert.IsFalse(SurvivorRescue.InArc(new Vector2(0f, 2f), Vector2.up, 2f, 90f, Vector2.zero, 0.5f));
            Assert.IsTrue(SurvivorRescue.InArc(new Vector2(0f, 2f), Vector2.down, 2f, 90f, Vector2.zero, 0.5f));
        }
    }
}
