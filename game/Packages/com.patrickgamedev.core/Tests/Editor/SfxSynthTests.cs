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

        [Test]
        public void Partials_AnyRatios_PeakNormalizedToOne()
        {
            var samples = SfxSynth.Partials(220f, new[] { 0.5f, 1f, 2.4f }, new[] { 0.5f, 1f, 0.4f }, 0.25f, 2f, Rate);
            Assert.AreEqual(2000, samples.Length);
            Assert.AreEqual(1f, Peak(samples, 0, samples.Length), 0.0001f);
        }

        [Test]
        public void Partials_HigherRatio_FadesFaster()
        {
            var low = SfxSynth.Partials(200f, new[] { 1f }, new[] { 1f }, 0.5f, 4f, Rate);
            var high = SfxSynth.Partials(200f, new[] { 4f }, new[] { 1f }, 0.5f, 4f, Rate);
            var tail = low.Length * 3 / 4;
            Assert.Greater(Peak(low, tail, low.Length), Peak(high, tail, high.Length) * 4f);
        }

        [Test]
        public void Partials_RatioAboveNyquist_IsLeftOut()
        {
            var clean = SfxSynth.Partials(500f, new[] { 1f }, new[] { 1f }, 0.1f, 2f, Rate);
            var folded = SfxSynth.Partials(500f, new[] { 1f, 9f }, new[] { 1f, 1f }, 0.1f, 2f, Rate);
            CollectionAssert.AreEqual(clean, folded);
        }

        [Test]
        public void Partials_MismatchedArrays_Throw()
        {
            Assert.Throws<System.ArgumentException>(() => SfxSynth.Partials(220f, new[] { 1f, 2f }, new[] { 1f }, 0.1f, 1f, Rate));
        }

        [Test]
        public void Overlay_SourceAfterOffset_AddsAndExtends()
        {
            var mixed = SfxSynth.Overlay(new[] { 0.1f, 0.1f }, new[] { 0.5f, 0.5f }, 1f / Rate, 1f, Rate);
            Assert.AreEqual(3, mixed.Length);
            Assert.AreEqual(0.1f, mixed[0], 0.0001f);
            Assert.AreEqual(0.6f, mixed[1], 0.0001f);
            Assert.AreEqual(0.5f, mixed[2], 0.0001f);
        }

        [Test]
        public void Overlay_SumAboveFullScale_Clamped()
        {
            CollectionAssert.AreEqual(new[] { 1f }, SfxSynth.Overlay(new[] { 0.9f }, new[] { 0.9f }, 0f, 1f, Rate));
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
