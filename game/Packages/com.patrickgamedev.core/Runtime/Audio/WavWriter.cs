using System;
using System.IO;

namespace PatrickGamedev.Core
{
    public static class WavWriter
    {
        public const int HeaderBytes = 44;
        public const int MaxChannels = ushort.MaxValue / 2;
        public const int MaxSamples = (int.MaxValue - HeaderBytes) / 2;

        public static byte[] Encode16(float[] samples, int count, int channels, int sampleRate)
        {
            if (samples == null)
            {
                throw new ArgumentNullException(nameof(samples));
            }
            if (channels < 1 || channels > MaxChannels)
            {
                throw new ArgumentOutOfRangeException(nameof(channels));
            }
            var blockAlign = channels * 2;
            var byteRate = (long)sampleRate * blockAlign;
            if (sampleRate < 1 || byteRate > uint.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleRate));
            }
            count = Math.Max(0, Math.Min(count, samples.Length));
            count -= count % channels;
            if (count > MaxSamples)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            var dataBytes = count * 2;
            var bytes = new byte[HeaderBytes + dataBytes];
            WriteAscii(bytes, 0, "RIFF");
            Write32(bytes, 4, (uint)(36 + dataBytes));
            WriteAscii(bytes, 8, "WAVE");
            WriteAscii(bytes, 12, "fmt ");
            Write32(bytes, 16, 16);
            Write16(bytes, 20, 1);
            Write16(bytes, 22, channels);
            Write32(bytes, 24, (uint)sampleRate);
            Write32(bytes, 28, (uint)byteRate);
            Write16(bytes, 32, blockAlign);
            Write16(bytes, 34, 16);
            WriteAscii(bytes, 36, "data");
            Write32(bytes, 40, (uint)dataBytes);
            for (var i = 0; i < count; i++)
            {
                Write16(bytes, HeaderBytes + i * 2, ToPcm16(samples[i]));
            }
            return bytes;
        }

        public static void Write(string path, float[] samples, int count, int channels, int sampleRate)
        {
            Write(path, Encode16(samples, count, channels, sampleRate));
        }

        public static void Write(string path, byte[] wav)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("A file path is required.", nameof(path));
            }
            if (wav == null)
            {
                throw new ArgumentNullException(nameof(wav));
            }
            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }
            var part = path + ".part";
            File.WriteAllBytes(part, wav);
            File.Delete(path);
            File.Move(part, path);
        }

        public static short ToPcm16(float sample)
        {
            if (float.IsNaN(sample))
            {
                return 0;
            }
            var clamped = Math.Max(-1.0, Math.Min(1.0, sample));
            return (short)Math.Round(clamped * 32767.0, MidpointRounding.AwayFromZero);
        }

        private static void WriteAscii(byte[] bytes, int offset, string text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                bytes[offset + i] = (byte)text[i];
            }
        }

        private static void Write32(byte[] bytes, int offset, uint value)
        {
            bytes[offset] = (byte)value;
            bytes[offset + 1] = (byte)(value >> 8);
            bytes[offset + 2] = (byte)(value >> 16);
            bytes[offset + 3] = (byte)(value >> 24);
        }

        private static void Write16(byte[] bytes, int offset, int value)
        {
            bytes[offset] = (byte)value;
            bytes[offset + 1] = (byte)(value >> 8);
        }
    }
}
