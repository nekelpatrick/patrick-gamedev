using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class MusicPlayerTests
    {
        [Test]
        public void PlayBed_ZeroFade_StartsAtFullVolume()
        {
            var root = new GameObject("MusicPlayerTestRoot");
            var clip = SfxSynth.ToClip("Bed", new float[64], 8000);
            try
            {
                var player = MusicPlayer.Create(root.transform, 0.3f, 0.1f, 0.5f);
                player.PlayBed(clip, 0.8f, 0f);
                Assert.AreEqual(0.8f, player.GetComponents<AudioSource>()[0].volume, 1e-5f);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(clip);
            }
        }
    }
}
