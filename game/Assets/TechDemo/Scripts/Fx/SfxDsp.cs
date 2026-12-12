using System;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal static class SfxDsp
    {
        public const int Rate = 32000;
        private const double Tau = Math.PI * 2.0;
        private static readonly float[] PlateRatios = { 1f, 2.76f, 5.4f, 8.93f, 13.34f };
        private static readonly float[] PlateGains = { 1f, 0.75f, 0.5f, 0.32f, 0.18f };

        public static int Count(float seconds)
        {
            return Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
        }

        public static float[] Tone(float startHz, float endHz, float seconds, float decay)
        {
            return SfxSynth.Tone(startHz, endHz, seconds, decay, Rate);
        }

        public static float[] Noise(float seconds, float decay, float smoothing, int seed)
        {
            return SfxSynth.Noise(seconds, decay, smoothing, seed, Rate);
        }

        public static float[] Plate(float hz, float seconds, float decay)
        {
            return SfxSynth.Partials(Mathf.Min(hz, Rate * 0.45f / 13.34f), PlateRatios, PlateGains, seconds, decay, Rate);
        }

        public static float[] Grit(float seconds, int grains, float minSeconds, float maxSeconds, int seed)
        {
            var grit = Silence(seconds);
            Crackle(grit, grains, 1f, minSeconds, maxSeconds, seed, false);
            return grit;
        }

        public static float[] Finish(float[] samples, float drive, float peak)
        {
            if (drive > 0f)
            {
                Saturate(samples, drive);
            }

            return SfxSynth.Normalize(samples, peak);
        }

        public static void Gain(float[] samples, float gain)
        {
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] *= gain;
            }
        }

        public static float[] Silence(float seconds)
        {
            return new float[Count(seconds)];
        }

        public static float[] Noise(float seconds, int seed)
        {
            var samples = Silence(seconds);
            var random = new SeededRandom(seed);
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = random.Range(-1f, 1f);
            }

            return samples;
        }

        public static void LowPass(float[] samples, float hz)
        {
            var a = Coefficient(hz);
            var y = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                y += a * (samples[i] - y);
                samples[i] = y;
            }
        }

        public static void HighPass(float[] samples, float hz)
        {
            var a = Coefficient(hz);
            var low = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                low += a * (samples[i] - low);
                samples[i] -= low;
            }
        }

        public static float[] Whoosh(float seconds, float lowHz, float highHz, float peak, int seed)
        {
            var samples = Noise(seconds, seed);
            var y = 0f;
            var z = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / samples.Length;
                var bright = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / (peak * 2f)));
                var a = Coefficient(Mathf.Lerp(lowHz, highHz, bright * bright));
                y += a * (samples[i] - y);
                z += a * (y - z);
                samples[i] = z;
            }

            HighPass(samples, lowHz * 0.5f);
            Swell(samples, peak);
            return SfxSynth.Normalize(samples, 1f);
        }

        public static void Shape(float[] samples, float attack, float decayPerSecond)
        {
            var attackSamples = Mathf.Max(1f, attack * Rate);
            var release = Mathf.Max(1f, 0.006f * Rate);
            var decay = Mathf.Exp(-decayPerSecond / Rate);
            var level = 1f;
            for (var i = 0; i < samples.Length; i++)
            {
                if (i >= attackSamples)
                {
                    level *= decay;
                }

                var envelope = Mathf.Min(1f, i / attackSamples) * level * Mathf.Min(1f, (samples.Length - i) / release);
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

        public static void Fade(float[] samples, float attackSeconds, float releaseSeconds)
        {
            var attack = Mathf.Max(1f, attackSeconds * Rate);
            var release = Mathf.Max(1f, releaseSeconds * Rate);
            for (var i = 0; i < samples.Length; i++)
            {
                var a = Mathf.Clamp01(i / attack);
                var r = Mathf.Clamp01((samples.Length - i) / release);
                samples[i] *= a * a * (3f - 2f * a) * r * r * (3f - 2f * r);
            }
        }

        public static void Saturate(float[] samples, float drive)
        {
            var norm = 1f / (float)Math.Tanh(drive);
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = (float)Math.Tanh(samples[i] * drive) * norm;
            }
        }

        public static void Add(float[] target, float[] source, float offsetSeconds, float gain)
        {
            var offset = Mathf.RoundToInt(offsetSeconds * Rate);
            for (var i = 0; i < source.Length; i++)
            {
                var j = i + offset;
                if (j >= 0 && j < target.Length)
                {
                    target[j] += source[i] * gain;
                }
            }
        }

        public static float[] Bell(float baseHz, float[] ratios, float[] gains, float seconds, float decayPerSecond, float detuneHz)
        {
            var samples = Silence(seconds);
            for (var p = 0; p < ratios.Length; p++)
            {
                var hz = baseHz * ratios[p];
                if (hz >= Rate * 0.45f)
                {
                    continue;
                }

                var decay = Math.Exp(-decayPerSecond * ratios[p] / Rate);
                Partial(samples, hz, gains[p] * 0.55, decay);
                Partial(samples, hz + detuneHz * ratios[p], gains[p] * 0.45, decay);
            }

            Shape(samples, 0.002f, 0f);
            return SfxSynth.Normalize(samples, 1f);
        }

        public static float[] Voice(float seconds, float startHz, float peakHz, float endHz, float vibratoHz, float vibratoDepth, float second, float third, float breath, int seed)
        {
            var samples = Silence(seconds);
            var random = new SeededRandom(seed);
            var phase = 0.0;
            var noise = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / samples.Length;
                var time = (float)i / Rate;
                var hz = t < 0.3f ? Mathf.Lerp(startHz, peakHz, Smooth(t / 0.3f)) : Mathf.Lerp(peakHz, endHz, Smooth((t - 0.3f) / 0.7f));
                hz *= 1f + vibratoDepth * Mathf.Sin(2f * Mathf.PI * vibratoHz * time) * Mathf.Clamp01(time / 0.4f);
                phase += Tau * hz / Rate;
                if (phase > Tau)
                {
                    phase -= Tau;
                }

                var p = (float)phase;
                noise = noise * 0.7f + random.Range(-1f, 1f) * 0.3f;
                samples[i] = Mathf.Sin(p) + second * Mathf.Sin(2f * p) + third * Mathf.Sin(3f * p) + noise * breath;
            }

            return samples;
        }

        public static void Crackle(float[] target, int grains, float gain, float minSeconds, float maxSeconds, int seed, bool wrap)
        {
            var random = new SeededRandom(seed);
            for (var g = 0; g < grains; g++)
            {
                var start = random.Range(0, target.Length);
                var length = Mathf.Max(4, Mathf.RoundToInt(random.Range(minSeconds, maxSeconds) * Rate));
                var amplitude = gain * (0.15f + 0.85f * random.Value() * random.Value());
                var decay = Mathf.Exp(-5f / length);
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

                        j -= target.Length;
                    }

                    target[j] += random.Range(-1f, 1f) * level;
                    level *= decay;
                }
            }
        }

        public static float[] Loop(float[] source, float fadeSeconds)
        {
            var fade = Mathf.Clamp(Mathf.RoundToInt(fadeSeconds * Rate), 1, source.Length / 2);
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

        public static void Modulate(float[] samples, float depth, float hz, int seed)
        {
            var random = new SeededRandom(seed);
            var span = Mathf.Max(1, Mathf.RoundToInt(Rate / Mathf.Max(0.01f, hz)));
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

        private static void Partial(float[] samples, float hz, double gain, double decay)
        {
            var step = Tau * hz / Rate;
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

        private static float Coefficient(float hz)
        {
            return 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Max(1f, hz) / Rate);
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
