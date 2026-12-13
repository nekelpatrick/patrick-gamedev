using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Tests
{
    public class AudioCaptureTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void Save_AfterRecording_WritesTheFileAndLetsGoOfItsBuffer()
        {
            var path = Path.Combine(Path.GetTempPath(), "core-audio-capture-" + Guid.NewGuid().ToString("N") + ".wav");
            var host = new GameObject("Audio Capture Test");
            var capture = host.AddComponent<AudioCapture>();
            try
            {
                typeof(AudioCapture).GetMethod("Initialize", Private).Invoke(capture, new object[] { path, 1f });
                typeof(AudioCapture).GetField("_sampleRate", Private).SetValue(capture, 48000);
                typeof(AudioCapture).GetMethod("Save", Private).Invoke(capture, null);
                Assert.IsTrue(File.Exists(path), "the capture wrote no file");
                Assert.IsTrue(host == null, "the capture host and its sample buffer outlived the save");
            }
            finally
            {
                if (host != null)
                {
                    Object.DestroyImmediate(host);
                }
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}
