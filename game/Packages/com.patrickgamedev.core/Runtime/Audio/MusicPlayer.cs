using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class MusicPlayer : MonoBehaviour
    {
        private AudioSource _bed;
        private AudioSource _stinger;
        private DuckEnvelope _duck;
        private float _bedVolume;
        private float _fadeSeconds;
        private float _fadeStart;
        private float _fadeFrom;
        private float _fadeTo = 1f;

        public float BedVolume => _bedVolume;
        public float DuckLevel => _duck == null ? 1f : _duck.Level;
        public bool BedPlaying => _bed != null && _bed.isPlaying;

        public static MusicPlayer Create(Transform parent, float duckDepth, float duckAttackSeconds, float duckReleaseSeconds)
        {
            var duck = new DuckEnvelope(duckDepth, duckAttackSeconds, duckReleaseSeconds);
            var host = new GameObject(nameof(MusicPlayer));
            host.transform.SetParent(parent, false);
            var player = host.AddComponent<MusicPlayer>();
            player._duck = duck;
            player._bed = AddSource(host);
            player._bed.loop = true;
            player._stinger = AddSource(host);
            return player;
        }

        public void PlayBed(AudioClip clip, float volume, float fadeInSeconds)
        {
            if (clip == null)
            {
                return;
            }
            _bed.clip = clip;
            _bedVolume = Mathf.Clamp01(volume);
            StartFade(0f, 1f, fadeInSeconds);
            ApplyVolume();
            _bed.Play();
        }

        public void FadeBed(float toShare, float seconds)
        {
            StartFade(CurrentFade(Time.unscaledTime), Mathf.Clamp01(toShare), seconds);
            ApplyVolume();
        }

        public void PlayStinger(AudioClip clip, float volume)
        {
            if (clip == null)
            {
                return;
            }
            _stinger.Stop();
            _stinger.clip = clip;
            _stinger.volume = Mathf.Clamp01(volume);
            _stinger.Play();
            _duck.ReplaceHold(Time.unscaledTime, clip.length);
        }

        private static AudioSource AddSource(GameObject host)
        {
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = 0;
            source.ignoreListenerPause = true;
            return source;
        }

        private void StartFade(float from, float to, float seconds)
        {
            _fadeFrom = from;
            _fadeTo = to;
            _fadeSeconds = seconds > 0f ? seconds : 0f;
            _fadeStart = Time.unscaledTime;
        }

        private float CurrentFade(float now)
        {
            if (_fadeSeconds <= 0f)
            {
                return _fadeTo;
            }
            return Mathf.Lerp(_fadeFrom, _fadeTo, Mathf.Clamp01((now - _fadeStart) / _fadeSeconds));
        }

        private void ApplyVolume()
        {
            if (_bed == null || _duck == null)
            {
                return;
            }
            _bed.volume = _bedVolume * CurrentFade(Time.unscaledTime) * _duck.Level;
        }

        private void Update()
        {
            if (_bed == null || _duck == null)
            {
                return;
            }
            var now = Time.unscaledTime;
            _bed.volume = _bedVolume * CurrentFade(now) * _duck.Step(now, Time.unscaledDeltaTime);
        }
    }
}
