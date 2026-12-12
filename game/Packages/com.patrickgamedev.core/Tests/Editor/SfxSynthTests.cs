using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class SfxSynthTests
    {
        private const int Rate = 8000;

        [Test]
        public void Tone_SecondsAtRate_LengthMatches()
        {
            Assert.AreEqual(2000, SfxSynth.Tone(440f, 440f, 0.25f, 0f, Rate).Length);
        }

        [Test]
        public void Tone_AnySweep_StaysWithinUnitRange()
        {
            foreach (var sample in SfxSynth.Tone(80f, 3000f, 0.2f, 3f, Rate))
            {
                Assert.LessOrEqual(Mathf.Abs(sample), 1f);
            }
        }

        [Test]
        public void Tone_PositiveDecay_FadesOverTime()
        {
            var samples = SfxSynth.Tone(440f, 440f, 0.25f, 20f, Rate);
            var quarter = samples.Length / 4;
            Assert.Greater(Peak(samples, 0, quarter), Peak(samples, quarter * 3, samples.Length) * 4f);
        }

        [Test]
        public void Noise_SameSeed_ReturnsSameSamples()
        {
            CollectionAssert.AreEqual(SfxSynth.Noise(0.05f, 10f, 0.5f, 7, Rate), SfxSynth.Noise(0.05f, 10f, 0.5f, 7, Rate));
        }

        [Test]
        public void Noise_DifferentSeeds_Differ()
        {
            CollectionAssert.AreNotEqual(SfxSynth.Noise(0.05f, 10f, 0.5f, 7, Rate), SfxSynth.Noise(0.05f, 10f, 0.5f, 8, Rate));
        }

        [Test]
        public void Mix_FullScaleInputs_ClampedAndLongestLength()
        {
            var mixed = SfxSynth.Mix(new[] { 1f, 1f, 1f, 1f }, 1f, new[] { 1f, 1f }, 1f);
            Assert.AreEqual(4, mixed.Length);
            CollectionAssert.AreEqual(new[] { 1f, 1f, 1f, 1f }, mixed);
        }

        [Test]
        public void Normalize_QuietSignal_ScalesPeakToTarget()
        {
            CollectionAssert.AreEqual(new[] { 0.5f, -1f }, SfxSynth.Normalize(new[] { 0.25f, -0.5f }, 1f));
        }

        private static float Peak(float[] samples, int from, int to)
        {
            var peak = 0f;
            for (var i = from; i < to; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            return peak;
        }
    }
}
