using System.Threading;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class SampleRecorderTests
    {
        [Test]
        public void Write_BeforeStart_StoresNothing()
        {
            var recorder = new SampleRecorder(8);
            Assert.AreEqual(0, recorder.Write(new[] { 0.1f, 0.2f }, 2));
            Assert.AreEqual(0, recorder.Count);
        }

        [Test]
        public void Write_AfterStart_AppendsChunksInOrder()
        {
            var recorder = new SampleRecorder(8);
            recorder.Start();
            recorder.Write(new[] { 0.1f, 0.2f }, 2);
            recorder.Write(new[] { 0.3f, 0.4f }, 2);
            Assert.AreEqual(4, recorder.Count);
            Assert.AreEqual(2, recorder.Channels);
            var expected = WavWriter.Encode16(new[] { 0.1f, 0.2f, 0.3f, 0.4f }, 4, 2, 8000);
            CollectionAssert.AreEqual(expected, recorder.ToWav(8000));
        }

        [Test]
        public void Write_ExactlyFillsCapacity_StopsRecording()
        {
            var recorder = new SampleRecorder(8);
            recorder.Start();
            Assert.AreEqual(4, recorder.Write(new[] { 0.1f, 0.2f, 0.3f, 0.4f }, 2));
            Assert.IsTrue(recorder.Recording);
            Assert.AreEqual(4, recorder.Write(new[] { 0.5f, 0.6f, 0.7f, 0.8f }, 2));
            Assert.IsFalse(recorder.Recording);
            var expected = WavWriter.Encode16(new[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f }, 8, 2, 8000);
            CollectionAssert.AreEqual(expected, recorder.ToWav(8000));
        }

        [Test]
        public void Write_BufferFills_KeepsWholeFramesAndStops()
        {
            var recorder = new SampleRecorder(7);
            recorder.Start();
            Assert.AreEqual(4, recorder.Write(new float[4], 2));
            Assert.AreEqual(2, recorder.Write(new float[4], 2));
            Assert.AreEqual(6, recorder.Count);
            Assert.IsFalse(recorder.Recording);
            Assert.AreEqual(0, recorder.Write(new float[4], 2));
        }

        [Test]
        public void Write_ChannelCountChanges_DropsChunkAndCountsIt()
        {
            var recorder = new SampleRecorder(16);
            recorder.Start();
            recorder.Write(new float[4], 2);
            Assert.AreEqual(0, recorder.Write(new float[6], 3));
            Assert.AreEqual(4, recorder.Count);
            Assert.AreEqual(1, recorder.DroppedChunks);
        }

        [Test]
        public void Write_EveryOutcome_LeavesNoWriterActive()
        {
            var recorder = new SampleRecorder(4, 2);
            recorder.Write(new float[2], 2);
            recorder.Start();
            recorder.Write(null, 2);
            recorder.Write(new float[2], 0);
            recorder.Write(new float[2], 2);
            recorder.Write(new float[3], 3);
            recorder.Write(new float[4], 2);
            Assert.AreEqual(0, recorder.ActiveWriters);
            Assert.AreEqual(4, recorder.Count);
            Assert.IsFalse(recorder.Recording);
        }

        [Test]
        public void Stop_WhileAnotherThreadWrites_NoSampleLandsAfterItReturns()
        {
            var recorder = new SampleRecorder(1 << 20, 2);
            var chunk = new float[64];
            var running = 1;
            var writer = new Thread(() =>
            {
                while (Volatile.Read(ref running) == 1)
                {
                    recorder.Write(chunk, 2);
                }
            });
            writer.IsBackground = true;
            recorder.Start();
            writer.Start();
            try
            {
                Assert.IsTrue(SpinWait.SpinUntil(() => recorder.Count > 0, 5000));
                recorder.Stop();
                var stopped = recorder.Count;
                Thread.Sleep(20);
                Assert.AreEqual(stopped, recorder.Count);
                Assert.IsFalse(recorder.Recording);
            }
            finally
            {
                Volatile.Write(ref running, 0);
                writer.Join(5000);
            }
        }

        [Test]
        public void Stop_ThenWrite_IsIgnored()
        {
            var recorder = new SampleRecorder(8);
            recorder.Start();
            recorder.Stop();
            Assert.AreEqual(0, recorder.Write(new float[2], 1));
            Assert.AreEqual(0, recorder.Count);
        }

        [Test]
        public void Start_AfterARecording_ClearsCountAndFallsBackToExpectedChannels()
        {
            var recorder = new SampleRecorder(12, 2);
            recorder.Start();
            recorder.Write(new float[6], 3);
            Assert.AreEqual(3, recorder.Channels);
            recorder.Start();
            Assert.AreEqual(0, recorder.Count);
            Assert.AreEqual(2, recorder.Channels);
            Assert.IsTrue(recorder.Recording);
        }

        [Test]
        public void ToWav_NoChunkYet_KeepsTheExpectedChannels()
        {
            var recorder = new SampleRecorder(8, 2);
            recorder.Start();
            CollectionAssert.AreEqual(WavWriter.Encode16(new float[0], 0, 2, 48000), recorder.ToWav(48000));
        }

        [Test]
        public void Seconds_StereoAtRate_CountsFramesNotSamples()
        {
            var recorder = new SampleRecorder(16000);
            recorder.Start();
            recorder.Write(new float[16000], 2);
            Assert.AreEqual(1f, recorder.Seconds(8000), 1e-6f);
        }

        [Test]
        public void SpeakerChannels_KnownModes_MapToChannelCounts()
        {
            Assert.AreEqual(2, AudioCapture.SpeakerChannels(UnityEngine.AudioSpeakerMode.Stereo));
            Assert.AreEqual(6, AudioCapture.SpeakerChannels(UnityEngine.AudioSpeakerMode.Mode5point1));
        }

        [Test]
        public void Capacity_SecondsOutOfRange_ClampsTheDuration()
        {
            Assert.AreEqual(48000 * 2, AudioCapture.Capacity(0f, 48000, 2));
            Assert.AreEqual((int)AudioCapture.MaxSeconds * 48000 * 2, AudioCapture.Capacity(1e9f, 48000, 2));
            Assert.AreEqual((int)AudioCapture.DefaultSeconds * 48000 * 2, AudioCapture.Capacity(float.NaN, 48000, 2));
        }

        [TestCase(AudioCapture.MaxSeconds, 48000, 8)]
        [TestCase(float.PositiveInfinity, int.MaxValue, 8)]
        public void Capacity_LongMultichannelCapture_FitsTheMemoryBudget(float seconds, int sampleRate, int channels)
        {
            var samples = AudioCapture.Capacity(seconds, sampleRate, channels);
            Assert.LessOrEqual((long)samples * (sizeof(float) + sizeof(short)), AudioCapture.MemoryBudgetBytes);
            Assert.AreEqual(0, samples % channels);
        }

        [Test]
        public void Pad_AfterAChunk_AppendsSilentFramesInTheChunksChannels()
        {
            var recorder = new SampleRecorder(16);
            recorder.Start();
            recorder.Write(new[] { 0.5f, 0.5f }, 2);
            Assert.AreEqual(6, recorder.Pad(3));
            Assert.AreEqual(8, recorder.Count);
            var expected = WavWriter.Encode16(new[] { 0.5f, 0.5f, 0f, 0f, 0f, 0f, 0f, 0f }, 8, 2, 8000);
            CollectionAssert.AreEqual(expected, recorder.ToWav(8000));
        }

        [Test]
        public void Pad_OverSamplesOfAnEarlierRecording_WritesZeros()
        {
            var recorder = new SampleRecorder(4);
            recorder.Start();
            recorder.Write(new[] { 0.9f, 0.9f, 0.9f, 0.9f }, 1);
            recorder.Start();
            recorder.Pad(4);
            CollectionAssert.AreEqual(WavWriter.Encode16(new float[4], 4, 1, 8000), recorder.ToWav(8000));
        }

        [Test]
        public void Pad_PastCapacity_KeepsWholeFramesAndStops()
        {
            var recorder = new SampleRecorder(7, 2);
            recorder.Start();
            Assert.AreEqual(6, recorder.Pad(100));
            Assert.IsFalse(recorder.Recording);
            Assert.AreEqual(2, recorder.Channels);
            Assert.AreEqual(0, recorder.Pad(1));
        }

        [Test]
        public void Pad_BeforeStartOrNoFrames_StoresNothing()
        {
            var recorder = new SampleRecorder(8);
            Assert.AreEqual(0, recorder.Pad(2));
            recorder.Start();
            Assert.AreEqual(0, recorder.Pad(0));
            Assert.AreEqual(0, recorder.Pad(-3));
            Assert.AreEqual(0, recorder.Count);
            Assert.AreEqual(0, recorder.ActiveWriters);
        }

        [Test]
        public void MissingFrames_GapLongerThanTheSlack_ReturnsTheFramesNotRecorded()
        {
            Assert.AreEqual(46976, AudioCapture.MissingFrames(2d, 48000, 48000, 1024));
        }

        [Test]
        public void MissingFrames_RecordingKeptUp_ReturnsZero()
        {
            Assert.AreEqual(0, AudioCapture.MissingFrames(1d, 48000, 47500, 1024));
            Assert.AreEqual(0, AudioCapture.MissingFrames(1d, 48000, 48000, 0));
        }

        [Test]
        public void MissingFrames_NaNTimeOrNoRate_ReturnsZero()
        {
            Assert.AreEqual(0, AudioCapture.MissingFrames(double.NaN, 48000, 0, 0));
            Assert.AreEqual(0, AudioCapture.MissingFrames(-1d, 48000, 0, 0));
            Assert.AreEqual(0, AudioCapture.MissingFrames(1d, 0, 0, 0));
            Assert.AreEqual(int.MaxValue, AudioCapture.MissingFrames(double.PositiveInfinity, 48000, 0, 0));
        }
    }
}
