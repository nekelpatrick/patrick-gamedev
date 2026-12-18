using NUnit.Framework;

namespace TechDemo.Tests
{
    public class WaveRhythmTests
    {
        private const float Step = 0.1f;

        private static WaveRhythm Rhythm()
        {
            var rhythm = new WaveRhythm(3f, 30f, 0.25f);
            rhythm.Reset(8f);
            return rhythm;
        }

        private static WaveRhythm Finale()
        {
            var rhythm = new WaveRhythm(3f, 30f, 0.25f, 0.45f, 1.25f, 0.35f, 18f);
            rhythm.Reset(8f);
            return rhythm;
        }

        private static float Run(WaveRhythm rhythm, int remaining, float limit)
        {
            var time = 0f;
            while (time < limit)
            {
                time += Step;
                if (rhythm.Tick(Step, remaining))
                {
                    return time;
                }
            }
            return -1f;
        }

        [Test]
        public void Tick_Opening_FirstWaveComesAtTheDelay()
        {
            var at = Run(Rhythm(), 0, 20f);
            Assert.AreEqual(8f, at, Step * 1.5f);
        }

        [Test]
        public void Tick_WaveStillStanding_NoNewWave()
        {
            var rhythm = Rhythm();
            Run(rhythm, 0, 20f);
            rhythm.Started(20);
            Assert.AreEqual(-1f, Run(rhythm, 10, 20f));
            Assert.IsTrue(rhythm.Pressing);
        }

        [Test]
        public void Tick_WaveBrokenUnderAQuarter_LullsThenSendsTheNext()
        {
            var rhythm = Rhythm();
            Run(rhythm, 0, 20f);
            rhythm.Started(20);
            rhythm.Tick(Step, 4);
            Assert.IsFalse(rhythm.Pressing);
            Assert.AreEqual(3f, Run(rhythm, 4, 10f), Step * 1.5f);
        }

        [Test]
        public void Tick_WaveNeverBroken_NextComesAfterTheLongestGap()
        {
            var rhythm = Rhythm();
            Run(rhythm, 0, 20f);
            rhythm.Started(20);
            Assert.AreEqual(33f, Run(rhythm, 20, 40f), Step * 2f);
        }

        [Test]
        public void Started_EachWave_CountsUp()
        {
            var rhythm = Rhythm();
            rhythm.Started(10);
            rhythm.Started(18);
            Assert.AreEqual(2, rhythm.Count);
        }

        [Test]
        public void Reset_NewRegion_StartsCountingAgain()
        {
            var rhythm = Rhythm();
            rhythm.Started(10);
            rhythm.Reset(6f);
            Assert.AreEqual(0, rhythm.Count);
            Assert.IsFalse(rhythm.Pressing);
        }

        [Test]
        public void Released_QuarterOrMoreStanding_IsNotReleased()
        {
            Assert.IsFalse(WaveRhythm.Released(5, 20, 0.25f));
            Assert.IsTrue(WaveRhythm.Released(4, 20, 0.25f));
        }

        [Test]
        public void Size_LaterWaves_Grow()
        {
            Assert.AreEqual(16, WaveRhythm.Size(16, 8, 1, 60));
            Assert.AreEqual(32, WaveRhythm.Size(16, 8, 3, 60));
        }

        [Test]
        public void Size_PastTheCap_HoldsAtTheCap()
        {
            Assert.AreEqual(46, WaveRhythm.Size(18, 7, 6, 46), "a wave grew past the cap and buries the mouth under foes");
            Assert.AreEqual(46, WaveRhythm.Size(18, 7, 20, 46));
            Assert.AreEqual(18, WaveRhythm.Size(18, 7, 1, 10), "a cap below the first wave shrank it");
        }

        [Test]
        public void Wound_MouthAboveTheMark_KeepsBuilding()
        {
            var rhythm = Finale();
            rhythm.Wound(0.6f);
            Assert.AreEqual(WaveShape.Build, rhythm.Shape);
            Assert.AreEqual(56, rhythm.Sized(56, 62), "a building wave changed size");
        }

        [Test]
        public void Wound_MouthBelowTheMark_NextWaveIsHeavy()
        {
            var rhythm = Finale();
            rhythm.Wound(0.4f);
            Assert.AreEqual(WaveShape.Heavy, rhythm.Shape);
            Assert.AreEqual(78, rhythm.Sized(62, 62), "the heavy wave is no heavier than the cap");
            Assert.AreEqual(78, rhythm.Sized(40, 62), "a heavy wave below the cap stayed small");
        }

        [Test]
        public void Started_HeavyThenLight_ThenTheFieldGoesQuiet()
        {
            var rhythm = Finale();
            rhythm.Wound(0.4f);
            Run(rhythm, 0, 20f);
            var heavy = rhythm.Sized(62, 62);
            rhythm.Started(heavy);
            Assert.AreEqual(WaveShape.Light, rhythm.Shape);
            rhythm.Tick(Step, 0);
            Assert.AreEqual(3f, Run(rhythm, 0, 10f), Step * 1.5f, "the light wave did not follow the heavy one after the lull");
            var light = rhythm.Sized(62, 62);
            Assert.AreEqual(22, light);
            Assert.Less(light, heavy / 2);
            rhythm.Started(light);
            Assert.IsFalse(rhythm.Quiet, "the field went quiet while the light wave still stood");
            rhythm.Tick(Step, 2);
            Assert.IsTrue(rhythm.Quiet);
            Assert.AreEqual(-1f, Run(rhythm, 0, 17.5f), "a wave broke the quiet before it ran out");
        }

        [Test]
        public void Tick_QuietOutlasted_CallsAHeavyWaveAgain()
        {
            var rhythm = Finale();
            rhythm.Wound(0.4f);
            Run(rhythm, 0, 20f);
            rhythm.Started(rhythm.Sized(62, 62));
            rhythm.Tick(Step, 0);
            Run(rhythm, 0, 10f);
            rhythm.Started(rhythm.Sized(62, 62));
            rhythm.Tick(Step, 0);
            Assert.AreEqual(18f, Run(rhythm, 0, 30f), Step * 2f);
            Assert.AreEqual(WaveShape.Heavy, rhythm.Shape);
        }

        [Test]
        public void Wound_MouthHealsBackOverTheMark_StaysOnTheFinale()
        {
            var rhythm = Finale();
            rhythm.Wound(0.4f);
            rhythm.Wound(0.6f);
            Assert.AreEqual(WaveShape.Heavy, rhythm.Shape);
        }

        [Test]
        public void Reset_NewRegion_BuildsAgain()
        {
            var rhythm = Finale();
            rhythm.Wound(0.2f);
            rhythm.Started(60);
            rhythm.Reset(5f);
            Assert.AreEqual(WaveShape.Build, rhythm.Shape);
            Assert.IsFalse(rhythm.Quiet);
        }

        [Test]
        public void Wound_NoFinale_NeverLeavesTheBuild()
        {
            var rhythm = Rhythm();
            rhythm.Wound(0f);
            Assert.AreEqual(WaveShape.Build, rhythm.Shape);
        }
    }
}
