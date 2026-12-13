using System;
using System.Threading;

namespace PatrickGamedev.Core
{
    public sealed class SampleRecorder
    {
        private readonly float[] _buffer;
        private readonly int _expectedChannels;
        private int _count;
        private int _channels;
        private int _recording;
        private int _dropped;
        private int _writers;

        public SampleRecorder(int capacity, int expectedChannels = 1)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }
            if (expectedChannels < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(expectedChannels));
            }
            _buffer = new float[capacity];
            _expectedChannels = expectedChannels;
        }

        public int Capacity => _buffer.Length;
        public int Count => Volatile.Read(ref _count);
        public int DroppedChunks => Volatile.Read(ref _dropped);
        public int ActiveWriters => Volatile.Read(ref _writers);
        public bool Recording => Volatile.Read(ref _recording) == 1;

        public int Channels
        {
            get
            {
                var seen = Volatile.Read(ref _channels);
                return seen > 0 ? seen : _expectedChannels;
            }
        }

        public void Start()
        {
            Disarm();
            Volatile.Write(ref _count, 0);
            Volatile.Write(ref _channels, 0);
            Volatile.Write(ref _dropped, 0);
            Volatile.Write(ref _recording, 1);
        }

        public void Stop()
        {
            Disarm();
        }

        public int Write(float[] data, int channels)
        {
            Interlocked.Increment(ref _writers);
            try
            {
                return Append(data, channels);
            }
            finally
            {
                Interlocked.Decrement(ref _writers);
            }
        }

        public int Pad(int frames)
        {
            Interlocked.Increment(ref _writers);
            try
            {
                return AppendSilence(frames);
            }
            finally
            {
                Interlocked.Decrement(ref _writers);
            }
        }

        public float Seconds(int sampleRate)
        {
            return sampleRate < 1 ? 0f : Count / (float)Channels / sampleRate;
        }

        public byte[] ToWav(int sampleRate)
        {
            return WavWriter.Encode16(_buffer, Count, Channels, sampleRate);
        }

        private int Append(float[] data, int channels)
        {
            if (Volatile.Read(ref _recording) == 0 || data == null || channels < 1)
            {
                return 0;
            }
            var known = Volatile.Read(ref _channels);
            if (known == 0)
            {
                Volatile.Write(ref _channels, channels);
            }
            else if (known != channels)
            {
                Interlocked.Increment(ref _dropped);
                return 0;
            }
            var count = Volatile.Read(ref _count);
            var room = _buffer.Length - count;
            room -= room % channels;
            var take = Math.Min(room, data.Length - data.Length % channels);
            if (take > 0)
            {
                Array.Copy(data, 0, _buffer, count, take);
                Volatile.Write(ref _count, count + take);
            }
            if (_buffer.Length - count - take < channels)
            {
                Volatile.Write(ref _recording, 0);
            }
            return take;
        }

        private int AppendSilence(int frames)
        {
            if (Volatile.Read(ref _recording) == 0 || frames < 1)
            {
                return 0;
            }
            var channels = Channels;
            if (Volatile.Read(ref _channels) == 0)
            {
                Volatile.Write(ref _channels, channels);
            }
            var count = Volatile.Read(ref _count);
            var room = _buffer.Length - count;
            room -= room % channels;
            var take = (int)Math.Min(room, (long)frames * channels);
            if (take > 0)
            {
                Array.Clear(_buffer, count, take);
                Volatile.Write(ref _count, count + take);
            }
            if (_buffer.Length - count - take < channels)
            {
                Volatile.Write(ref _recording, 0);
            }
            return take;
        }

        private void Disarm()
        {
            Interlocked.Exchange(ref _recording, 0);
            var spin = new SpinWait();
            while (Volatile.Read(ref _writers) != 0)
            {
                spin.SpinOnce();
            }
        }
    }
}
