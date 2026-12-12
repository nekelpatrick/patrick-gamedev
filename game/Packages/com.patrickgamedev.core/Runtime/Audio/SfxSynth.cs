using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class SfxSynth
    {
        public const int DefaultSampleRate = 44100;
        private const float AttackSeconds = 0.002f;
        private const float ReleaseSeconds = 0.005f;

        public static float[] Tone(float startHz, float endHz, float seconds, float decayPerSecond, int sampleRate = DefaultSampleRate)
        {
            var samples = new float[SampleCount(seconds, sampleRate)];
            var phase = 0.0;
            var step = 2.0 * Math.PI / sampleRate;
            for (var i = 0; i < samples.Length; i++)
            {
                phase += step * Mathf.Lerp(startHz, endHz, (float)i / samples.Length);
                samples[i] = (float)Math.Sin(phase) * Envelope(i, samples.Length, decayPerSecond, sampleRate);
            }
            return samples;
        }

        public static float[] Noise(float seconds, float decayPerSecond, float smoothing, int seed, int sampleRate = DefaultSampleRate)
        {
            var samples = new float[SampleCount(seconds, sampleRate)];
            var random = new SeededRandom(seed);
            var keep = Mathf.Clamp01(smoothing);
            var value = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                value = value * keep + random.Range(-1f, 1f) * (1f - keep);
                samples[i] = value * Envelope(i, samples.Length, decayPerSecond, sampleRate);
            }
            return Normalize(samples, 1f);
        }

        public static float[] Mix(float[] a, float gainA, float[] b, float gainB)
        {
            var samples = new float[Mathf.Max(a.Length, b.Length)];
            for (var i = 0; i < samples.Length; i++)
            {
                var value = (i < a.Length ? a[i] * gainA : 0f) + (i < b.Length ? b[i] * gainB : 0f);
                samples[i] = Mathf.Clamp(value, -1f, 1f);
            }
            return samples;
        }

        public static float[] Normalize(float[] samples, float peak)
        {
            var max = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                max = Mathf.Max(max, Mathf.Abs(samples[i]));
            }
            if (max <= 0f)
            {
                return samples;
            }
            var gain = peak / max;
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] *= gain;
            }
            return samples;
        }

        public static AudioClip ToClip(string clipName, float[] samples, int sampleRate = DefaultSampleRate)
        {
            var clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static int SampleCount(float seconds, int sampleRate)
        {
            return Mathf.Max(1, Mathf.RoundToInt(seconds * sampleRate));
        }

        private static float Envelope(int index, int count, float decayPerSecond, int sampleRate)
        {
            var attack = Mathf.Min(1f, index / (AttackSeconds * sampleRate));
            var release = Mathf.Min(1f, (count - index) / (ReleaseSeconds * sampleRate));
            return attack * release * Mathf.Exp(-decayPerSecond * index / sampleRate);
        }
    }
}
