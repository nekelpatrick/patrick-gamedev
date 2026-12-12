using System;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class DemoAudio : MonoBehaviour
    {
        private const int KindCount = (int)SfxKind.Hurt + 1;
        private static readonly int[] KindVoices = { 4, 6, 5, 6, 6, 4, 3, 2, 1, 2, 1, 2, 1, 3, 3, 4, 2 };
        private static readonly float[] KindJitter = { 0.08f, 0.1f, 0.05f, 0.1f, 0.04f, 0.08f, 0.1f, 0.05f, 0f, 0f, 0f, 0.02f, 0f, 0.08f, 0.08f, 0.1f, 0.06f };
        private static readonly bool[] KindGlobal = { false, false, false, false, false, false, false, false, true, true, true, false, true, false, false, false, false };

        [SerializeField] private float _masterVolume = 0.85f;
        [SerializeField] private int _voiceCount = 22;
        [SerializeField] private int _globalVoices = 6;
        [SerializeField] private float _minGap = 0.015f;
        [SerializeField] private float _panWidth = 0.8f;
        [SerializeField] private float _offscreenFade = 0.7f;
        [SerializeField] private float _farFade = 0.2f;
        [SerializeField] private float _killLadderWindow = 0.45f;
        [SerializeField] private int _killLadderSteps = 7;
        [SerializeField] private float _dayWind = 0.16f;
        [SerializeField] private float _nightWind = 0.3f;
        [SerializeField] private float _nightWindPitch = 0.85f;
        [SerializeField] private float _dayFire = 0.1f;
        [SerializeField] private float _nightFire = 0.2f;
        [SerializeField] private float _nightDrone = 0.22f;
        [SerializeField] private float _ambienceBlendSeconds = 3f;
        [SerializeField] private int _seed = 4242;
        [SerializeField] private float[] _kindVolume = { 0.5f, 0.75f, 0.55f, 0.6f, 0.6f, 0.55f, 0.2f, 0.55f, 0.95f, 0.9f, 0.8f, 0.85f, 0.95f, 0.6f, 0.7f, 0.55f, 0.7f };

        private readonly float[] _lastPlayed = new float[KindCount];
        private DemoContext _context;
        private Camera _camera;
        private SfxBank _bank;
        private SfxPlayer _global;
        private AudioSource[] _voices;
        private float[] _voiceStart;
        private float[] _voiceEnd;
        private int[] _voiceKind;
        private AudioSource _wind;
        private AudioSource _fire;
        private AudioSource _drone;
        private SeededRandom _random;
        private PitchLadder _killLadder;
        private float _night;
        private float _nightTarget;
        private bool _nightSet;
        private bool _primed;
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
            try
            {
                _bank = new SfxBank();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            _global = SfxPlayer.Create(transform, Mathf.Max(1, _globalVoices));
            _global.Volume = 1f;
            var host = new GameObject("Voices");
            host.transform.SetParent(transform, false);
            var count = Mathf.Max(4, _voiceCount);
            _voices = new AudioSource[count];
            _voiceStart = new float[count];
            _voiceEnd = new float[count];
            _voiceKind = new int[count];
            for (var i = 0; i < count; i++)
            {
                var source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                source.priority = 160;
                _voices[i] = source;
                _voiceKind[i] = -1;
            }

            for (var i = 0; i < KindCount; i++)
            {
                _lastPlayed[i] = float.NegativeInfinity;
            }

            if (_bank != null)
            {
                _wind = Loop("Wind", _bank.Wind);
                _fire = Loop("Fire", _bank.Fire);
                _drone = Loop("Drone", _bank.Drone);
            }

            _night = 0f;
            _nightTarget = 0f;
            _built = true;
            Ambience();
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

            var clip = _bank.Pick(kind, _random);
            if (clip == null)
            {
                return;
            }

            _lastPlayed[index] = now;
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

            if (!_primed)
            {
                _primed = true;
                _night = _nightTarget;
            }

            _night = Mathf.MoveTowards(_night, _nightTarget, Time.unscaledDeltaTime / Mathf.Max(0.05f, _ambienceBlendSeconds));
            Ambience();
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

            _built = false;
        }

        private AudioSource Loop(string name, AudioClip clip)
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
            source.timeSamples = _random.Range(0, clip.samples);
            source.Play();
            return source;
        }

        private void Ambience()
        {
            if (_wind != null)
            {
                _wind.volume = Mathf.Lerp(_dayWind, _nightWind, _night) * _masterVolume;
                _wind.pitch = Mathf.Lerp(1f, _nightWindPitch, _night);
            }

            if (_fire != null)
            {
                _fire.volume = Mathf.Lerp(_dayFire, _nightFire, _night) * _masterVolume;
            }

            if (_drone != null)
            {
                _drone.volume = _nightDrone * _night * _masterVolume;
            }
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

        public void SetDaylight(float t)
        {
        }
    }
}
