using PatrickGamedev.Core;
using UnityEngine;
using static TechDemo.SfxDsp;

namespace TechDemo
{
    internal static class SfxAmbience
    {
        public static float[] Gloom()
        {
            const float seconds = 16f;
            var low = Noise(seconds, 3001);
            LowPass(low, 200f);
            LowPass(low, 200f);
            HighPass(low, 35f);
            SfxSynth.Normalize(low, 1f);
            Modulate(low, 0.6f, 0.22f, 3011);
            var moan = Moan(seconds, 320f, 820f, 0.11f, 3021);
            Modulate(moan, 0.85f, 0.16f, 3031);
            var whistle = Moan(seconds, 900f, 1500f, 0.07f, 3041);
            Modulate(whistle, 0.95f, 0.12f, 3051);
            var s = Silence(seconds);
            Add(s, low, 0f, 1f);
            Add(s, moan, 0f, 0.3f);
            Add(s, whistle, 0f, 0.08f);
            return SfxSynth.Normalize(Loop(s, 1.6f), 0.85f);
        }

        public static float[] Grass()
        {
            const float seconds = 14f;
            var rustle = Noise(seconds, 3101);
            HighPass(rustle, 1600f);
            HighPass(rustle, 1600f);
            LowPass(rustle, 6500f);
            SfxSynth.Normalize(rustle, 1f);
            Modulate(rustle, 0.8f, 0.5f, 3111);
            var leaves = Silence(seconds);
            Crackle(leaves, 520, 1f, 0.0004f, 0.0018f, 3121, true);
            HighPass(leaves, 2400f);
            SfxSynth.Normalize(leaves, 1f);
            Modulate(leaves, 0.9f, 0.5f, 3111);
            var bed = Noise(seconds, 3131);
            LowPass(bed, 320f);
            LowPass(bed, 320f);
            HighPass(bed, 40f);
            SfxSynth.Normalize(bed, 1f);
            Modulate(bed, 0.5f, 0.25f, 3141);
            var s = Silence(seconds);
            Add(s, rustle, 0f, 0.55f);
            Add(s, leaves, 0f, 0.12f);
            Add(s, bed, 0f, 0.45f);
            return SfxSynth.Normalize(Loop(s, 1.2f), 0.8f);
        }

        public static float[] Mouth()
        {
            const float seconds = 9.6f;
            var voice = Voice(seconds, 44f, 50f, 46f, 0.7f, 0.06f, 0.85f, 0.6f, 0.5f, 3201);
            Saturate(voice, 2.6f);
            LowPass(voice, 420f);
            LowPass(voice, 420f);
            SfxSynth.Normalize(voice, 1f);
            Modulate(voice, 0.4f, 0.7f, 3211);
            var rumble = Noise(seconds, 3221);
            LowPass(rumble, 110f);
            LowPass(rumble, 110f);
            SfxSynth.Normalize(rumble, 1f);
            Modulate(rumble, 0.5f, 0.4f, 3231);
            var grind = Silence(seconds);
            Crackle(grind, 160, 1f, 0.004f, 0.02f, 3241, true);
            LowPass(grind, 900f);
            HighPass(grind, 120f);
            SfxSynth.Normalize(grind, 1f);
            Modulate(grind, 0.8f, 0.3f, 3251);
            var s = Silence(seconds);
            Add(s, voice, 0f, 0.7f);
            Add(s, Tone(36f, 36f, seconds, 0f), 0f, 0.22f);
            Add(s, rumble, 0f, 0.55f);
            Add(s, grind, 0f, 0.18f);
            return SfxSynth.Normalize(Loop(s, 1f), 0.85f);
        }

        public static float[] Thump()
        {
            var s = Silence(0.8f);
            var beat = Tone(62f, 30f, 0.5f, 7f);
            var body = Noise(0.3f, 14f, 0.9f, 3301);
            LowPass(body, 180f);
            SfxSynth.Normalize(body, 1f);
            Add(s, beat, 0f, 1f);
            Add(s, body, 0f, 0.5f);
            Add(s, beat, 0.21f, 0.5f);
            Add(s, body, 0.21f, 0.25f);
            Fade(s, 0.004f, 0.25f);
            return Finish(s, 1.6f, 0.9f);
        }

