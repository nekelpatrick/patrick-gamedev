using System;
using System.Threading;
using PatrickGamedev.Core;
using UnityEngine;
using static TechDemo.SfxDsp;

namespace TechDemo
{
    internal sealed class SfxBank
    {
        public const int EventBirdsong = 0;
        public const int EventCreak = 1;
        public const int EventChain = 2;
        public const int EventGroan = 3;
        public const int EventThump = 4;

        private const int KindCount = (int)SfxKind.Horn + 1;
        private const int GloomLoop = 0;
        private const int MouthLoop = 1;
        private const int FireLoopIndex = 2;
        private const int WindLoopIndex = 3;
        private const int GrassLoop = 4;
        private const int DroneLoopIndex = 5;
        private const int LoopCount = 6;
        private const int EventCount = 5;
        private static readonly int[] EventVariants = { 6, 3, 2, 2, 1 };
        private static readonly string[] LoopNames = { "Ambience_Gloom", "Ambience_Mouth", "Ambience_Fire", "Ambience_Wind", "Ambience_Grass", "Ambience_Drone" };
        private static readonly string[] EventNames = { "Ambience_Birdsong", "Ambience_Creak", "Ambience_Chain", "Ambience_Groan", "Ambience_Thump" };
        private static readonly float[] BellRatios = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.5f, 3f, 4.2f };
        private static readonly float[] BellGains = { 0.55f, 1f, 0.65f, 0.3f, 0.75f, 0.22f, 0.28f, 0.15f };
        private static readonly float[] RiseNotes = { 392f, 523.25f, 784f };

        private readonly int[] _kindStart = new int[KindCount];
        private readonly int[] _kindCount = new int[KindCount];
        private readonly int[] _eventStart = new int[EventCount];
        private readonly int _loopStart;
        private readonly int _total;
        private readonly int[] _jobGroup;
        private readonly int[] _jobVariant;
        private readonly string[] _jobNames;
        private readonly float[][] _jobSamples;
        private readonly AudioClip[] _jobClips;
        private int _synthesized;
        private int _created;

        public SfxBank()
        {
            var total = 0;
            for (var k = 0; k < KindCount; k++)
            {
                _kindStart[k] = total;
                _kindCount[k] = VariantCount((SfxKind)k);
                total += _kindCount[k];
            }

            _loopStart = total;
            total += LoopCount;
            for (var e = 0; e < EventCount; e++)
            {
                _eventStart[e] = total;
                total += EventVariants[e];
            }

            _total = total;
            _jobGroup = new int[total];
            _jobVariant = new int[total];
            _jobNames = new string[total];
            _jobSamples = new float[total][];
            _jobClips = new AudioClip[total];
            for (var k = 0; k < KindCount; k++)
            {
                for (var v = 0; v < _kindCount[k]; v++)
                {
                    Job(_kindStart[k] + v, k, v, "Sfx_" + ((SfxKind)k).ToString() + "_" + v);
                }
            }

            for (var l = 0; l < LoopCount; l++)
            {
                Job(_loopStart + l, KindCount + l, 0, LoopNames[l]);
            }

            for (var e = 0; e < EventCount; e++)
            {
                for (var v = 0; v < EventVariants[e]; v++)
                {
                    Job(_eventStart[e] + v, KindCount + LoopCount + e, v, EventNames[e] + "_" + v);
                }
            }
        }

        public bool Ready => _created >= _total;

        public bool Pending => _created < Volatile.Read(ref _synthesized);

        public AudioClip Wind => _jobClips[_loopStart + WindLoopIndex];

        public AudioClip Fire => _jobClips[_loopStart + FireLoopIndex];

        public AudioClip Drone => _jobClips[_loopStart + DroneLoopIndex];

        public AudioClip Gloom => _jobClips[_loopStart + GloomLoop];

        public AudioClip Grass => _jobClips[_loopStart + GrassLoop];

        public AudioClip Mouth => _jobClips[_loopStart + MouthLoop];

