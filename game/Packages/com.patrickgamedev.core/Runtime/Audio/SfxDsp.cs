using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class SfxDsp
    {
        public const int MaxSamples = 1 << 24;

        private const double Tau = Math.PI * 2.0;
        private const float ReleaseSeconds = 0.006f;
        private const float BellAttackSeconds = 0.002f;
        private const float PartialCeiling = 0.45f;
        private const double PrimaryShare = 0.55;
        private const double DetunedShare = 0.45;
        private const float GlidePeak = 0.3f;
        private const float GlideTail = 0.7f;
        private const float VibratoFadeSeconds = 0.4f;
        private const float BreathKeep = 0.7f;
        private const float BreathFeed = 0.3f;
        private const int MinGrainSamples = 4;
        private const float GrainDecay = 5f;
        private const float GrainFloor = 0.15f;
        private const float GrainSpread = 0.85f;
        private const float MinWobbleHz = 0.01f;
        private const float MinDrive = 1e-4f;

        public static int SampleCount(float seconds, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            if (sampleRate <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleRate), "The sample rate must be above zero.");
            }
            var exact = Math.Round((double)(seconds * sampleRate));
            if (exact > MaxSamples)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), "A sound this long needs more than " + MaxSamples + " samples.");
            }
            return exact >= 1.0 ? (int)exact : 1;
        }

        public static float[] Silence(float seconds, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            return new float[SampleCount(seconds, sampleRate)];
        }

        public static float[] Noise(float seconds, int seed, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var samples = Silence(seconds, sampleRate);
            var random = new SeededRandom(seed);
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = random.Range(-1f, 1f);
            }
            return samples;
        }

        public static void LowPass(float[] samples, float hz, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var a = Coefficient(hz, sampleRate);
            var y = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                y += a * (samples[i] - y);
                samples[i] = y;
            }
        }

        public static void HighPass(float[] samples, float hz, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var a = Coefficient(hz, sampleRate);
            var low = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                low += a * (samples[i] - low);
                samples[i] -= low;
            }
        }

        public static float[] Whoosh(float seconds, float lowHz, float highHz, float peak, int seed, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var samples = Noise(seconds, seed, sampleRate);
            var span = peak * 2f;
            var y = 0f;
            var z = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / samples.Length;
                var bright = span > 0f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / span)) : 0f;
                var a = Coefficient(Mathf.Lerp(lowHz, highHz, bright * bright), sampleRate);
                y += a * (samples[i] - y);
                z += a * (y - z);
                samples[i] = z;
            }
            HighPass(samples, lowHz * 0.5f, sampleRate);
            Swell(samples, peak);
            return SfxSynth.Normalize(samples, 1f);
        }

        public static void Shape(float[] samples, float attackSeconds, float decayPerSecond, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var attack = Mathf.Max(1f, attackSeconds * sampleRate);
            var release = Mathf.Max(1f, ReleaseSeconds * sampleRate);
            var decay = Mathf.Exp(-decayPerSecond / sampleRate);
            var level = 1f;
            for (var i = 0; i < samples.Length; i++)
            {
                if (i >= attack)
                {
                    level *= decay;
                }
                var envelope = Mathf.Min(1f, i / attack) * level * Mathf.Min(1f, (samples.Length - i) / release);
                samples[i] *= envelope;
            }
        }

        public static void Swell(float[] samples, float peak)
        {
            var peakIndex = Mathf.Clamp(Mathf.RoundToInt(peak * samples.Length), 1, samples.Length - 1);
            var tail = Mathf.Max(1, samples.Length - peakIndex);
            for (var i = 0; i < samples.Length; i++)
            {
                float envelope;
                if (i < peakIndex)
                {
                    var u = (float)i / peakIndex;
                    envelope = u * u * (3f - 2f * u);
                }
                else
                {
                    var u = (float)(i - peakIndex) / tail;
                    envelope = (1f - u) * (1f - u);
                }
                samples[i] *= envelope;
            }
        }

        public static void Fade(float[] samples, float attackSeconds, float releaseSeconds, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var attack = Mathf.Max(1f, attackSeconds * sampleRate);
            var release = Mathf.Max(1f, releaseSeconds * sampleRate);
            for (var i = 0; i < samples.Length; i++)
            {
                var a = Mathf.Clamp01(i / attack);
                var r = Mathf.Clamp01((samples.Length - i) / release);
                samples[i] *= a * a * (3f - 2f * a) * r * r * (3f - 2f * r);
            }
        }

        public static void Saturate(float[] samples, float drive)
        {
            if (drive < MinDrive)
            {
                return;
            }
            var norm = 1f / (float)Math.Tanh(drive);
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = (float)Math.Tanh(samples[i] * drive) * norm;
            }
        }

        public static void MixInto(float[] target, float[] source, float offsetSeconds, float gain, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var offset = Mathf.RoundToInt(offsetSeconds * sampleRate);
            for (var i = 0; i < source.Length; i++)
            {
                var j = i + offset;
                if (j >= 0 && j < target.Length)
                {
                    target[j] += source[i] * gain;
                }
            }
        }

        public static float[] Bell(float baseHz, float[] ratios, float[] gains, float seconds, float decayPerSecond, float detuneHz, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            if (ratios == null || gains == null || ratios.Length != gains.Length)
            {
                throw new ArgumentException("Bell needs one gain per ratio.", nameof(gains));
            }
            var samples = Silence(seconds, sampleRate);
            var ceiling = sampleRate * PartialCeiling;
            for (var p = 0; p < ratios.Length; p++)
            {
                var hz = baseHz * ratios[p];
                if (hz >= ceiling)
                {
                    continue;
                }
                var decay = Math.Exp(-decayPerSecond * ratios[p] / sampleRate);
                Partial(samples, hz, gains[p] * PrimaryShare, decay, sampleRate);
                Partial(samples, hz + detuneHz * ratios[p], gains[p] * DetunedShare, decay, sampleRate);
            }
            Shape(samples, BellAttackSeconds, 0f, sampleRate);
            return SfxSynth.Normalize(samples, 1f);
        }

        public static float[] Voice(float seconds, float startHz, float peakHz, float endHz, float vibratoHz, float vibratoDepth, float second, float third, float breath, int seed, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var samples = Silence(seconds, sampleRate);
            var random = new SeededRandom(seed);
            var phase = 0.0;
            var noise = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / samples.Length;
                var time = (float)i / sampleRate;
                var hz = t < GlidePeak ? Mathf.Lerp(startHz, peakHz, Smooth(t / GlidePeak)) : Mathf.Lerp(peakHz, endHz, Smooth((t - GlidePeak) / GlideTail));
                hz *= 1f + vibratoDepth * Mathf.Sin(2f * Mathf.PI * vibratoHz * time) * Mathf.Clamp01(time / VibratoFadeSeconds);
                phase += Tau * hz / sampleRate;
                if (phase > Tau)
                {
                    phase -= Tau;
                }
                var p = (float)phase;
                noise = noise * BreathKeep + random.Range(-1f, 1f) * BreathFeed;
                samples[i] = Mathf.Sin(p) + second * Mathf.Sin(2f * p) + third * Mathf.Sin(3f * p) + noise * breath;
            }
            return samples;
        }

        public static void Crackle(float[] target, int grains, float gain, float minSeconds, float maxSeconds, int seed, bool wrap, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            if (target.Length == 0)
            {
                return;
            }
            var random = new SeededRandom(seed);
            for (var g = 0; g < grains; g++)
            {
                var start = random.Range(0, target.Length);
                var length = Mathf.Max(MinGrainSamples, Mathf.RoundToInt(random.Range(minSeconds, maxSeconds) * sampleRate));
                var amplitude = gain * (GrainFloor + GrainSpread * random.Value() * random.Value());
                var decay = Mathf.Exp(-GrainDecay / length);
                var level = amplitude;
                for (var i = 0; i < length; i++)
                {
                    var j = start + i;
                    if (j >= target.Length)
                    {
                        if (!wrap)
                        {
                            break;
                        }
                        j %= target.Length;
                    }
                    target[j] += random.Range(-1f, 1f) * level;
                    level *= decay;
                }
            }
        }

        public static float[] Loop(float[] source, float fadeSeconds, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var half = source.Length / 2;
            if (half < 1)
            {
                return (float[])source.Clone();
            }
            var fade = Mathf.Clamp(Mathf.RoundToInt(fadeSeconds * sampleRate), 1, half);
            var length = source.Length - fade;
            var result = new float[length];
            Array.Copy(source, result, length);
            for (var i = 0; i < fade; i++)
            {
                var t = (float)i / fade;
                result[i] = source[i] * Mathf.Sin(t * Mathf.PI * 0.5f) + source[length + i] * Mathf.Cos(t * Mathf.PI * 0.5f);
            }
            return result;
        }

        public static void Modulate(float[] samples, float depth, float hz, int seed, int sampleRate = SfxSynth.DefaultSampleRate)
        {
            var random = new SeededRandom(seed);
            var span = Mathf.Max(1, Mathf.RoundToInt(sampleRate / Mathf.Max(MinWobbleHz, hz)));
            var from = random.Value();
            var to = random.Value();
            var k = 0;
            for (var i = 0; i < samples.Length; i++)
            {
                if (k >= span)
                {
                    k = 0;
                    from = to;
                    to = random.Value();
                }
                var v = Mathf.Lerp(from, to, Smooth((float)k / span));
                samples[i] *= 1f - depth + depth * v;
                k++;
            }
        }

        private static void Partial(float[] samples, float hz, double gain, double decay, int sampleRate)
        {
            var step = Tau * hz / sampleRate;
            var c = Math.Cos(step);
            var s = Math.Sin(step);
            var x = 0.0;
            var y = 1.0;
            var level = gain;
            for (var i = 0; i < samples.Length; i++)
            {
                var nx = x * c + y * s;
                y = y * c - x * s;
                x = nx;
                samples[i] += (float)(x * level);
                level *= decay;
            }
        }

        private static float Coefficient(float hz, int sampleRate)
        {
            return 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Max(1f, hz) / sampleRate);
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
