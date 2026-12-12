using System.Threading;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class AudioCaptureTap : MonoBehaviour
    {
        private SampleRecorder _recorder;

        public SampleRecorder Recorder
        {
            get => Volatile.Read(ref _recorder);
            set => Volatile.Write(ref _recorder, value);
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            var recorder = Volatile.Read(ref _recorder);
            if (recorder != null)
            {
                recorder.Write(data, channels);
            }
        }
    }
}
