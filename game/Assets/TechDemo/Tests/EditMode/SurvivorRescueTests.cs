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
        public void Release01_HeldOrWalking_IsOff()
        {
            var rescue = NewRescue();
            Assert.AreEqual(-1f, rescue.Release01, 1e-5f, "a held man already plays his release");
            Assert.IsFalse(rescue.Releasing);
            rescue.Release();
            Run(rescue, Split + Kneel + Rise + 0.3f);
            Assert.AreEqual(SurvivorStage.Walking, rescue.Stage);
            Assert.AreEqual(-1f, rescue.Release01, 1e-5f, "a walking man still plays his release");
            Assert.IsFalse(rescue.Releasing);
        }

        [Test]
        public void Release01_AcrossSplitKneelAndRise_RunsOnceFromZeroToOne()
        {
            var rescue = NewRescue();
            rescue.Release();
            Assert.IsTrue(rescue.Releasing);
            Assert.AreEqual(0f, rescue.Release01, 1e-5f);
            Assert.AreEqual(Split + Kneel + Rise, rescue.ReleaseSeconds, 1e-5f);
            var last = 0f;
            var elapsed = 0f;
            for (var i = 0; i < 200 && rescue.Releasing; i++)
            {
                rescue.Tick(0.05f);
                elapsed += 0.05f;
                if (!rescue.Releasing)
                {
                    break;
                }
                Assert.GreaterOrEqual(rescue.Release01, last, "the release runs backwards at " + elapsed + " s");
                Assert.AreEqual(elapsed / rescue.ReleaseSeconds, rescue.Release01, 0.05f, "the release drifts from the clock at " + elapsed + " s");
                last = rescue.Release01;
            }
            Assert.Greater(last, 0.95f, "he leaves the release before its last frames");
            Assert.AreEqual(SurvivorStage.Walking, rescue.Stage);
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

        [Test]
        public void FireTooClose_LanternBurnReachesTheKneelingMan_Blocks()
        {
            Assert.IsTrue(SurvivorRescue.FireTooClose(new Vector2(4f, 0f), 3f, Vector2.zero, 3f));
            Assert.IsFalse(SurvivorRescue.FireTooClose(new Vector2(7f, 0f), 3f, Vector2.zero, 3f));
            Assert.IsFalse(SurvivorRescue.FireTooClose(new Vector2(0.5f, 0f), 0f, Vector2.zero, 0f));
        }

        [Test]
        public void ReleaseDust_BoneGrey_CarriesNoGoldOrEmberHue()
        {
            var tones = new[] { FxPalette.BoneGrey, FxPalette.BoneGreyDark };
            for (var i = 0; i < tones.Length; i++)
            {
                var c = tones[i];
                var chroma = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                Assert.Less(chroma, 0.05f, "release dust " + i + " is tinted, not bone grey");
                Assert.GreaterOrEqual(c.b / c.r, 0.9f, "release dust " + i + " leans to gold");
            }
            Assert.Less(FxPalette.BoneGreyDark.grayscale, FxPalette.BoneGrey.grayscale);
        }

        [Test]
        public void AmbientHush_EmbersInsideEightMetres_FadeOutOverTheFade()
        {
            var center = new Vector3(4f, 0f, 30f);
            Assert.IsTrue(FxAmbient.InHush(center + new Vector3(7.9f, 3f, 0f), center, 8f), "an ember high above the release kept its glow");
            Assert.IsFalse(FxAmbient.InHush(center + new Vector3(0f, 0f, 8.1f), center, 8f), "an ember past eight metres faded");
            var left = 1f;
            for (var i = 0; i < 72; i++)
            {
                left *= FxAmbient.HushKeep(1f / 120f, 0.6f);
            }
            Assert.AreEqual(0.02f, left, 0.002f, "the fade did not reach the floor in its seconds");
            Assert.AreEqual(1f, FxAmbient.HushKeep(0f, 0.6f), 1e-5f, "a frozen frame dimmed the embers");
        }
    }
}
