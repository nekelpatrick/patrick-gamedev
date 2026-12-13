using System;
using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class SfxDspTests
    {
        private const int Rate = 8000;
        private const int GoldenRate = 32000;
        private const float GoldenTolerance = 0.0001f;
        private static readonly float[] BellRatios = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.5f, 3f, 4.2f };
        private static readonly float[] BellGains = { 0.55f, 1f, 0.65f, 0.3f, 0.75f, 0.22f, 0.28f, 0.15f };

        [Test]
        public void SampleCount_SecondsAtRate_RoundsAndNeverBelowOne()
        {
            Assert.AreEqual(2000, SfxDsp.SampleCount(0.25f, Rate));
            Assert.AreEqual(6400, SfxDsp.SampleCount(0.2f, GoldenRate));
            Assert.AreEqual(1, SfxDsp.SampleCount(0f, Rate));
            Assert.AreEqual(1, SfxDsp.SampleCount(-1f, Rate));
        }

        [Test]
        public void Silence_NoRateGiven_UsesSynthDefaultRate()
        {
            Assert.AreEqual(SfxSynth.DefaultSampleRate, SfxDsp.Silence(1f).Length);
        }

        [Test]
        public void Noise_SameSeed_ReturnsSameSamples()
        {
            CollectionAssert.AreEqual(SfxDsp.Noise(0.05f, 7, Rate), SfxDsp.Noise(0.05f, 7, Rate));
            CollectionAssert.AreNotEqual(SfxDsp.Noise(0.05f, 7, Rate), SfxDsp.Noise(0.05f, 8, Rate));
        }

        [Test]
        public void LowPass_ToneFarAboveCutoff_PeakDropsBelowHalf()
        {
            var samples = SfxSynth.Tone(3000f, 3000f, 0.25f, 0f, Rate);
            var before = Peak(samples, samples.Length / 2, samples.Length * 3 / 4);
            SfxDsp.LowPass(samples, 100f, Rate);
            Assert.Less(Peak(samples, samples.Length / 2, samples.Length * 3 / 4), before * 0.5f);
        }

        [Test]
        public void LowPass_UnitImpulseAt32k_MatchesGolden()
        {
            var samples = new float[3];
            samples[0] = 1f;
            SfxDsp.LowPass(samples, 2200f, GoldenRate);
            Assert.AreEqual(0.35077047f, samples[0], 0.000001f);
            Assert.AreEqual(0.22773054f, samples[1], 0.000001f);
        }

        [Test]
        public void HighPass_ConstantSignal_DecaysTowardZero()
        {
            var samples = Constant(2000, 1f);
            SfxDsp.HighPass(samples, 200f, Rate);
            Assert.Greater(samples[0], 0.5f);
            Assert.Less(Mathf.Abs(samples[samples.Length - 1]), 0.001f);
        }

        [Test]
        public void Whoosh_KnownSeedAt32k_MatchesGolden()
        {
            var samples = SfxDsp.Whoosh(0.2f, 260f, 2400f, 0.42f, 101, GoldenRate);
            Assert.AreEqual(6400, samples.Length);
            Assert.AreEqual(-0.032236136f, samples[640], GoldenTolerance);
            Assert.AreEqual(-0.900792f, samples[2688], GoldenTolerance);
            Assert.AreEqual(-0.053806465f, samples[4000], GoldenTolerance);
            Assert.AreEqual(1f, Peak(samples, 0, samples.Length), GoldenTolerance);
        }

        [Test]
        public void Whoosh_ZeroPeak_ReturnsFiniteNormalizedSamples()
        {
            var samples = SfxDsp.Whoosh(0.05f, 200f, 2000f, 0f, 3, Rate);
            foreach (var sample in samples)
            {
                Assert.IsFalse(float.IsNaN(sample) || float.IsInfinity(sample));
            }
            Assert.AreEqual(1f, Peak(samples, 0, samples.Length), 0.0001f);
        }

        [Test]
        public void Shape_Attack_RampsFromSilenceAndClosesAtEnd()
        {
            var samples = Constant(800, 1f);
            SfxDsp.Shape(samples, 0.01f, 0f, Rate);
            Assert.AreEqual(0f, samples[0]);
            Assert.AreEqual(0.5f, samples[40], 0.0001f);
            Assert.AreEqual(1f, samples[400], 0.0001f);
            Assert.Less(samples[samples.Length - 1], 0.05f);
        }

        [Test]
        public void Shape_DecayPerSecond_FallsExponentially()
        {
            var samples = Constant(800, 1f);
            SfxDsp.Shape(samples, 0f, 10f, Rate);
            Assert.AreEqual(Mathf.Exp(-0.5f), samples[400], 0.001f);
        }

        [Test]
        public void Swell_ConstantInput_PeaksAtPeakFraction()
        {
            var samples = Constant(1000, 1f);
            SfxDsp.Swell(samples, 0.3f);
            Assert.AreEqual(0f, samples[0]);
            Assert.AreEqual(0.5f, samples[150], 0.0001f);
            Assert.AreEqual(1f, samples[300], 0.0001f);
            Assert.AreEqual(300, PeakIndex(samples));
        }

        [Test]
        public void Fade_ConstantInput_SilentAtEdgesAndFullInMiddle()
        {
            var samples = Constant(4000, 1f);
            SfxDsp.Fade(samples, 0.05f, 0.1f, Rate);
            Assert.AreEqual(0f, samples[0]);
            Assert.AreEqual(1f, samples[2000], 0.0001f);
            Assert.Less(samples[samples.Length - 1], 0.001f);
        }

        [Test]
        public void Saturate_InputWithinUnitRange_OutputStaysWithinUnitRange()
        {
            var samples = new float[201];
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = i / 100f - 1f;
            }
            SfxDsp.Saturate(samples, 3f);
            foreach (var sample in samples)
            {
                Assert.LessOrEqual(Mathf.Abs(sample), 1f);
            }
            Assert.AreEqual(-1f, samples[0], 0.000001f);
            Assert.AreEqual(1f, samples[200], 0.000001f);
            Assert.Greater(samples[125], 0.25f);
        }

        [Test]
        public void Saturate_DriveAtOrNearZero_LeavesSamplesUnchanged()
        {
            foreach (var drive in new[] { 0f, -2f, float.Epsilon })
            {
                var samples = new[] { 1f, 0.5f, -0.25f, 0f };
                SfxDsp.Saturate(samples, drive);
                CollectionAssert.AreEqual(new[] { 1f, 0.5f, -0.25f, 0f }, samples);
            }
        }

        [Test]
        public void MixInto_SourcePastTargetEnd_AddsInPlaceWithoutClampingOrGrowing()
        {
            var target = new[] { 0.9f, 0.9f, 0.9f };
            SfxDsp.MixInto(target, new[] { 0.5f, 0.5f }, 2f / Rate, 2f, Rate);
            Assert.AreEqual(3, target.Length);
            Assert.AreEqual(0.9f, target[1], 0.000001f);
            Assert.AreEqual(1.9f, target[2], 0.000001f);
        }

        [Test]
        public void MixInto_NegativeOffset_SkipsSamplesBeforeStart()
        {
            var target = new float[2];
            SfxDsp.MixInto(target, new[] { 1f, 2f, 3f }, -1f / Rate, 1f, Rate);
            CollectionAssert.AreEqual(new[] { 2f, 3f }, target);
        }

        [Test]
        public void Bell_PartialAboveCeiling_SkippedWithoutNaN()
        {
            var both = SfxDsp.Bell(1000f, new[] { 1f, 4f }, new[] { 1f, 1f }, 0.1f, 2f, 0.5f, Rate);
            var low = SfxDsp.Bell(1000f, new[] { 1f }, new[] { 1f }, 0.1f, 2f, 0.5f, Rate);
            CollectionAssert.AreEqual(low, both);
            var higherRate = SfxDsp.Bell(1000f, new[] { 1f, 4f }, new[] { 1f, 1f }, 0.1f, 2f, 0.5f, GoldenRate);
            CollectionAssert.AreNotEqual(SfxDsp.Bell(1000f, new[] { 1f }, new[] { 1f }, 0.1f, 2f, 0.5f, GoldenRate), higherRate);
            foreach (var sample in SfxDsp.Bell(5000f, new[] { 1f }, new[] { 1f }, 0.1f, 2f, 0.5f, Rate))
            {
                Assert.AreEqual(0f, sample);
            }
        }

        [Test]
        public void Bell_MismatchedArrays_Throw()
        {
            Assert.Throws<ArgumentException>(() => SfxDsp.Bell(220f, new[] { 1f, 2f }, new[] { 1f }, 0.1f, 1f, 0f, Rate));
        }

        [Test]
        public void Bell_KnownPartialsAt32k_MatchesGolden()
        {
            var samples = SfxDsp.Bell(98f, BellRatios, BellGains, 0.25f, 0.42f, 0.35f, GoldenRate);
            Assert.AreEqual(8000, samples.Length);
            Assert.AreEqual(0.8606434f, samples[64], GoldenTolerance);
            Assert.AreEqual(0.9855044f, samples[2000], GoldenTolerance);
            Assert.AreEqual(0.19582602f, samples[4000], GoldenTolerance);
        }

        [Test]
        public void Voice_KnownSeedAt32k_MatchesGolden()
        {
            var samples = SfxDsp.Voice(0.24f, 165f, 205f, 120f, 0f, 0f, 0.6f, 0.4f, 0.45f, 1701, GoldenRate);
            Assert.AreEqual(7680, samples.Length);
            Assert.AreEqual(1.155369f, samples[10], GoldenTolerance);
            Assert.AreEqual(0.2447147f, samples[1000], GoldenTolerance);
            Assert.AreEqual(0.8122369f, samples[5000], GoldenTolerance);
        }

        [Test]
        public void Crackle_SameSeed_AddsSameSamples()
        {
            var a = Constant(800, 0.25f);
            var b = Constant(800, 0.25f);
            SfxDsp.Crackle(a, 12, 1f, 0.001f, 0.004f, 5, false, Rate);
            SfxDsp.Crackle(b, 12, 1f, 0.001f, 0.004f, 5, false, Rate);
            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreNotEqual(Constant(800, 0.25f), a);
        }

        [Test]
        public void Crackle_GrainLongerThanWrappedTarget_StaysInBounds()
        {
            var target = new float[8];
            Assert.DoesNotThrow(() => SfxDsp.Crackle(target, 3, 1f, 0.01f, 0.01f, 7, true, Rate));
            Assert.DoesNotThrow(() => SfxDsp.Crackle(new float[0], 3, 1f, 0.01f, 0.01f, 7, true, Rate));
            foreach (var sample in target)
            {
                Assert.IsFalse(float.IsNaN(sample));
            }
        }

        [Test]
        public void Crackle_KnownSeedAt32k_MatchesGoldenAfterLoop()
        {
            var samples = SfxDsp.Silence(0.1f, GoldenRate);
            SfxDsp.Crackle(samples, 24, 1f, 0.004f, 0.012f, 2131, true, GoldenRate);
            Assert.AreEqual(0.059919227f, samples[0], GoldenTolerance);
            Assert.AreEqual(0.020372074f, samples[3000], GoldenTolerance);
            var looped = SfxDsp.Loop(samples, 0.02f, GoldenRate);
            Assert.AreEqual(2560, looped.Length);
            Assert.AreEqual(-0.052500468f, looped[320], GoldenTolerance);
        }

        [Test]
        public void Loop_FadeSeconds_LengthShrinksByFadeSamples()
        {
            var source = SfxDsp.Noise(0.125f, 3, Rate);
            var looped = SfxDsp.Loop(source, 0.01f, Rate);
            Assert.AreEqual(920, looped.Length);
            Assert.AreEqual(source[920], looped[0]);
            Assert.AreEqual(source[919], looped[919]);
        }

        [Test]
        public void Loop_FadeLongerThanHalf_ClampsToHalf()
        {
            Assert.AreEqual(500, SfxDsp.Loop(SfxDsp.Noise(0.125f, 3, Rate), 100f, Rate).Length);
        }

        [Test]
        public void Loop_SingleSample_ReturnsCopy()
        {
            var source = new[] { 0.5f };
            var looped = SfxDsp.Loop(source, 0f, Rate);
            CollectionAssert.AreEqual(source, looped);
            Assert.AreNotSame(source, looped);
            Assert.AreEqual(0, SfxDsp.Loop(new float[0], 1f, Rate).Length);
        }

        [Test]
        public void Modulate_AnyDepth_GainStaysBetweenOneMinusDepthAndOne()
        {
            var samples = Constant(4000, 1f);
            SfxDsp.Modulate(samples, 0.6f, 20f, 11, Rate);
            foreach (var sample in samples)
            {
                Assert.GreaterOrEqual(sample, 0.4f - 0.000001f);
                Assert.LessOrEqual(sample, 1f);
            }
        }

        [Test]
        public void Modulate_KnownSeedAt32k_MatchesGolden()
        {
            var samples = Constant(3200, 1f);
            SfxDsp.Modulate(samples, 0.75f, 20f, 2011, GoldenRate);
            Assert.AreEqual(0.679953f, samples[0], GoldenTolerance);
            Assert.AreEqual(0.4991722f, samples[800], GoldenTolerance);
            Assert.AreEqual(0.3183914f, samples[1600], GoldenTolerance);
        }

        [Test]
        public void SampleCount_HoursOfAudio_ThrowsBeforeAllocating()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SfxDsp.SampleCount(30000f, 44100));
            Assert.Throws<ArgumentOutOfRangeException>(() => SfxDsp.SampleCount(float.PositiveInfinity, 44100));
            Assert.Throws<ArgumentOutOfRangeException>(() => SfxSynth.Tone(440f, 440f, 30000f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => SfxSynth.Overlay(new float[1], new float[1], 30000f, 1f));
        }

        [Test]
        public void SampleCount_ZeroOrNegativeRate_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SfxDsp.SampleCount(1f, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SfxDsp.SampleCount(1f, -44100));
        }

        [Test]
        public void SampleCount_AtTheCapOrNaN_StaysInRange()
        {
            Assert.AreEqual(SfxDsp.MaxSamples, SfxDsp.SampleCount(512f, 32768));
            Assert.AreEqual(1, SfxDsp.SampleCount(float.NaN, Rate));
            Assert.AreEqual(1, SfxDsp.SampleCount(float.NegativeInfinity, Rate));
        }

        private static float[] Constant(int length, float value)
        {
            var samples = new float[length];
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = value;
            }
            return samples;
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

        private static int PeakIndex(float[] samples)
        {
            var best = 0;
            for (var i = 1; i < samples.Length; i++)
            {
                if (Mathf.Abs(samples[i]) > Mathf.Abs(samples[best]))
                {
                    best = i;
                }
            }
            return best;
        }
    }
}
