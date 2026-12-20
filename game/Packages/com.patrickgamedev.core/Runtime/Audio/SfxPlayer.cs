using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class SfxPlayer : MonoBehaviour
    {
        private AudioSource[] _voices;
        private int _next;

        public float Volume { get; set; } = 1f;

        public static SfxPlayer Create(Transform parent, int voices)
        {
            var host = new GameObject(nameof(SfxPlayer));
            host.transform.SetParent(parent, false);
            var player = host.AddComponent<SfxPlayer>();
            player._voices = new AudioSource[Mathf.Max(1, voices)];
            for (var i = 0; i < player._voices.Length; i++)
            {
                var voice = host.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                player._voices[i] = voice;
            }
            return player;
        }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f, float pan = 0f)
        {
            if (clip == null)
            {
                return;
            }
            var index = _next;
            for (var step = 0; step < _voices.Length; step++)
            {
                var candidate = (_next + step) % _voices.Length;
                if (!_voices[candidate].isPlaying)
                {
                    index = candidate;
                    break;
                }
            }
            var voice = _voices[index];
            _next = (index + 1) % _voices.Length;
            voice.clip = clip;
            voice.volume = volume * Volume;
            voice.pitch = pitch;
            voice.panStereo = Mathf.Clamp(pan, -1f, 1f);
            voice.Play();
        }
    }
}
