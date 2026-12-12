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

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null)
            {
                return;
            }
            var voice = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            voice.clip = clip;
            voice.volume = volume * Volume;
            voice.pitch = pitch;
            voice.Play();
        }
    }
}
