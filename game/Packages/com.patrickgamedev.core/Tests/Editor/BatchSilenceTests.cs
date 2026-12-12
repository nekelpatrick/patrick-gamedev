using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class BatchSilenceTests
    {
        [Test]
        public void Apply_NotSilent_LeavesTheVolumeAlone()
        {
            var before = AudioListener.volume;
            BatchSilence.Apply(false);
            Assert.AreEqual(before, AudioListener.volume);
        }

        [Test]
        public void Apply_Silent_ZeroesTheListener()
        {
            var before = AudioListener.volume;
            try
            {
                BatchSilence.Apply(true);
                Assert.AreEqual(0f, AudioListener.volume);
            }
            finally
            {
                if (!Application.isBatchMode)
                {
                    AudioListener.volume = before;
                }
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