        public void Synthesize()
        {
            Synthesize(CancellationToken.None);
        }

        public void Synthesize(CancellationToken token)
        {
            for (var j = 0; j < _total; j++)
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                try
                {
                    _jobSamples[j] = Synth(_jobGroup[j], _jobVariant[j]);
                }
                catch (Exception exception)
                {
                    if (!token.IsCancellationRequested)
                    {
                        Debug.LogException(exception);
                    }
                }

                Volatile.Write(ref _synthesized, j + 1);
            }
        }

        public bool BuildNext(float budgetMilliseconds)
        {
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            var budget = (long)(Mathf.Max(0.5f, budgetMilliseconds) * 0.001f * System.Diagnostics.Stopwatch.Frequency);
            var available = Volatile.Read(ref _synthesized);
            while (_created < available)
            {
                var samples = _jobSamples[_created];
                if (samples != null && samples.Length > 0)
                {
                    _jobClips[_created] = SfxSynth.ToClip(_jobNames[_created], samples, SfxDsp.Rate);
                }

                _jobSamples[_created] = null;
                _created++;
                if (System.Diagnostics.Stopwatch.GetTimestamp() - start > budget)
                {
                    break;
                }
            }

            return _created >= _total;
        }

        public AudioClip Pick(SfxKind kind, SeededRandom random)
        {
            var index = (int)kind;
            if (index < 0 || index >= KindCount)
            {
                return null;
            }

            return PickRange(_kindStart[index], _kindCount[index], random);
        }

        public AudioClip PickEvent(int set, SeededRandom random)
        {
            if (set < 0 || set >= EventCount)
            {
                return null;
            }

            return PickRange(_eventStart[set], EventVariants[set], random);
        }

        public void Release()
        {
            for (var j = 0; j < _jobClips.Length; j++)
            {
                if (_jobClips[j] != null)
                {
                    UnityEngine.Object.Destroy(_jobClips[j]);
                    _jobClips[j] = null;
                }
            }
        }

        private AudioClip PickRange(int start, int count, SeededRandom random)
        {
            if (count <= 0 || start + count > _created)
            {
                return null;
            }

            var pick = _jobClips[start + random.Range(0, count)];
            if (pick != null)
            {
                return pick;
            }

            for (var i = 0; i < count; i++)
            {
                if (_jobClips[start + i] != null)
                {
                    return _jobClips[start + i];
                }
            }

            return null;
        }

        private void Job(int index, int group, int variant, string name)
        {
            _jobGroup[index] = group;
            _jobVariant[index] = variant;
            _jobNames[index] = name;
        }

        private static int VariantCount(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.Swing:
                case SfxKind.HitFlesh:
                case SfxKind.HitMetal:
                case SfxKind.HitRust:
                case SfxKind.Kill:
                    return 3;
                case SfxKind.Step:
                    return 4;
                case SfxKind.Bolt:
                case SfxKind.Dash:
                case SfxKind.Groan:
                case SfxKind.Break:
                case SfxKind.Slag:
                case SfxKind.Hurt:
                case SfxKind.Crumble:
                case SfxKind.Rise:
                    return 2;
                default:
                    return 1;
            }
        }

        private static float[] Synth(int group, int v)
        {
            if (group < KindCount)
            {
                return SynthKind((SfxKind)group, v);
            }

            group -= KindCount;
            if (group < LoopCount)
            {
                switch (group)
                {
                    case GloomLoop:
                        return SfxAmbience.Gloom();
                    case MouthLoop:
                        return SfxAmbience.Mouth();
                    case FireLoopIndex:
                        return FireLoop();
                    case WindLoopIndex:
                        return WindLoop();
                    case GrassLoop:
                        return SfxAmbience.Grass();
                    default:
                        return DroneLoop();
                }
            }

            switch (group - LoopCount)
            {
                case EventBirdsong:
                    return SfxAmbience.Birdsong(v);
                case EventCreak:
                    return SfxAmbience.Creak(v);
                case EventChain:
                    return SfxAmbience.Chain(v);
                case EventGroan:
                    return SfxAmbience.FarGroan(v);
                default:
                    return SfxAmbience.Thump();
            }
        }

        private static float[] SynthKind(SfxKind kind, int v)
        {
            switch (kind)
            {
                case SfxKind.Swing:
                    return Swing(v);
                case SfxKind.HitFlesh:
                    return HitFlesh(v);
                case SfxKind.HitMetal:
                    return HitMetal(v);
                case SfxKind.HitRust:
                    return HitRust(v);
                case SfxKind.Kill:
                    return Kill(v);
                case SfxKind.Bolt:
                    return Bolt(v);
                case SfxKind.Step:
                    return Step(v);
                case SfxKind.Dash:
                    return Dash(v);
                case SfxKind.Howl:
                    return Howl();
                case SfxKind.Bell:
                    return Bell();
                case SfxKind.LevelUp:
                    return LevelUp();
                case SfxKind.Cleanse:
                    return Cleanse();
                case SfxKind.Transform:
                    return WolfTurn();
                case SfxKind.Groan:
                    return Groan(v);
                case SfxKind.Break:
                    return Break(v);
                case SfxKind.Slag:
                    return Slag(v);
                case SfxKind.Hurt:
                    return Hurt(v);
                case SfxKind.Crumble:
                    return SfxAmbience.Crumble(v);
                case SfxKind.Rise:
                    return SfxAmbience.Rise(v);
                case SfxKind.Birds:
                    return SfxAmbience.BirdBurst();
                case SfxKind.Horn:
                    return Horn();
                default:
                    return SfxDsp.Silence(0.05f);
            }
        }

        private static float[] Swing(int v)
        {
            var whoosh = SfxDsp.Whoosh(0.2f + 0.03f * v, 260f + 40f * v, 2400f + 300f * v, 0.42f, 101 + v);
            return SfxSynth.Normalize(whoosh, 0.9f);
        }

        private static float[] HitFlesh(int v)
        {
            var s = SfxDsp.Silence(0.2f);
            var slap = Noise(0.14f, 34f, 0.5f, 211 + v);
            SfxDsp.LowPass(slap, 2200f);
            var crunch = Grit(0.08f, 14, 0.001f, 0.004f, 223 + v);
            SfxDsp.Shape(crunch, 0.001f, 30f);
            SfxDsp.Add(s, Tone(150f - 12f * v, 48f, 0.2f, 18f), 0f, 1f);
            SfxDsp.Add(s, slap, 0f, 0.55f);
            SfxDsp.Add(s, crunch, 0.004f, 0.35f);
            return Finish(s, 2f, 0.95f);
        }

        private static float[] HitMetal(int v)
        {
            var hz = 380f + 70f * v;
            var s = SfxDsp.Silence(0.55f);
            var click = Noise(0.03f, 120f, 0.1f, 307 + v);
            SfxDsp.HighPass(click, 1800f);
            SfxDsp.Add(s, Plate(hz, 0.55f, 7f), 0f, 0.6f);
            SfxDsp.Add(s, Plate(hz * 1.013f, 0.4f, 9f), 0f, 0.35f);
            SfxDsp.Add(s, click, 0f, 0.8f);
            SfxDsp.Add(s, Tone(220f, 120f, 0.08f, 40f), 0f, 0.5f);
            return Finish(s, 1.5f, 0.9f);
        }

        private static float[] HitRust(int v)
        {
            var s = SfxDsp.Silence(0.24f);
            var grit = Grit(0.22f, 70, 0.0015f, 0.006f, 401 + v);
            SfxDsp.HighPass(grit, 500f);
            SfxDsp.Shape(grit, 0.002f, 16f);
            SfxDsp.Add(s, grit, 0f, 1f);
            SfxDsp.Add(s, Tone(130f - 10f * v, 60f, 0.12f, 26f), 0f, 0.7f);
            SfxDsp.Add(s, Plate(900f + 120f * v, 0.12f, 30f), 0.002f, 0.18f);
            return Finish(s, 1.8f, 0.92f);
        }

        private static float[] Kill(int v)
        {
            var s = SfxDsp.Silence(0.5f);
            var crumble = Grit(0.45f, 110, 0.002f, 0.012f, 503 + v);
            SfxDsp.LowPass(crumble, 3500f);
            SfxDsp.HighPass(crumble, 180f);
            SfxDsp.Shape(crumble, 0.004f, 7f);
            SfxDsp.Add(s, crumble, 0f, 1f);
            SfxDsp.Add(s, Tone(110f, 45f, 0.25f, 12f), 0f, 0.6f);
            SfxDsp.Add(s, Plate(1100f + 50f * v, 0.2f, 14f), 0.01f, 0.22f);
            return Finish(s, 1.4f, 0.9f);
        }

        private static float[] Bolt(int v)
        {
            var s = SfxDsp.Silence(0.4f);
            SfxDsp.Add(s, Tone(210f, 80f, 0.09f, 34f), 0f, 0.8f);
            SfxDsp.Add(s, Noise(0.02f, 150f, 0.2f, 601 + v), 0f, 0.6f);
            SfxDsp.Add(s, Tone(196f + 12f * v, 182f + 12f * v, 0.32f, 11f), 0.004f, 0.35f);
            SfxDsp.Add(s, Tone(392f + 24f * v, 366f + 24f * v, 0.25f, 16f), 0.004f, 0.15f);
            SfxDsp.Add(s, SfxDsp.Whoosh(0.16f, 900f, 5000f, 0.35f, 611 + v), 0.03f, 0.45f);
            return Finish(s, 0f, 0.9f);
        }

        private static float[] Step(int v)
        {
            var s = SfxDsp.Silence(0.12f);
            var scuff = Noise(0.1f, 40f, 0.75f, 701 + v);
            SfxDsp.LowPass(scuff, 1400f);
            SfxDsp.Add(s, scuff, 0f, 0.8f);
            SfxDsp.Add(s, Tone(95f + 8f * v, 60f, 0.07f, 40f), 0f, 0.6f);
            SfxDsp.Add(s, Plate(1050f + 40f * v, 0.06f, 50f), 0.01f, 0.08f);
            return Finish(s, 0f, 0.85f);
        }

        private static float[] Dash(int v)
        {
            var s = SfxDsp.Silence(0.38f);
            var rumble = Noise(0.3f, 9f, 0.93f, 811 + v);
            SfxDsp.LowPass(rumble, 220f);
            SfxDsp.Add(s, SfxDsp.Whoosh(0.34f, 180f, 1500f + 200f * v, 0.3f, 801 + v), 0f, 1f);
            SfxDsp.Add(s, SfxSynth.Normalize(rumble, 1f), 0f, 0.5f);
            return Finish(s, 0f, 0.9f);
        }

        private static float[] Howl()
        {
            const float seconds = 2.8f;
            var dry = SfxDsp.Silence(seconds);
            SfxDsp.Add(dry, SfxDsp.Voice(seconds, 290f, 440f, 370f, 5.2f, 0.018f, 0.4f, 0.15f, 0.12f, 901), 0f, 0.7f);
            SfxDsp.Add(dry, SfxDsp.Voice(seconds, 145f, 221f, 184f, 5.2f, 0.022f, 0.6f, 0.3f, 0.2f, 911), 0f, 0.4f);
            SfxDsp.Fade(dry, 0.3f, 1.1f);
            SfxDsp.Saturate(dry, 1.8f);
            SfxDsp.LowPass(dry, 3800f);
            var wet = SfxDsp.Silence(seconds + 1.2f);
            SfxDsp.Add(wet, dry, 0f, 1f);
            SfxDsp.Add(wet, dry, 0.19f, 0.32f);
            SfxDsp.Add(wet, dry, 0.41f, 0.18f);
            SfxDsp.Add(wet, dry, 0.67f, 0.09f);
            SfxDsp.Fade(wet, 0.01f, 0.6f);
            return Finish(wet, 0f, 0.95f);
        }

        private static float[] Bell()
        {
            const float seconds = 6.5f;
            var s = SfxDsp.Silence(seconds);
            var clapper = Noise(0.04f, 90f, 0.3f, 1001);
            SfxDsp.HighPass(clapper, 900f);
            SfxDsp.Add(s, SfxDsp.Bell(98f, BellRatios, BellGains, seconds, 0.42f, 0.35f), 0f, 1f);
            SfxDsp.Add(s, clapper, 0f, 0.35f);
            SfxDsp.Add(s, Plate(820f, 0.25f, 18f), 0f, 0.12f);
            SfxDsp.Fade(s, 0.001f, 1.5f);
            return Finish(s, 0f, 0.95f);
        }

        private static float[] LevelUp()
        {
            var s = SfxDsp.Silence(2.2f);
            for (var i = 0; i < RiseNotes.Length; i++)
            {
                SfxDsp.Add(s, SfxDsp.Bell(RiseNotes[i], BellRatios, BellGains, 1.8f, 2.2f, 0.6f), i * 0.11f, 0.55f);
            }

            var shimmer = Noise(1.4f, 2.5f, 0.2f, 1101);
            SfxDsp.HighPass(shimmer, 4000f);
            SfxDsp.Swell(shimmer, 0.3f);
            SfxDsp.Add(s, shimmer, 0.05f, 0.08f);
            SfxDsp.Fade(s, 0.001f, 0.4f);
            return Finish(s, 0f, 0.9f);
        }

        private static float[] Cleanse()
        {
            const float seconds = 1.8f;
            var s = SfxDsp.Silence(seconds);
            var roar = Noise(seconds, 0f, 0.9f, 1201);
            SfxDsp.LowPass(roar, 900f);
            SfxDsp.HighPass(roar, 60f);
            SfxDsp.Swell(roar, 0.18f);
            var crackle = Grit(seconds, 90, 0.001f, 0.005f, 1211);
            SfxDsp.HighPass(crackle, 1200f);
            SfxDsp.Swell(crackle, 0.25f);
            SfxDsp.Add(s, SfxSynth.Normalize(roar, 1f), 0f, 0.9f);
            SfxDsp.Add(s, crackle, 0f, 0.35f);
            SfxDsp.Add(s, SfxDsp.Bell(196f, BellRatios, BellGains, seconds, 1.4f, 0.4f), 0.02f, 0.5f);
            SfxDsp.Fade(s, 0.005f, 0.5f);
            return Finish(s, 1.3f, 0.92f);
        }

        private static float[] WolfTurn()
        {
            var s = SfxDsp.Silence(2.4f);
            var growl = SfxDsp.Voice(1.5f, 85f, 130f, 105f, 9f, 0.06f, 0.7f, 0.45f, 0.5f, 1301);
            SfxDsp.Saturate(growl, 3f);
            SfxDsp.LowPass(growl, 1800f);
            SfxDsp.Fade(growl, 0.15f, 0.4f);
            var cracks = Grit(1.2f, 9, 0.006f, 0.02f, 1311);
            SfxDsp.HighPass(cracks, 600f);
            var roar = SfxDsp.Voice(1.3f, 180f, 320f, 230f, 6f, 0.03f, 0.55f, 0.35f, 0.35f, 1321);
            SfxDsp.Saturate(roar, 2.5f);
            SfxDsp.LowPass(roar, 3200f);
            SfxDsp.Fade(roar, 0.08f, 0.5f);
            SfxDsp.Add(s, growl, 0f, 0.7f);
            SfxDsp.Add(s, cracks, 0.15f, 0.6f);
            SfxDsp.Add(s, roar, 1f, 0.75f);
            SfxDsp.Add(s, Tone(80f, 40f, 0.4f, 6f), 0.95f, 0.5f);
            SfxDsp.Fade(s, 0.01f, 0.3f);
            return Finish(s, 0f, 0.95f);
        }

        private static float[] Horn()
        {
            const float seconds = 2.4f;
            var voice = SfxDsp.Voice(seconds, 78f, 96f, 84f, 3.1f, 0.006f, 0.85f, 0.6f, 0.1f, 1701);
            SfxDsp.Saturate(voice, 2.6f);
            SfxDsp.LowPass(voice, 1300f);
            SfxDsp.Fade(voice, 0.2f, 0.7f);
            var dry = SfxSynth.Normalize(voice, 1f);
            var s = SfxDsp.Silence(seconds + 0.6f);
            SfxDsp.Add(s, dry, 0f, 0.85f);
            SfxDsp.Add(s, dry, 0.23f, 0.24f);
            SfxDsp.Add(s, dry, 0.5f, 0.11f);
            return Finish(s, 0f, 0.92f);
        }

        private static float[] Groan(int v)
        {
            var seconds = 1.9f + 0.3f * v;
            var s = SfxDsp.Silence(seconds);
            var voice = SfxDsp.Voice(seconds, 56f + 4f * v, 63f + 4f * v, 42f, 2.4f, 0.05f, 0.75f, 0.55f, 0.35f, 1401 + v);
            SfxDsp.Saturate(voice, 2.2f);
            SfxDsp.LowPass(voice, 700f);
            var rumble = Noise(seconds, 0f, 0.97f, 1411 + v);
            SfxDsp.LowPass(rumble, 160f);
            SfxDsp.Add(s, SfxSynth.Normalize(voice, 1f), 0f, 0.8f);
            SfxDsp.Add(s, SfxSynth.Normalize(rumble, 1f), 0f, 0.5f);
            SfxDsp.Fade(s, 0.4f, 0.8f);
            return Finish(s, 0f, 0.9f);
        }

        private static float[] Break(int v)
        {
            var s = SfxDsp.Silence(0.7f);
            var crash = Noise(0.7f, 8f, 0.35f, 1501 + v);
            SfxDsp.HighPass(crash, 250f);
            var grit = Grit(0.5f, 80, 0.002f, 0.01f, 1511 + v);
            SfxDsp.Shape(grit, 0.002f, 6f);
            SfxDsp.Add(s, crash, 0f, 0.6f);
            SfxDsp.Add(s, grit, 0f, 0.6f);
            SfxDsp.Add(s, Tone(90f - 10f * v, 38f, 0.3f, 10f), 0f, 0.9f);
            SfxDsp.Add(s, Plate(520f + 90f * v, 0.4f, 9f), 0.005f, 0.2f);
            return Finish(s, 1.8f, 0.95f);
        }

        private static float[] Slag(int v)
        {
            var s = SfxDsp.Silence(1f);
            var sizzle = Noise(0.9f, 3.5f, 0f, 1601 + v);
            SfxDsp.HighPass(sizzle, 2800f);
            SfxDsp.Swell(sizzle, 0.08f);
            var crackle = Grit(0.9f, 60, 0.001f, 0.004f, 1611 + v);
            SfxDsp.Shape(crackle, 0.002f, 4f);
            SfxDsp.Add(s, Tone(240f - 20f * v, 85f, 0.14f, 22f), 0f, 0.9f);
            SfxDsp.Add(s, sizzle, 0.02f, 0.25f);
            SfxDsp.Add(s, crackle, 0.02f, 0.4f);
            return Finish(s, 1.5f, 0.9f);
        }

        private static float[] Hurt(int v)
        {
            var s = SfxDsp.Silence(0.3f);
            var grunt = SfxDsp.Voice(0.24f, 165f + 15f * v, 205f + 15f * v, 120f, 0f, 0f, 0.6f, 0.4f, 0.45f, 1701 + v);
            SfxDsp.Saturate(grunt, 2.5f);
            SfxDsp.LowPass(grunt, 2400f);
            SfxDsp.Fade(grunt, 0.01f, 0.12f);
            SfxDsp.Add(s, grunt, 0f, 0.7f);
            SfxDsp.Add(s, Tone(140f, 60f, 0.12f, 25f), 0f, 0.6f);
            return Finish(s, 0f, 0.9f);
        }

        private static float[] WindLoop()
        {
            const float seconds = 15.5f;
            var low = SfxDsp.Noise(seconds, 2001);
            SfxDsp.LowPass(low, 380f);
            SfxDsp.LowPass(low, 380f);
            SfxDsp.HighPass(low, 50f);
            SfxSynth.Normalize(low, 1f);
            SfxDsp.Modulate(low, 0.75f, 0.3f, 2011);
            var high = SfxDsp.Noise(seconds, 2021);
            SfxDsp.LowPass(high, 1400f);
            SfxDsp.HighPass(high, 700f);
            SfxDsp.HighPass(high, 700f);
            SfxSynth.Normalize(high, 1f);
            SfxDsp.Modulate(high, 0.9f, 0.45f, 2031);
            var s = SfxDsp.Silence(seconds);
            SfxDsp.Add(s, low, 0f, 1f);
            SfxDsp.Add(s, high, 0f, 0.3f);
            return SfxSynth.Normalize(SfxDsp.Loop(s, 1.5f), 0.85f);
        }

        private static float[] FireLoop()
        {
            const float seconds = 8.5f;
            var bed = SfxDsp.Noise(seconds, 2101);
            SfxDsp.LowPass(bed, 260f);
            SfxDsp.LowPass(bed, 260f);
            SfxDsp.HighPass(bed, 40f);
            SfxSynth.Normalize(bed, 1f);
            SfxDsp.Modulate(bed, 0.45f, 1.6f, 2111);
            var crackle = SfxDsp.Silence(seconds);
            SfxDsp.Crackle(crackle, 260, 1f, 0.0008f, 0.005f, 2121, true);
            SfxDsp.HighPass(crackle, 900f);
            SfxSynth.Normalize(crackle, 1f);
            var pops = SfxDsp.Silence(seconds);
            SfxDsp.Crackle(pops, 24, 1f, 0.004f, 0.012f, 2131, true);
            SfxDsp.LowPass(pops, 2500f);
            SfxSynth.Normalize(pops, 1f);
            var s = SfxDsp.Silence(seconds);
            SfxDsp.Add(s, bed, 0f, 0.6f);
            SfxDsp.Add(s, crackle, 0f, 0.35f);
            SfxDsp.Add(s, pops, 0f, 0.3f);
            return SfxSynth.Normalize(SfxDsp.Loop(s, 0.5f), 0.85f);
        }

        private static float[] DroneLoop()
        {
            const float seconds = 12.8f;
            var rumble = SfxDsp.Noise(seconds, 2201);
            SfxDsp.LowPass(rumble, 120f);
            SfxDsp.LowPass(rumble, 120f);
            SfxSynth.Normalize(rumble, 1f);
            SfxDsp.Modulate(rumble, 0.5f, 0.2f, 2211);
            var s = SfxDsp.Silence(seconds);
            SfxDsp.Add(s, rumble, 0f, 0.7f);
            SfxDsp.Add(s, Tone(41f, 41f, seconds, 0f), 0f, 0.2f);
            SfxDsp.Add(s, Tone(41.6f, 41.6f, seconds, 0f), 0f, 0.14f);
            for (var k = 0; k < 3; k++)
            {
                var clank = Plate(140f + 30f * k, 2.2f, 2.2f);
                SfxDsp.LowPass(clank, 500f);
                SfxDsp.Add(s, clank, 2f + 3.7f * k, 0.18f);
                SfxDsp.Add(s, clank, 2.31f + 3.7f * k, 0.07f);
            }

            return SfxSynth.Normalize(SfxDsp.Loop(s, 0.8f), 0.8f);
        }
    }
}
