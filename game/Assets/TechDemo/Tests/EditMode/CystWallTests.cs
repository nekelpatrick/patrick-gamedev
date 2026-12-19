using System;
using System.Reflection;
using NUnit.Framework;

namespace TechDemo.Tests
{
    public class CystWallTests
    {
        private const float Quiet = 2.5f;
        private const float Pulse = 1.2f;
        private const float Step = 0.05f;

        private static CystWallState NewWall(int hits = 4, int cap = 3)
        {
            return new CystWallState(new CystPulse(Quiet, Pulse), hits, cap, 3f, 6f);
        }

        private static void Run(CystWallState wall, float seconds)
        {
            for (var t = 0f; t < seconds; t += Step)
            {
                wall.Tick(Step);
            }
        }

        private static void RunToPulse(CystWallState wall)
        {
            var guard = 0;
            while (!wall.Pulsing && guard++ < 1000)
            {
                wall.Tick(Step);
            }
        }

        [Test]
        public void Strike_BetweenPulses_GlancesWithoutDamage()
        {
            var wall = NewWall();
            wall.Wake();
            Run(wall, 1f);
            Assert.IsFalse(wall.Pulsing);
            Assert.AreEqual(WallHit.Glanced, wall.Strike());
            Assert.AreEqual(0, wall.Hits);
            Assert.AreEqual(1f, wall.Strength01, 1e-5f);
        }

        [Test]
        public void Strike_DuringPulse_Lands()
        {
            var wall = NewWall();
            wall.Wake();
            RunToPulse(wall);
            Assert.IsTrue(wall.Pulsing);
            Assert.AreEqual(WallHit.Landed, wall.Strike());
            Assert.AreEqual(1, wall.Hits);
            Assert.Less(wall.Strength01, 1f);
        }

        [Test]
        public void Strike_LastPulseHit_BreaksTheWall()
        {
            var wall = NewWall(3);
            wall.Wake();
            RunToPulse(wall);
            Assert.AreEqual(WallHit.Landed, wall.Strike());
            Assert.AreEqual(WallHit.Landed, wall.Strike());
            Assert.AreEqual(WallHit.Broke, wall.Strike());
            Assert.IsTrue(wall.Broken);
            Assert.AreEqual(0f, wall.Strength01, 1e-5f);
            Assert.AreEqual(WallHit.None, wall.Strike());
        }

        [Test]
        public void Strike_BeforeTheWallWakes_DoesNothing()
        {
            var wall = NewWall();
            Run(wall, 10f);
            Assert.AreEqual(WallHit.None, wall.Strike());
            Assert.AreEqual(0, wall.Hits);
        }

        [Test]
        public void Tick_AwakeForTenMinutes_NeverOpensOnItsOwn()
        {
            var wall = NewWall();
            wall.Wake();
            Run(wall, 600f);
            Assert.IsFalse(wall.Broken);
            Assert.AreEqual(1f, wall.Strength01, 1e-5f);
        }

        [Test]
        public void RegionCleanse_TimerPath_IsGone()
        {
            var type = typeof(CystWalls).Assembly.GetType("TechDemo.RegionCleanse");
            Assert.IsNotNull(type);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            Assert.IsNull(type.GetField("_wallAt", flags));
            Assert.IsNull(type.GetField("_wallMinSeconds", flags));
            Assert.IsNull(type.GetField("_wallMaxSeconds", flags));
            Assert.IsNull(type.GetMethod("WallSeconds", flags));
            Assert.IsNotNull(type.GetField("_wallTuning", flags));
        }

        [Test]
        public void Pulse_Rhythm_QuietThenPulseForItsLength()
        {
            var pulse = new CystPulse(Quiet, Pulse);
            var pulsing = 0f;
            var started = 0;
            for (var t = 0f; t < pulse.CycleSeconds * 3f - Step * 0.5f; t += Step)
            {
                if (pulse.Tick(Step))
                {
                    started++;
                }
                if (pulse.Pulsing)
                {
                    pulsing += Step;
                }
            }
            Assert.AreEqual(3, started);
            Assert.AreEqual(Pulse * 3f, pulsing, Step * 3f);
        }

        [Test]
        public void Pulse_Swell_PeaksInsideThePulseAndRestsAtZero()
        {
            var pulse = new CystPulse(Quiet, Pulse);
            var peak = 0f;
            for (var t = 0f; t < Quiet + Pulse * 0.5f; t += Step)
            {
                pulse.Tick(Step);
                peak = Math.Max(peak, pulse.Swell01);
                if (!pulse.Pulsing)
                {
                    Assert.AreEqual(0f, pulse.Swell01, 1e-5f);
                }
            }
            Assert.AreEqual(1f, peak, 1e-3f);
        }

        [Test]
        public void DefenderDue_AtTheCap_SpawnsNoMore()
        {
            var wall = NewWall(4, 2);
            wall.Wake();
            Run(wall, 3.1f);
            Assert.IsTrue(wall.DefenderDue(0));
            Run(wall, 6.1f);
            Assert.IsTrue(wall.DefenderDue(1));
            Run(wall, 6.1f);
            Assert.IsFalse(wall.DefenderDue(2));
            Run(wall, 30f);
            Assert.IsFalse(wall.DefenderDue(2));
            Assert.IsTrue(wall.DefenderDue(1));
        }

        [Test]
        public void DefenderDue_PulseStarts_OwesTwoDefendersAtOnce()
        {
            var wall = new CystWallState(new CystPulse(Quiet, Pulse), 30, 8, 100f, 100f, 2);
            wall.Wake();
            Run(wall, 1f);
            Assert.IsFalse(wall.DefenderDue(0));
            RunToPulse(wall);
            Assert.IsTrue(wall.DefenderDue(0));
            Assert.IsTrue(wall.DefenderDue(1));
            Assert.IsFalse(wall.DefenderDue(2));
        }

