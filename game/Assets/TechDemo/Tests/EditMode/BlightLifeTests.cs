using NUnit.Framework;

namespace TechDemo.Tests
{
    public sealed class BlightLifeTests
    {
        private const int Samples = 2000;

        [Test]
        public void Heartbeat_OnePeriod_HasTwoBeatsWithTheSecondWeaker()
        {
            var peaks = 0;
            var first = 0f;
            var second = 0f;
            var previous = BlightLife.Heartbeat(0f);
            var current = BlightLife.Heartbeat(1f / Samples);
            for (var i = 2; i <= Samples; i++)
            {
                var next = BlightLife.Heartbeat((float)i / Samples);
                if (current > previous && current >= next && current > 0.3f)
                {
                    peaks++;
                    if (peaks == 1)
                    {
                        first = current;
                    }
                    else if (peaks == 2)
                    {
                        second = current;
                    }
                }
                previous = current;
                current = next;
            }
            Assert.AreEqual(2, peaks, "a heartbeat is a lub and a dub");
            Assert.Greater(first, second, "the dub follows weaker than the lub");
            Assert.Greater(second, 0.4f, "the dub still reads");
        }

        [Test]
        public void Heartbeat_BetweenBeats_RestsNearZero()
        {
            Assert.Less(BlightLife.Heartbeat(0.6f), 0.02f);
            Assert.Less(BlightLife.Heartbeat(0.9f), 0.02f);
            Assert.Less(BlightLife.Heartbeat(0f), 0.02f);
        }

        [Test]
        public void Heartbeat_AcrossThePeriodWrap_HasNoJump()
        {
            Assert.AreEqual(BlightLife.Heartbeat(0.9999f), BlightLife.Heartbeat(0f), 0.01f);
        }

        [Test]
        public void Wave_FartherFromTheMouth_ArrivesLater()
        {
            var distance = 6f;
            var delay = distance / BlightLife.BeatWavelength * BlightLife.BeatPeriod;
            for (var i = 0; i < 20; i++)
            {
                var time = 3f + i * 0.083f;
                Assert.AreEqual(BlightLife.Wave(time, 0f), BlightLife.Wave(time + delay, distance), 1e-3f);
            }
        }

        [Test]
        public void Wave_OnePeriodLater_Repeats()
        {
            for (var i = 0; i < 20; i++)
            {
                var time = 1f + i * 0.13f;
                Assert.AreEqual(BlightLife.Wave(time, 4f), BlightLife.Wave(time + BlightLife.BeatPeriod, 4f), 1e-3f);
            }
        }

        [Test]
        public void Breath_AnyPlaceAndTime_StaysWithinUnitSwing()
        {
            for (var i = 0; i < 200; i++)
            {
                var value = BlightLife.Breath(i * 0.37f, i * 1.3f - 40f, 60f - i * 0.9f);
                Assert.LessOrEqual(value, 1f);
                Assert.GreaterOrEqual(value, -1f);
            }
        }

        [Test]
        public void Breath_NeighbouringMasses_AreOutOfPhase()
        {
            Assert.Greater(System.Math.Abs(BlightLife.Breath(2f, 0f, 0f) - BlightLife.Breath(2f, 5f, 3f)), 0.05f);
        }

        [Test]
        public void Reach_TargetBeyondRange_StaysStill()
        {
            Assert.AreEqual(0f, BlightLife.Reach(4.5f, 4f, 1f));
            Assert.AreEqual(0f, BlightLife.Reach(4f, 4f, 1f));
        }

        [Test]
        public void Reach_TargetInsideRange_NeverCrossesTheGap()
        {
            for (var i = 1; i < 40; i++)
            {
                var distance = i * 0.1f;
                var reach = BlightLife.Reach(distance, 4f, 3f);
                Assert.LessOrEqual(reach, distance * BlightLife.ReachShare + 1e-5f);
                Assert.GreaterOrEqual(reach, 0f);
            }
        }

        [Test]
        public void Reach_CloserTarget_PullsHarderUpToTheCap()
        {
            Assert.Greater(BlightLife.Reach(2f, 4f, 0.8f), BlightLife.Reach(3.5f, 4f, 0.8f));
            Assert.LessOrEqual(BlightLife.Reach(2f, 4f, 0.8f), 0.8f);
        }

        [Test]
        public void Recoil_AtImpact_SnapsShutWithinSnapTime()
        {
            Assert.AreEqual(0f, BlightLife.Recoil(-0.1f));
            Assert.AreEqual(0f, BlightLife.Recoil(0f));
            Assert.AreEqual(1f, BlightLife.Recoil(BlightLife.SnapSeconds), 1e-4f);
            Assert.Less(BlightLife.SnapSeconds, 0.15f, "a flinch is sharp");
        }

        [Test]
        public void Recoil_AfterRecovery_ReturnsToRest()
        {
            Assert.AreEqual(0f, BlightLife.Recoil(BlightLife.SnapSeconds + BlightLife.RecoverSeconds));
            Assert.AreEqual(0f, BlightLife.Recoil(10f));
        }

        [Test]
        public void Recoil_DuringRecovery_EasesBackMonotonically()
        {
            var previous = BlightLife.Recoil(BlightLife.SnapSeconds);
            for (var i = 1; i <= 50; i++)
            {
                var value = BlightLife.Recoil(BlightLife.SnapSeconds + BlightLife.RecoverSeconds * i / 50f);
                Assert.LessOrEqual(value, previous);
                previous = value;
            }
        }

        [Test]
        public void Flash_AfterBurn_StartsBrightAndFadesWithinASecond()
        {
            Assert.AreEqual(1f, BlightLife.Flash(0f), 1e-5f);
            Assert.Less(BlightLife.Flash(1f), 0.01f);
            Assert.AreEqual(0f, BlightLife.Flash(-1f));
            Assert.Greater(BlightLife.Flash(0.1f), BlightLife.Flash(0.3f));
        }
    }
}
