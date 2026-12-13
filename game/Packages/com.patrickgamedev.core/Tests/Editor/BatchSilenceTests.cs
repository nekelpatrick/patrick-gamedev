using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class BatchSilenceTests
    {
        private const float AudibleVolume = 0.5f;

        [Test]
        public void Apply_NotSilent_LeavesTheVolumeAlone()
        {
            var before = AudioListener.volume;
            try
            {
                AudioListener.volume = AudibleVolume;
                BatchSilence.Apply(false);
                Assert.AreEqual(AudibleVolume, AudioListener.volume);
            }
            finally
            {
                AudioListener.volume = before;
            }
        }

        [Test]
        public void Apply_Silent_ZeroesTheListener()
        {
            var before = AudioListener.volume;
            try
            {
                AudioListener.volume = AudibleVolume;
                BatchSilence.Apply(true);
                Assert.AreEqual(0f, AudioListener.volume);
            }
            finally
            {
                AudioListener.volume = before;
            }
        }

        [Test]
        public void EditorLoad_BatchMode_ListenerIsSilent()
        {
            if (!Application.isBatchMode)
            {
                Assert.Ignore("Runs only in batch mode.");
            }
            Assert.AreEqual(0f, AudioListener.volume);
        }

        [Test]
        public void ListenerVolume_Changed_LeavesTheAudioSettingsAssetAlone()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset");
            Assert.IsNotEmpty(settings);
            var serialized = new SerializedObject(settings[0]);
            var stored = serialized.FindProperty("m_Volume").floatValue;
            var probe = stored > 0.5f ? 0.25f : 0.75f;
            var before = AudioListener.volume;
            try
            {
                AudioListener.volume = probe;
                serialized.Update();
                Assert.AreEqual(stored, serialized.FindProperty("m_Volume").floatValue);
            }
            finally
            {
                AudioListener.volume = before;
            }
        }
    }
}