        [Test]
        public void DefenderDue_PulseAtTheCap_SpawnsNone()
        {
            var wall = new CystWallState(new CystPulse(Quiet, Pulse), 30, 8, 100f, 100f, 2);
            wall.Wake();
            RunToPulse(wall);
            Assert.IsFalse(wall.DefenderDue(8));
            Assert.IsTrue(wall.DefenderDue(7));
        }

        [Test]
        public void Tuning_Defaults_HoldEightDefendersAndTwoPerPulse()
        {
            var tuning = new CystWallTuning();
            Assert.AreEqual(8, tuning.DefenderCap);
            Assert.AreEqual(2, tuning.PulseDefenders);
            Assert.AreEqual(2, tuning.NewState(0).PulseDefenders);
            Assert.AreEqual(0.06f, tuning.LandHitstop, 1e-5f);
        }

        [Test]
        public void Glance_StrikerBeforeTheCyst_ShovedOneMetreBackAndStaggered()
        {
            var tuning = new CystWallTuning();
            var striker = new Unit { Position = new UnityEngine.Vector2(0f, -1f), Facing = UnityEngine.Vector2.up };
            CystWalls.ApplyGlance(striker, UnityEngine.Vector2.zero, tuning);
            Assert.AreEqual(0f, striker.Knock.x, 1e-5f);
            Assert.Less(striker.Knock.y, 0f);
            var speed = striker.Knock.magnitude;
            Assert.AreEqual(1f, speed * speed / (2f * Roster.GroundFriction), 1e-3f);
            Assert.AreEqual(0.4f, striker.StunTimer, 1e-5f);
        }

        [Test]
        public void Glance_AlreadyStunnedLonger_KeepsTheLongerStun()
        {
            var striker = new Unit { Position = new UnityEngine.Vector2(1f, 0f), StunTimer = 1f };
            CystWalls.ApplyGlance(striker, UnityEngine.Vector2.zero, new CystWallTuning());
            Assert.AreEqual(1f, striker.StunTimer, 1e-5f);
            Assert.Greater(striker.Knock.x, 0f);
        }

        [Test]
        public void Strike_OffBeatSwingThatCutAFoe_LeavesTheCystAlone()
        {
            var wall = NewWall();
            wall.Wake();
            Run(wall, 1f);
            Assert.IsTrue(CystWalls.Skips(wall, true));
            Assert.IsFalse(CystWalls.Skips(wall, false));
        }

        [Test]
        public void Strike_OnBeatSwingThatCutAFoe_StillReachesTheCyst()
        {
            var wall = NewWall();
            wall.Wake();
            RunToPulse(wall);
            Assert.IsFalse(CystWalls.Skips(wall, true));
        }

        [Test]
        public void Tuning_HitsToBreak_FourToSixPulsesOfStriking()
        {
            var tuning = new CystWallTuning();
            Assert.AreEqual(24, tuning.HitsToBreak(0));
            Assert.AreEqual(30, tuning.HitsToBreak(1));
        }

        [Test]
        public void DefenderDue_AfterTheWallBreaks_SpawnsNone()
        {
            var wall = NewWall(1);
            wall.Wake();
            RunToPulse(wall);
            wall.Strike();
            Run(wall, 20f);
            Assert.IsFalse(wall.DefenderDue(0));
        }

        [Test]
        public void Layout_CystsPerWall_OneOrTwoAndBehindTheWallLine()
        {
            for (var w = 0; w < WorldLayout.WallCount; w++)
            {
                var count = CystWallLayout.CystCount(w);
                Assert.That(count, Is.InRange(1, CystWallLayout.MaxCysts));
                for (var c = 0; c < count; c++)
                {
                    Assert.Greater(CystWallLayout.Cyst(w, c).y, WorldLayout.WallZ(w));
                }
            }
        }

        [Test]
        public void Look_RestingCyst_IsTheNearBlackCrimsonOfRuleTwenty()
        {
            Assert.AreEqual(0x1c / 255f, CystWall.RestColor.r, 1e-4f);
            Assert.AreEqual(0x10 / 255f, CystWall.RestColor.g, 1e-4f);
            Assert.AreEqual(0x0e / 255f, CystWall.RestColor.b, 1e-4f);
            Assert.AreEqual(0x4a / 255f, CystWall.VeinColor.r, 1e-4f);
            UnityEngine.Color.RGBToHSV(CystWall.VeinColor, out var veinHue, out _, out _);
            UnityEngine.Color.RGBToHSV(CystWall.GlowColor, out var glowHue, out _, out _);
            Assert.LessOrEqual(veinHue * 360f, 3f);
            Assert.LessOrEqual(glowHue * 360f, 3f);
        }

        [Test]
        public void Look_PulsingCyst_TurnsDarkCrimsonNotTerracotta()
        {
            Assert.AreEqual(CystWall.RestColor, CystWall.BodyTone(0f));
            var pulse = CystWall.BodyTone(1f);
            UnityEngine.Color.RGBToHSV(pulse, out var hue, out _, out var value);
            Assert.LessOrEqual(hue * 360f, 3f, "the pulse body leans orange");
            Assert.LessOrEqual(value, 0x24 / 255f, "the pulse body glows instead of darkening to crimson");
            UnityEngine.Color.RGBToHSV(CystWall.BodyTone(0.5f), out var halfHue, out _, out _);
            UnityEngine.Color.RGBToHSV(CystWall.RestColor, out var restHue, out _, out _);
            Assert.Less(halfHue, restHue, "half a pulse is no redder than rest");
        }
    }
}
