using System;
using System.Collections;
using System.Threading.Tasks;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class DemoAudio : MonoBehaviour
    {
        internal const int KindCount = (int)SfxKind.Horn + 1;
        private const int MouthCount = WorldLayout.RegionCount;
        internal static readonly int[] KindVoices = { 4, 6, 5, 6, 6, 4, 3, 2, 1, 2, 1, 2, 1, 3, 3, 4, 2, 3, 3, 2, 1 };
        internal static readonly float[] KindJitter = { 0.08f, 0.1f, 0.05f, 0.1f, 0.04f, 0.08f, 0.1f, 0.05f, 0f, 0f, 0f, 0.02f, 0f, 0.08f, 0.08f, 0.1f, 0.06f, 0.06f, 0.08f, 0.03f, 0.02f };
        internal static readonly bool[] KindGlobal = { false, false, false, false, false, false, false, false, true, true, true, false, true, false, false, false, false, false, false, true, true };

        [SerializeField] private float _masterVolume = 0.85f;
        [SerializeField] private int _voiceCount = 22;
        [SerializeField] private int _globalVoices = 6;
        [SerializeField] private int _ambienceVoices = 4;
        [SerializeField] private float _minGap = 0.015f;
        [SerializeField] private float _panWidth = 0.8f;
        [SerializeField] private float _offscreenFade = 0.7f;
        [SerializeField] private float _farFade = 0.2f;
        [SerializeField] private float _killLadderWindow = 0.45f;
        [SerializeField] private int _killLadderSteps = 7;
        [SerializeField] private float _dayWind = 0.08f;
        [SerializeField] private float _nightWind = 0.3f;
        [SerializeField] private float _nightWindPitch = 0.85f;
        [SerializeField] private float _dayFire = 0.12f;
        [SerializeField] private float _nightFire = 0.22f;
        [SerializeField] private float _nightDrone = 0.22f;
        [SerializeField] private float _ambienceBlendSeconds = 3f;
        [SerializeField] private float _gloomBed = 0.32f;
        [SerializeField] private float _grassBed = 0.2f;
        [SerializeField] private float _daylightBlendSeconds = 5f;
        [SerializeField] private float _localShare = 0.65f;
        [SerializeField] private float _localBand = 6f;
        [SerializeField] private float _cleanBlendSeconds = 2f;
        [SerializeField] private float _campFireReach = 14f;
        [SerializeField] private float _beaconFireReach = 9f;
        [SerializeField] private float _mouthVolume = 0.5f;
        [SerializeField] private float _mouthReach = 14f;
        [SerializeField] private float _greatMouthReach = 21f;
        [SerializeField] private float _mouthFloor = 0.3f;
        [SerializeField] private float _mouthFadeSeconds = 1.5f;
        [SerializeField] private float _thumpVolume = 0.45f;
        [SerializeField] private float _thumpThreshold = 0.08f;
        [SerializeField] private float _birdVolume = 0.3f;
        [SerializeField] private float _birdGapMin = 1.2f;
        [SerializeField] private float _birdGapMax = 4.5f;
        [SerializeField] private float _gloomEventVolume = 0.35f;
        [SerializeField] private float _gloomGapMin = 3f;
        [SerializeField] private float _gloomGapMax = 8f;
        [SerializeField] private float _birdsDelay = 1.2f;
        [SerializeField] private float _birdsGuard = 2.5f;
        [SerializeField] private float _fadeInSeconds = 2f;
        [SerializeField] private float _buildBudgetMs = 3f;
        [SerializeField] private int _seed = 4242;
        [SerializeField] private float[] _kindVolume = { 0.5f, 0.75f, 0.55f, 0.6f, 0.6f, 0.55f, 0.2f, 0.55f, 0.95f, 0.9f, 0.8f, 0.85f, 0.95f, 0.6f, 0.7f, 0.55f, 0.7f, 0.85f, 0.6f, 0.7f, 0.8f };

        private readonly float[] _lastPlayed = new float[KindCount];
        private readonly float[] _mouthAlive = new float[MouthCount];
        private DemoContext _context;
        private Camera _camera;
        private SfxBank _bank;
        private Task _synthesis;
        private SfxPlayer _global;
        private AudioSource[] _voices;
        private float[] _voiceStart;
        private float[] _voiceEnd;
        private int[] _voiceKind;
        private AudioSource[] _ambience;
        private AudioSource[] _mouths;
        private AudioSource _wind;
        private AudioSource _fire;
        private AudioSource _drone;
        private AudioSource _gloom;
        private AudioSource _grass;
        private SeededRandom _random;
        private PitchLadder _killLadder;
        private float _night;
        private float _nightTarget;
        private float _day;
        private float _dayTarget;
        private float _clean;
        private float _fadeIn;
        private float _nextBird;
        private float _nextGloom;
        private float _birdsAt = -1f;
        private float _lastBirds = float.NegativeInfinity;
        private int _nextAmbience;
        private int _lastBeat = int.MinValue;
        private bool _nightSet;
        private bool _primed;
        private bool _ready;
        private bool _built;

        public void Build(DemoContext context)
        {
            if (_built)
            {
                return;
            }

            _context = context;
            _camera = context != null && context.CameraRig != null ? context.CameraRig.Camera : null;
            _random = new SeededRandom(_seed);
            _killLadder = new PitchLadder(_killLadderWindow, _killLadderSteps);
            _bank = new SfxBank();
            _global = SfxPlayer.Create(transform, Mathf.Max(1, _globalVoices));
            _global.Volume = 1f;
            _voices = Sources("Voices", Mathf.Max(4, _voiceCount), 160);
            _ambience = Sources("Ambience Voices", Mathf.Max(1, _ambienceVoices), 200);
            _voiceStart = new float[_voices.Length];
            _voiceEnd = new float[_voices.Length];
            _voiceKind = new int[_voices.Length];
            for (var i = 0; i < _voices.Length; i++)
            {
                _voiceKind[i] = -1;
            }

            for (var i = 0; i < KindCount; i++)
            {
                _lastPlayed[i] = float.NegativeInfinity;
            }

            for (var i = 0; i < MouthCount; i++)
            {
                _mouthAlive[i] = 1f;
            }

            _night = 0f;
            _nightTarget = 0f;
            _built = true;
            try
            {
                var bank = _bank;
                var token = destroyCancellationToken;
                _synthesis = Task.Run(() => bank.Synthesize(token));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                _synthesis = null;
                _bank.Synthesize();
            }

            StartCoroutine(Prepare());
        }

        public void Play(SfxKind kind, Vector3 position, float volume)
        {
            if (!_built || _bank == null)
            {
                return;
            }

            var index = (int)kind;
            if (index < 0 || index >= KindCount)
            {
                return;
            }

            var now = Time.unscaledTime;
            if (now - _lastPlayed[index] < _minGap)
            {
                return;
            }

            if (kind == SfxKind.Birds && now - _lastBirds < _birdsGuard)
            {
                return;
            }

            var clip = _bank.Pick(kind, _random);
            if (clip == null)
            {
                return;
            }

            _lastPlayed[index] = now;
            if (kind == SfxKind.Birds)
            {
                _lastBirds = now;
            }

            var gain = Mathf.Clamp(volume, 0f, 2f) * KindVolume(index) * _masterVolume;
            var jitter = KindJitter[index];
            var pitch = 1f + _random.Range(-jitter, jitter);
            if (kind == SfxKind.Kill)
            {
                pitch *= _killLadder.Next(now);
            }

            if (KindGlobal[index])
            {
                _global.Play(clip, gain, pitch);
                return;
            }

            Locate(position, out var pan, out var attenuation);
            gain *= attenuation;
            if (gain < 0.01f)
            {
                return;
            }

            var voice = Claim(index, now);
            var source = _voices[voice];
            source.clip = clip;
            source.volume = gain;
            source.pitch = pitch;
            source.panStereo = pan;
            source.Play();
            _voiceKind[voice] = index;
            _voiceStart[voice] = now;
            _voiceEnd[voice] = now + clip.length / Mathf.Max(0.05f, pitch);
        }

        public void SetNight(float t)
        {
            _nightTarget = Mathf.Clamp01(t);
            _nightSet = true;
        }

        public void SetDaylight(float t)
        {
            var target = Mathf.Clamp01(t);
            if (_built && target > _dayTarget + 0.01f)
            {
                var now = Time.unscaledTime;
                _birdsAt = now + _birdsDelay;
                _nextBird = Mathf.Min(_nextBird, now + _birdsDelay + 2.5f);
            }

            _dayTarget = target;
        }

        private void Update()
        {
            if (!_built)
            {
                return;
            }

            if (!_nightSet && _context != null && _context.Game != null)
            {
                _nightTarget = _context.Game.IsNight ? 1f : 0f;
            }

            var unscaled = Time.unscaledDeltaTime;
            if (!_primed)
            {
                _primed = true;
                _night = _nightTarget;
                _day = _dayTarget;
                _clean = Mathf.Lerp(_day, LocalClean(Focus().z), _localShare);
            }

            _night = Mathf.MoveTowards(_night, _nightTarget, unscaled / Mathf.Max(0.05f, _ambienceBlendSeconds));
            _day = Mathf.MoveTowards(_day, _dayTarget, unscaled / Mathf.Max(0.05f, _daylightBlendSeconds));
            if (!_ready)
            {
                return;
            }

            var focus = Focus();
            var clean = Mathf.Clamp01(Mathf.Lerp(_day, LocalClean(focus.z), _localShare));
            _clean = Mathf.MoveTowards(_clean, clean, unscaled / Mathf.Max(0.05f, _cleanBlendSeconds));
            _fadeIn = Mathf.MoveTowards(_fadeIn, 1f, unscaled / Mathf.Max(0.05f, _fadeInSeconds));
            var master = _masterVolume * _fadeIn;
            Beds(focus, master);
            Mouths(focus, master, unscaled);
            Events(focus, master);
        }

        private void OnDestroy()
        {
            if (_voices != null)
            {
                for (var i = 0; i < _voices.Length; i++)
                {
                    if (_voices[i] != null)
                    {
                        _voices[i].Stop();
                        _voices[i].clip = null;
                    }
                }
            }

            if (_bank != null)
            {
                _bank.Release();
                _bank = null;
            }

            _ready = false;
            _built = false;
        }

        private IEnumerator Prepare()
        {
            var bank = _bank;
            while (bank != null && !bank.BuildNext(_buildBudgetMs))
            {
                if ((_synthesis == null || _synthesis.IsCompleted) && !bank.Pending)
                {
                    if (_synthesis != null && _synthesis.IsFaulted)
                    {
                        Debug.LogException(_synthesis.Exception, this);
                    }

                    break;
                }

                yield return null;
            }

            if (bank == null || bank != _bank)
            {
                yield break;
            }

            _wind = Loop("Wind", bank.Wind, 1f);
            _fire = Loop("Fire", bank.Fire, 1f);
            _drone = Loop("Drone", bank.Drone, 1f);
            _gloom = Loop("Gloom", bank.Gloom, 1f);
            _grass = Loop("Grass", bank.Grass, 1f);
            _mouths = new AudioSource[MouthCount];
            for (var i = 0; i < MouthCount; i++)
            {
                _mouths[i] = Loop("Mouth", bank.Mouth, i == MouthCount - 1 ? 0.82f : 1f + 0.06f * i);
            }

            var now = Time.unscaledTime;
            _nextBird = now + _random.Range(_birdGapMin, _birdGapMax);
            _nextGloom = now + _random.Range(1f, _gloomGapMin);
            _fadeIn = 0f;
            _ready = true;
        }

        private AudioSource[] Sources(string name, int count, int priority)
        {
            var host = new GameObject(name);
            host.transform.SetParent(transform, false);
            var sources = new AudioSource[count];
            for (var i = 0; i < count; i++)
            {
                var source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                source.priority = priority;
                sources[i] = source;
            }

            return sources;
        }

        private AudioSource Loop(string name, AudioClip clip, float pitch)
        {
            if (clip == null)
            {
                return null;
            }

            var host = new GameObject(name);
            host.transform.SetParent(transform, false);
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = 0;
            source.clip = clip;
            source.volume = 0f;
            source.pitch = pitch;
            source.timeSamples = _random.Range(0, clip.samples);
            source.Play();
            return source;
        }

        private void Beds(Vector3 focus, float master)
        {
            var clean = _clean;
            var night = _night;
            if (_gloom != null)
            {
                _gloom.volume = _gloomBed * (1f - clean) * (1f - 0.35f * night) * master;
            }

            if (_grass != null)
            {
                _grass.volume = _grassBed * clean * (1f - 0.6f * night) * master;
            }

            if (_wind != null)
            {
                _wind.volume = Mathf.Lerp(_dayWind, _nightWind, night) * master;
                _wind.pitch = Mathf.Lerp(1f, _nightWindPitch, night);
            }

            if (_fire != null)
            {
                _fire.volume = Mathf.Lerp(_dayFire, _nightFire, night) * FireNear(focus) * master;
            }

            if (_drone != null)
            {
                _drone.volume = _nightDrone * night * master;
            }
        }

        private void Mouths(Vector3 focus, float master, float unscaled)
        {
            if (_mouths == null)
            {
                return;
            }

            var beat = WorldLayout.Pulse(Time.time, 0f);
            beat *= beat;
            beat *= beat;
            var level = _mouthFloor + (1f - _mouthFloor) * beat;
            var arena = _context != null ? _context.Arena : null;
            var strongest = 0f;
            var strongestPan = 0f;
            for (var i = 0; i < MouthCount; i++)
            {
                var open = arena != null ? (arena.IsMouthOpen(i) ? 1f : 0f) : 1f - CleanOf(i);
                _mouthAlive[i] = Mathf.MoveTowards(_mouthAlive[i], open, unscaled / Mathf.Max(0.05f, _mouthFadeSeconds));
                var source = _mouths[i];
                if (source == null)
                {
                    continue;
                }

                var mouth = WorldLayout.MouthPosition(i);
                var near = Near(focus, mouth, i == MouthCount - 1 ? _greatMouthReach : _mouthReach) * _mouthAlive[i];
                Locate(mouth, out var pan, out _);
                source.volume = _mouthVolume * near * level * master;
                source.panStereo = pan;
                if (near > strongest)
                {
                    strongest = near;
                    strongestPan = pan;
                }
            }

            var index = Mathf.FloorToInt(Time.time / WorldLayout.PulsePeriod - 0.25f);
            if (index == _lastBeat)
            {
                return;
            }

            var first = _lastBeat == int.MinValue;
            _lastBeat = index;
            if (!first && strongest > _thumpThreshold)
            {
                PlayAmbience(_bank.PickEvent(SfxBank.EventThump, _random), _thumpVolume * strongest * master, strongestPan, 1f + _random.Range(-0.03f, 0.03f));
            }
        }

        private void Events(Vector3 focus, float master)
        {
            var now = Time.unscaledTime;
            if (_birdsAt >= 0f && now >= _birdsAt)
            {
                _birdsAt = -1f;
                Play(SfxKind.Birds, focus, 1f);
            }

            if (now >= _nextBird)
            {
                var chance = _clean * (1f - _night);
                if (chance > 0.25f)
                {
                    PlayAmbience(_bank.PickEvent(SfxBank.EventBirdsong, _random), _birdVolume * chance * _random.Range(0.5f, 1f) * master, _random.Range(-0.75f, 0.75f), _random.Range(0.94f, 1.08f));
                }

                _nextBird = now + Mathf.Lerp(_birdGapMax, _birdGapMin, chance) * _random.Range(0.7f, 1.3f);
            }

            if (now >= _nextGloom)
            {
                var dread = 1f - _clean;
                if (dread > 0.2f)
                {
                    var roll = _random.Value();
                    var set = roll < 0.4f ? SfxBank.EventCreak : roll < 0.7f ? SfxBank.EventChain : SfxBank.EventGroan;
                    PlayAmbience(_bank.PickEvent(set, _random), _gloomEventVolume * dread * _random.Range(0.45f, 1f) * master, _random.Range(-0.85f, 0.85f), _random.Range(0.9f, 1.06f));
                }

                _nextGloom = now + _random.Range(_gloomGapMin, _gloomGapMax);
            }
        }

        private void PlayAmbience(AudioClip clip, float gain, float pan, float pitch)
        {
            if (clip == null || _ambience == null || gain < 0.005f)
            {
                return;
            }

            var source = _ambience[_nextAmbience];
            _nextAmbience = (_nextAmbience + 1) % _ambience.Length;
            source.clip = clip;
            source.volume = gain;
            source.panStereo = pan;
            source.pitch = pitch;
            source.Play();
        }

        private Vector3 Focus()
        {
            var rig = _context != null ? _context.CameraRig : null;
            return rig != null ? rig.FocusPoint : WorldLayout.PlayerSpawn;
        }

        private float LocalClean(float z)
        {
            return (CleanAt(z - _localBand) + 2f * CleanAt(z) + CleanAt(z + _localBand)) * 0.25f;
        }

        private float CleanAt(float z)
        {
            return CleanOf(WorldLayout.RegionAt(new Vector3(0f, 0f, z)));
        }

        private float CleanOf(int region)
        {
            var vfx = _context != null ? _context.Vfx : null;
            return vfx != null ? 1f - vfx.RegionMurk(region) : 0f;
        }

        private float FireNear(Vector3 focus)
        {
            var near = Near(focus, WorldLayout.Camp, _campFireReach);
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                if (CleanOf(r) > 0.5f)
                {
                    near = Mathf.Max(near, Near(focus, WorldLayout.MouthPosition(r), _beaconFireReach));
                }
            }

            return near;
        }

        private static float Near(Vector3 a, Vector3 b, float reach)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return 1f / (1f + (dx * dx + dz * dz) / Mathf.Max(0.01f, reach * reach));
        }

        private float KindVolume(int index)
        {
            return _kindVolume != null && index < _kindVolume.Length ? _kindVolume[index] : 0.6f;
        }

        private void Locate(Vector3 position, out float pan, out float attenuation)
        {
            pan = 0f;
            attenuation = 1f;
            if (_camera == null)
            {
                return;
            }

            var viewport = _camera.WorldToViewportPoint(position);
            if (viewport.z <= 0f)
            {
                attenuation = 0.3f;
                return;
            }

            var x = viewport.x - 0.5f;
            var y = viewport.y - 0.5f;
            pan = Mathf.Clamp(x * 2f * _panWidth, -_panWidth, _panWidth);
            var outside = Mathf.Max(0f, Mathf.Abs(x) - 0.5f) + Mathf.Max(0f, Mathf.Abs(y) - 0.5f);
            attenuation = Mathf.Lerp(1f, 0.15f, Mathf.Clamp01(outside / Mathf.Max(0.01f, _offscreenFade)));
            attenuation *= 1f - _farFade * Mathf.Clamp01(viewport.y);
        }

        private int Claim(int kind, float now)
        {
            var limit = KindVoices[kind];
            var same = 0;
            var oldestSame = -1;
            var oldestStart = float.PositiveInfinity;
            var free = -1;
            var soonest = 0;
            var soonestEnd = float.PositiveInfinity;
            for (var i = 0; i < _voices.Length; i++)
            {
                if (_voiceEnd[i] <= now)
                {
                    if (free < 0)
                    {
                        free = i;
                    }

                    continue;
                }

                if (_voiceKind[i] == kind)
                {
                    same++;
                    if (_voiceStart[i] < oldestStart)
                    {
                        oldestStart = _voiceStart[i];
                        oldestSame = i;
                    }
                }

                if (_voiceEnd[i] < soonestEnd)
                {
                    soonestEnd = _voiceEnd[i];
                    soonest = i;
                }
            }

            if (same >= limit && oldestSame >= 0)
            {
                return oldestSame;
            }

            return free >= 0 ? free : soonest;
        }
    }
}
