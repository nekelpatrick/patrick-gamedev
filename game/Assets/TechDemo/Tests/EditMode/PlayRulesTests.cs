using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class PlayRulesTests
    {
        [Test]
        public void ThreatFill_OverTheWindup_RisesFromEmptyToFull()
        {
            Assert.AreEqual(0f, ThreatArea.Fill(0f, 0.8f), 1e-5f);
            Assert.AreEqual(0.5f, ThreatArea.Fill(0.4f, 0.8f), 1e-5f);
            Assert.AreEqual(1f, ThreatArea.Fill(1.2f, 0.8f), 1e-5f, "the fill runs past the hit");
            Assert.AreEqual(0f, ThreatArea.Fill(-0.1f, 0.8f), 1e-5f);
            Assert.AreEqual(1f, ThreatArea.Fill(0f, 0f), 1e-5f, "an attack with no windup shows an empty mark");
        }

        [Test]
        public void ThreatSlot_PoolFull_KeepsTheBlowsClosestToLanding()
        {
            var fills = new[] { 0.9f, 0.2f, 0.6f };
            Assert.AreEqual(2, ThreatMarks.Slot(fills, 2, 3, 0.1f), "a free slot is used first");
            Assert.AreEqual(1, ThreatMarks.Slot(fills, 3, 3, 0.5f), "a fuller blow replaces the emptiest mark");
            Assert.AreEqual(-1, ThreatMarks.Slot(fills, 3, 3, 0.2f), "a blow no fuller than every mark waits");
        }

        [Test]
        public void ThreatDisc_PointsNearTheEdge_CountTheBodyRadius()
        {
            var disc = ThreatArea.Disc(new Vector2(2f, 3f), 2.9f);
            Assert.IsTrue(disc.Covers(new Vector2(2f, 3f), 0f));
            Assert.IsTrue(disc.Covers(new Vector2(2f + 3.2f, 3f), 0.45f), "a body whose edge is inside reads as safe");
            Assert.IsFalse(disc.Covers(new Vector2(2f + 3.5f, 3f), 0.45f), "a body clear of the ring reads as hit");
            var away = disc.Away(new Vector2(2f, 5f));
            Assert.AreEqual(Vector2.up.x, away.x, 1e-4f);
            Assert.AreEqual(Vector2.up.y, away.y, 1e-4f);
        }

        [Test]
        public void ThreatLane_AlongAndAcross_CoversOnlyTheLungePath()
        {
            var lane = ThreatArea.Lane(Vector2.zero, new Vector2(0f, 2f), 3.8f, 0.7f);
            Assert.IsTrue(lane.Covers(new Vector2(0f, 3.5f), 0f), "the end of the lunge is not covered");
            Assert.IsTrue(lane.Covers(new Vector2(0.9f, 1f), 0.45f), "a body brushing the side is not covered");
            Assert.IsFalse(lane.Covers(new Vector2(1.5f, 1f), 0.45f), "a body beside the lane is covered");
            Assert.IsFalse(lane.Covers(new Vector2(0f, 4.6f), 0.45f), "a body past the lunge is covered");
            Assert.IsFalse(lane.Covers(new Vector2(0f, -1f), 0.45f), "a body behind the hound is covered");
            var away = lane.Away(new Vector2(-0.3f, 1f));
            Assert.Less(away.x, -0.99f, "the way out of the lane does not lead to the near side");
        }

        [Test]
        public void Dodge_InsideTheWindow_CountsOncePerDash()
        {
            var dodge = new DodgeWindow(0.22f, 1.6f);
            Assert.IsFalse(dodge.TryDodge(0f), "a dodge counted before any dash");
            dodge.Open(10f);
            Assert.IsTrue(dodge.IsOpen(10.1f));
            Assert.IsTrue(dodge.TryDodge(10.1f), "a hit inside the window was not a dodge");
            Assert.IsFalse(dodge.TryDodge(10.15f), "one dash paid out twice");
            Assert.AreEqual(1, dodge.Dodges);
            dodge.Open(11f);
            Assert.IsFalse(dodge.TryDodge(11.25f), "a hit after the window counted as a dodge");
            Assert.IsFalse(dodge.IsOpen(11.25f));
            Assert.IsTrue(dodge.TryDodge(11.2f), "a fresh dash could not dodge");
        }

        [Test]
        public void DodgeCounter_AfterADodge_GrantsOneHeavyStrikeBeforeItFades()
        {
            var dodge = new DodgeWindow(0.22f, 1.6f);
            dodge.Open(5f);
            Assert.IsTrue(dodge.TryDodge(5.1f));
            Assert.IsTrue(dodge.CounterReady(6f));
            Assert.IsTrue(dodge.TakeCounter(6f), "the counter was not there to take");
            Assert.IsFalse(dodge.TakeCounter(6.1f), "the counter paid out twice");
            dodge.Open(8f);
            Assert.IsTrue(dodge.TryDodge(8.05f));
            Assert.IsFalse(dodge.TakeCounter(9.8f), "the counter outlived its time");
            dodge.Open(20f);
            dodge.Close();
            Assert.IsFalse(dodge.IsOpen(20.05f), "a fall left the window open");
        }

        [Test]
        public void Pace_KillsAndLevels_KeepTheLongestQuietStretch()
        {
            var pace = new PaceLog();
            pace.Beat(2f);
            pace.Beat(9f);
            pace.Leveled(2, 12f);
            Assert.AreEqual(7f, pace.LongestQuiet, 1e-4f);
            pace.Burned(0, 30f, 3, 2, 0);
            Assert.AreEqual(30f, pace.LastRegionSeconds, 1e-4f);
            Assert.AreEqual(0f, pace.LongestQuiet, 1e-4f, "the quiet stretch did not reset with the region");
            pace.Beat(34f);
            pace.Burned(1, 125f, 6, 5, 2);
            Assert.AreEqual(95f, pace.LastRegionSeconds, 1e-4f);
        }

        [Test]
        public void Pace_FieldCount_SpeaksOncePerSecondAndKeepsThePeakAndTheLullLow()
        {
            var pace = new PaceLog();
            Assert.IsTrue(pace.Field(0, 30, 50, false, 10f));
            Assert.IsFalse(pace.Field(0, 90, 110, false, 10.5f), "the field spoke twice in one second");
            Assert.IsTrue(pace.Field(0, 60, 80, true, 11f));
            pace.Field(0, 25, 45, true, 11.2f);
            pace.Field(0, 40, 60, false, 11.4f);
            Assert.AreEqual(90, pace.FieldPeak);
            Assert.AreEqual(25, pace.LullLow, "a count outside the lull set the low");
            pace.Burned(0, 12f, 3, 8, 0);
            pace.Field(0, 2, 22, true, 12.5f);
            Assert.AreEqual(25, pace.LullLow, "the burn's own kills counted toward the lull");
            pace.Field(1, 12, 30, false, 14f);
            Assert.AreEqual(12, pace.FieldPeak, "the new region kept the last peak");
            Assert.AreEqual(-1, pace.LullLow);
        }

        [Test]
        public void HeraldAim_FirstLob_GoesAtTheCommanderThenAtTheNearest()
        {
            var herald = new Unit { Herald = true, Alive = true };
            var soldier = new Unit { Alive = true };
            var commander = new Unit { Alive = true };
            Assert.AreSame(commander, HordeBrain.AimAt(herald, soldier, commander, false));
            Assert.AreSame(soldier, HordeBrain.AimAt(herald, soldier, commander, true), "the herald aimed at a commander who was down");
            herald.Herald = false;
            Assert.AreSame(soldier, HordeBrain.AimAt(herald, soldier, commander, false), "every lob after the first went at the commander");
            var at = new Vector2(3f, 40f);
            var running = new Vector2(4f, 0f);
            Assert.AreEqual(0f, Vector2.Distance(at, HordeBrain.SlagAim(true, at, running, 0.7f, new Vector2(1f, 0.5f))), 1e-5f, "the herald's first lob led or scattered off the commander");
            Assert.AreEqual(0f, Vector2.Distance(new Vector2(6.8f, 40.5f), HordeBrain.SlagAim(false, at, running, 0.7f, new Vector2(1f, 0.5f))), 1e-4f);
        }
    }
}