        public static float[] Birdsong(int v)
        {
            var random = new SeededRandom(3401 + v * 37);
            const float seconds = 1.8f;
            var s = Silence(seconds);
            var baseHz = random.Range(2600f, 4300f);
            var t = random.Range(0.02f, 0.1f);
            if (v % 3 == 2)
            {
                var notes = random.Range(7, 12);
                var length = random.Range(0.018f, 0.03f);
                var gap = random.Range(0.012f, 0.025f);
                for (var n = 0; n < notes; n++)
                {
                    var hz = baseHz * (1f + 0.04f * Mathf.Sin(n * 1.7f));
                    Add(s, Chirp(hz * 1.15f, hz * 0.85f, length), t, 0.7f + 0.3f * random.Value());
                    t += length + gap;
                }
            }
            else
            {
                var notes = random.Range(3, 7);
                for (var n = 0; n < notes && t < seconds - 0.25f; n++)
                {
                    var length = random.Range(0.04f, 0.12f);
                    var from = baseHz * random.Range(0.8f, 1.3f);
                    var to = from * random.Range(0.6f, 1.4f);
                    Add(s, Chirp(from, to, length), t, random.Range(0.5f, 1f));
                    t += length + random.Range(0.03f, 0.14f);
                }
            }

            HighPass(s, 1400f);
            LowPass(s, 8000f);
            var wet = Silence(seconds + 0.3f);
            Add(wet, s, 0f, 1f);
            Add(wet, s, 0.09f, 0.14f);
            Add(wet, s, 0.21f, 0.06f);
            return Finish(wet, 0f, 0.8f);
        }

        public static float[] BirdBurst()
        {
            const float seconds = 2.8f;
            var random = new SeededRandom(3501);
            var s = Silence(seconds);
            for (var f = 0; f < 4; f++)
            {
                var wings = Flutter(random.Range(0.7f, 1.3f), random.Range(13f, 19f), 3511 + f);
                Add(s, wings, random.Range(0f, 0.35f), random.Range(0.4f, 0.7f));
            }

            for (var c = 0; c < 16; c++)
            {
                var hz = random.Range(2400f, 4800f);
                var length = random.Range(0.03f, 0.09f);
                Add(s, Chirp(hz, hz * random.Range(0.65f, 1.35f), length), random.Range(0.3f, seconds - 0.3f), random.Range(0.25f, 0.6f));
            }

            Fade(s, 0.01f, 0.6f);
            return Finish(s, 0f, 0.85f);
        }

        public static float[] Creak(int v)
        {
            var random = new SeededRandom(3601 + v * 31);
            var seconds = random.Range(0.9f, 1.5f);
            var s = Silence(seconds + 0.15f);
            var pingA = Plate(random.Range(260f, 420f), 0.05f, 60f);
            var pingB = Plate(random.Range(420f, 640f), 0.04f, 80f);
            var slow = random.Range(30f, 55f);
            var fast = random.Range(80f, 140f);
            var t = 0.02f;
            while (t < seconds)
            {
                var u = t / seconds;
                var swell = Mathf.Sin(u * Mathf.PI);
                Add(s, random.Value() < 0.5f ? pingA : pingB, t, swell * random.Range(0.6f, 1f));
                t += random.Range(0.8f, 1.2f) / Mathf.Lerp(slow, fast, swell);
            }

            LowPass(s, 2800f);
            HighPass(s, 140f);
            return Finish(s, 1.3f, 0.8f);
        }

        public static float[] Chain(int v)
        {
            var random = new SeededRandom(3701 + v * 29);
            const float seconds = 1.9f;
            var s = Silence(seconds);
            var links = new float[3][];
            for (var i = 0; i < links.Length; i++)
            {
                links[i] = Plate(random.Range(700f, 1050f), 0.28f, 20f);
                HighPass(links[i], 700f);
            }

            var t = 0.05f;
            var clusters = 3 + v;
            for (var c = 0; c < clusters && t < seconds - 0.3f; c++)
            {
                var hits = random.Range(3, 7);
                for (var h = 0; h < hits; h++)
                {
                    Add(s, links[random.Range(0, links.Length)], t + random.Range(0f, 0.1f), random.Range(0.3f, 1f));
                }

                t += random.Range(0.25f, 0.45f);
            }

            var rattle = Grit(seconds, 40, 0.002f, 0.008f, 3711 + v);
            LowPass(rattle, 1800f);
            Add(s, rattle, 0f, 0.15f);
            return Finish(s, 0f, 0.75f);
        }

        public static float[] FarGroan(int v)
        {
            var seconds = 2.2f + 0.4f * v;
            var voice = Voice(seconds, 70f + 8f * v, 96f + 6f * v, 55f, 3f, 0.04f, 0.6f, 0.4f, 0.4f, 3801 + v);
            Saturate(voice, 2f);
            LowPass(voice, 380f);
            LowPass(voice, 380f);
            Fade(voice, 0.5f, 0.9f);
            SfxSynth.Normalize(voice, 1f);
            var s = Silence(seconds + 1.2f);
            Add(s, voice, 0f, 1f);
            Add(s, voice, 0.23f, 0.35f);
            Add(s, voice, 0.47f, 0.2f);
            Add(s, voice, 0.81f, 0.1f);
            return Finish(s, 0f, 0.8f);
        }

