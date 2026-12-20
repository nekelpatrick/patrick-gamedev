using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class SfxPlayerTests
    {
        [Test]
        public void Play_MoreClipsThanVoices_ReusesOldestVoice()
        {
            var root = new GameObject("SfxPlayerTestRoot");
            var first = AudioClip.Create("First", 64, 1, 8000, false);
            var second = AudioClip.Create("Second", 64, 1, 8000, false);
            var third = AudioClip.Create("Third", 64, 1, 8000, false);
            try
            {
                var player = SfxPlayer.Create(root.transform, 2);
                player.Play(first);
                player.Play(second);
                player.Play(third, 0.5f, 1.5f);
                var voices = player.GetComponents<AudioSource>();
                Assert.AreEqual(2, voices.Length);
                Assert.AreSame(third, voices[0].clip);
                Assert.AreSame(second, voices[1].clip);
                Assert.AreEqual(1.5f, voices[0].pitch, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(third);
            }
        }

        [Test]
        public void Play_WithPan_SetsVoicePanWithinRange()
        {
            var root = new GameObject("SfxPlayerPanRoot");
            var clip = AudioClip.Create("Panned", 64, 1, 8000, false);
            try
            {
                var player = SfxPlayer.Create(root.transform, 2);
                player.Play(clip, 1f, 1f, -0.4f);
                player.Play(clip, 1f, 1f, 3f);
                var voices = player.GetComponents<AudioSource>();
                Assert.AreEqual(-0.4f, voices[0].panStereo, 0.0001f);
                Assert.AreEqual(1f, voices[1].panStereo, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(clip);
            }
        }
    }
}
