using System;
using System.Collections;
using System.IO;
using System.Threading;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class AudioCapture : MonoBehaviour
    {
        public const float DefaultSeconds = 90f;
        public const float MaxSeconds = 600f;
        public const long MemoryBudgetBytes = 384L * 1024 * 1024;
        private const int BytesPerSample = sizeof(float) + sizeof(short);
        private const float ListenerPollSeconds = 0.25f;

        private SampleRecorder _recorder;
        private AudioListener _listener;
        private AudioCaptureTap _tap;
        private string _path;
        private float _seconds;
        private int _sampleRate;
        private bool _saved;
        private double _firstAttachDsp = -1d;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var path = CommandLine.Value("-autoaudio");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            var host = new GameObject(nameof(AudioCapture));
            DontDestroyOnLoad(host);
            host.AddComponent<AudioCapture>().Initialize(path, CommandLine.Float("-autoaudioSeconds", DefaultSeconds));
        }

        public static int SpeakerChannels(AudioSpeakerMode mode)
        {
            switch (mode)
            {
                case AudioSpeakerMode.Mono:
                    return 1;
                case AudioSpeakerMode.Quad:
                    return 4;
                case AudioSpeakerMode.Surround:
                    return 5;
                case AudioSpeakerMode.Mode5point1:
                    return 6;
                case AudioSpeakerMode.Mode7point1:
                    return 8;
                default:
                    return 2;
            }
        }

        public static int Capacity(float seconds, int sampleRate, int channels)
        {
            var width = Math.Max(1, channels);
            var frames = Math.Ceiling(ClampSeconds(seconds) * (double)Math.Max(1, sampleRate));
            var budgetFrames = Math.Min(MemoryBudgetBytes / BytesPerSample, WavWriter.MaxSamples) / width;
            return (int)(Math.Min(frames, budgetFrames) * width);
        }

        public static int MissingFrames(double elapsedSeconds, int sampleRate, int recordedFrames, int slackFrames)
        {
            if (!(elapsedSeconds > 0d) || sampleRate < 1)
            {
                return 0;
            }
            var missing = elapsedSeconds * sampleRate - Math.Max(0, recordedFrames) - Math.Max(0, slackFrames);
            if (!(missing >= 1d))
            {
                return 0;
            }
            return missing >= int.MaxValue ? int.MaxValue : (int)missing;
        }

        private static float ClampSeconds(float seconds)
        {
            if (float.IsNaN(seconds))
            {
                return DefaultSeconds;
            }
            return Math.Max(1f, Math.Min(MaxSeconds, seconds));
        }

        private static AudioListener FindListener()
        {
            var listeners = FindObjectsByType<AudioListener>();
            for (var i = 0; i < listeners.Length; i++)
            {
                if (listeners[i].isActiveAndEnabled)
                {
                    return listeners[i];
                }
            }
            return null;
        }

        private void Initialize(string path, float seconds)
        {
            _path = path;
            _seconds = ClampSeconds(seconds);
            _sampleRate = AudioSettings.outputSampleRate;
            var channels = SpeakerChannels(AudioSettings.speakerMode);
            _recorder = new SampleRecorder(Capacity(_seconds, _sampleRate, channels), channels);
            _recorder.Start();
        }

        private IEnumerator Start()
        {
            var poll = new WaitForSecondsRealtime(ListenerPollSeconds);
            while (!Attach())
            {
                yield return poll;
            }
            var started = Time.realtimeSinceStartup;
            while (_recorder != null && _recorder.Recording && Time.realtimeSinceStartup - started < _seconds)
            {
                yield return poll;
                Attach();
            }
            Save();
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        private bool Attach()
        {
            if (_tap != null && _listener != null && _listener.isActiveAndEnabled)
            {
                return true;
            }
            var next = FindListener();
            if (next == null)
            {
                return false;
            }
            Detach();
            if (_firstAttachDsp < 0d)
            {
                _firstAttachDsp = AudioSettings.dspTime;
            }
            else
            {
                FillGap();
            }
            _listener = next;
            _tap = next.gameObject.AddComponent<AudioCaptureTap>();
            _tap.Recorder = _recorder;
            return true;
        }

        private void Detach()
        {
            if (_tap != null)
            {
                _tap.Recorder = null;
                Destroy(_tap);
            }
            _tap = null;
            _listener = null;
        }

        private void FillGap()
        {
            if (_recorder == null || _firstAttachDsp < 0d)
            {
                return;
            }
            var spin = new SpinWait();
            while (_recorder.ActiveWriters != 0)
            {
                spin.SpinOnce();
            }
            AudioSettings.GetDSPBufferSize(out var bufferLength, out var bufferCount);
            var recordedFrames = _recorder.Count / _recorder.Channels;
            _recorder.Pad(MissingFrames(AudioSettings.dspTime - _firstAttachDsp, _sampleRate, recordedFrames, bufferLength * bufferCount));
        }

        private void Save()
        {
            if (_saved || _recorder == null)
            {
                return;
            }
            if (_tap == null)
            {
                FillGap();
            }
            _recorder.Stop();
            Detach();
            try
            {
                WavWriter.Write(_path, _recorder.ToWav(_sampleRate));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                Debug.LogError($"AudioCapture: could not write {_path}: {e.Message}");
                return;
            }
            _saved = true;
            Debug.Log($"AudioCapture: {_recorder.Seconds(_sampleRate):0.0} s, {_recorder.Channels} channels at {_sampleRate} Hz to {_path}, {_recorder.DroppedChunks} chunks dropped");
            _recorder = null;
            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }
        }
    }
}