        public static float[] Crumble(int v)
        {
            var random = new SeededRandom(3901 + v * 41);
            const float seconds = 1.7f;
            var s = Silence(seconds);
            var crack = Noise(0.06f, 70f, 0.05f, 3911 + v);
            HighPass(crack, 1500f);
            Add(s, crack, 0f, 0.9f);
            var iron = Plate(170f + 25f * v, 0.9f, 5f);
            LowPass(iron, 1800f);
            Add(s, iron, 0.005f, 0.45f);
            Add(s, Plate(410f + 40f * v, 0.5f, 9f), 0.01f, 0.25f);
            Add(s, Tone(72f, 32f, 0.5f, 7f), 0f, 0.9f);
            var cracks = Grit(1f, 12, 0.004f, 0.015f, 3921 + v);
            HighPass(cracks, 900f);
            Add(s, cracks, 0.04f, 0.5f);
            var rubble = Grit(1.45f, 170, 0.002f, 0.012f, 3931 + v);
            LowPass(rubble, 3000f);
            HighPass(rubble, 150f);
            Swell(rubble, 0.22f);
            Add(s, rubble, 0.12f, 0.8f);
            for (var k = 0; k < 6; k++)
            {
                var hz = random.Range(260f, 520f);
                Add(s, Tone(hz, hz * 0.6f, 0.05f, 45f), random.Range(0.2f, 1.3f), random.Range(0.2f, 0.45f));
            }

            Fade(s, 0.002f, 0.35f);
            return Finish(s, 1.6f, 0.95f);
        }

        public static float[] Rise(int v)
        {
            var random = new SeededRandom(4001 + v * 43);
            const float seconds = 1.5f;
            var s = Silence(seconds);
            var crackle = Grit(0.6f, 34, 0.001f, 0.004f, 4011 + v);
            HighPass(crackle, 1200f);
            Shape(crackle, 0.002f, 3f);
            Add(s, crackle, 0f, 0.7f);
            for (var k = 0; k < 4; k++)
            {
                Add(s, Plate(random.Range(600f, 1000f), 0.03f, 90f), random.Range(0.02f, 0.5f), random.Range(0.15f, 0.35f));
            }

            var breath = Noise(0.95f, 0f, 0.4f, 4021 + v);
            LowPass(breath, 1400f);
            HighPass(breath, 300f);
            Swell(breath, 0.4f);
            Add(s, breath, 0.35f, 0.45f);
            var rasp = Voice(0.8f, 72f + 6f * v, 88f + 6f * v, 60f, 0f, 0f, 0.6f, 0.5f, 0.8f, 4031 + v);
            Saturate(rasp, 2.2f);
            LowPass(rasp, 900f);
            Fade(rasp, 0.15f, 0.35f);
            SfxSynth.Normalize(rasp, 1f);
            Add(s, rasp, 0.45f, 0.3f);
            Fade(s, 0.002f, 0.3f);
            return Finish(s, 0f, 0.85f);
        }

        private static float[] Chirp(float fromHz, float toHz, float seconds)
        {
            var chirp = SfxSynth.Tone(fromHz, toHz, seconds, 6f, Rate);
            Fade(chirp, seconds * 0.2f, seconds * 0.5f);
            return chirp;
        }

        private static float[] Moan(float seconds, float lowHz, float highHz, float speedHz, int seed)
        {
            var samples = Noise(seconds, seed);
            var random = new SeededRandom(seed + 7);
            var span = Mathf.Max(1, Mathf.RoundToInt(Rate / Mathf.Max(0.01f, speedHz)));
            var from = random.Value();
            var to = random.Value();
            var k = 0;
            var y = 0f;
            var z = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                if (k >= span)
                {
                    k = 0;
                    from = to;
                    to = random.Value();
                }

                var u = (float)k / span;
                var level = Mathf.Lerp(from, to, u * u * (3f - 2f * u));
                var a = 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Lerp(lowHz, highHz, level) / Rate);
                y += a * (samples[i] - y);
                z += a * (y - z);
                samples[i] = z;
                k++;
            }

            HighPass(samples, lowHz * 0.6f);
            return SfxSynth.Normalize(samples, 1f);
        }

        private static float[] Flutter(float seconds, float beatHz, int seed)
        {
            var samples = Noise(seconds, seed);
            HighPass(samples, 300f);
            LowPass(samples, 2600f);
            var random = new SeededRandom(seed + 3);
            var phase = random.Range(0f, 6.28f);
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / Rate;
                var beat = Mathf.Abs(Mathf.Sin(phase + Mathf.PI * beatHz * t));
                var envelope = 1f - Mathf.Clamp01(t / seconds);
                samples[i] *= beat * beat * envelope;
            }

            Fade(samples, 0.02f, 0.2f);
            return SfxSynth.Normalize(samples, 1f);
        }
    }
}
