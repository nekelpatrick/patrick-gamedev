using System;
using System.IO;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class WavWriterTests
    {
        private string _folder;

        [TearDown]
        public void TearDown()
        {
            if (_folder != null && Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
            _folder = null;
        }

        [Test]
        public void Encode16_StereoSamples_HeaderFollowsPcmLayout()
        {
            var bytes = WavWriter.Encode16(new float[8], 8, 2, 48000);
            var header = new byte[]
            {
                (byte)'R', (byte)'I', (byte)'F', (byte)'F', 52, 0, 0, 0,
                (byte)'W', (byte)'A', (byte)'V', (byte)'E',
                (byte)'f', (byte)'m', (byte)'t', (byte)' ', 16, 0, 0, 0,
                1, 0, 2, 0,
                0x80, 0xBB, 0x00, 0x00,
                0x00, 0xEE, 0x02, 0x00,
                4, 0, 16, 0,
                (byte)'d', (byte)'a', (byte)'t', (byte)'a', 16, 0, 0, 0
            };
            Assert.AreEqual(WavWriter.HeaderBytes + 16, bytes.Length);
            CollectionAssert.AreEqual(header, Slice(bytes, 0, WavWriter.HeaderBytes));
        }

        [Test]
        public void Encode16_CountPastArrayEnd_UsesArrayLength()
        {
            var bytes = WavWriter.Encode16(new float[4], 99, 1, 8000);
            CollectionAssert.AreEqual(new byte[] { 8, 0, 0, 0 }, Slice(bytes, 40, 4));
            Assert.AreEqual(WavWriter.HeaderBytes + 8, bytes.Length);
        }

        [Test]
        public void Encode16_PartialFrame_DropsTrailingSample()
        {
            var bytes = WavWriter.Encode16(new float[5], 5, 2, 8000);
            CollectionAssert.AreEqual(new byte[] { 8, 0, 0, 0 }, Slice(bytes, 40, 4));
        }

        [Test]
        public void Encode16_FullScaleSample_WrittenLittleEndian()
        {
            var bytes = WavWriter.Encode16(new[] { 1f, -1f }, 2, 1, 8000);
            CollectionAssert.AreEqual(new byte[] { 0xFF, 0x7F, 0x01, 0x80 }, Slice(bytes, WavWriter.HeaderBytes, 4));
        }

        [Test]
        public void ToPcm16_OutOfRangeOrNaN_ClampsOrSilences()
        {
            Assert.AreEqual(32767, WavWriter.ToPcm16(3f));
            Assert.AreEqual(-32767, WavWriter.ToPcm16(-3f));
            Assert.AreEqual(0, WavWriter.ToPcm16(float.NaN));
            Assert.AreEqual(0, WavWriter.ToPcm16(0f));
        }

        [Test]
        public void Encode16_ZeroChannels_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WavWriter.Encode16(new float[2], 2, 0, 8000));
        }

        [Test]
        public void Encode16_FieldPastWordOrDword_Throws()
        {
            var widest = WavWriter.Encode16(new float[0], 0, WavWriter.MaxChannels, 8000);
            CollectionAssert.AreEqual(new byte[] { 0xFE, 0xFF }, Slice(widest, 32, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => WavWriter.Encode16(new float[2], 2, WavWriter.MaxChannels + 1, 8000));
            Assert.Throws<ArgumentOutOfRangeException>(() => WavWriter.Encode16(new float[2], 2, 2, int.MaxValue));
        }

        [Test]
        public void Write_PathInMissingFolder_CreatesFileWithEncodedBytes()
        {
            _folder = Path.Combine(Path.GetTempPath(), "wavwriter-" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(_folder, "nested", "mix.wav");
            var samples = new[] { 0.25f, -0.5f, 0.75f };
            WavWriter.Write(path, samples, 3, 1, 22050);
            CollectionAssert.AreEqual(WavWriter.Encode16(samples, 3, 1, 22050), File.ReadAllBytes(path));
        }

        [Test]
        public void Write_TargetExists_ReplacesItAndLeavesNoOtherFile()
        {
            _folder = Path.Combine(Path.GetTempPath(), "wavwriter-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            var path = Path.Combine(_folder, "mix.wav");
            File.WriteAllBytes(path, new byte[] { 1, 2, 3 });
            var samples = new[] { 0.5f, -0.25f };
            WavWriter.Write(path, samples, 2, 2, 44100);
            CollectionAssert.AreEqual(WavWriter.Encode16(samples, 2, 2, 44100), File.ReadAllBytes(path));
            Assert.AreEqual(1, Directory.GetFiles(_folder).Length);
        }

        private static byte[] Slice(byte[] bytes, int offset, int length)
        {
            var slice = new byte[length];
            Array.Copy(bytes, offset, slice, 0, length);
            return slice;
        }
    }
}
