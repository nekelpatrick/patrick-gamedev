using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Tests
{
    public class FrameProbeTests
    {
        [Test]
        public void PacedToRefresh_FramesAtTheRefreshRate_ReturnsTrue()
        {
            Assert.IsTrue(FrameProbe.PacedToRefresh(16.6f, 60d));
        }

        [Test]
        public void PacedToRefresh_FramesFarFasterThanTheRefresh_ReturnsFalse()
        {
            Assert.IsFalse(FrameProbe.PacedToRefresh(1.56f, 60d));
        }

        [Test]
        public void PacedToRefresh_UnknownRefreshRate_ReturnsFalse()
        {
            Assert.IsFalse(FrameProbe.PacedToRefresh(16.7f, 0d));
        }

        [Test]
        public void Span_HalfASecondOfTicks_ReturnsHalfASecond()
        {
            Assert.AreEqual(0.5f, FrameProbe.Span(1000L, 6000L, 10000L), 1e-6f);
        }

        [Test]
        public void Span_EndBeforeStart_ReturnsZero()
        {
            Assert.AreEqual(0f, FrameProbe.Span(6000L, 1000L, 10000L));
        }

        [Test]
        public void Span_NoFrequency_ReturnsZero()
        {
            Assert.AreEqual(0f, FrameProbe.Span(1000L, 6000L, 0L));
        }

        [Test]
        public void Update_ReportCannotBeWritten_LogsTheErrorAndStaysUnwritten()
        {
            var blocker = Path.Combine(Path.GetTempPath(), "frameprobe-test-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(blocker, string.Empty);
            var host = new GameObject("FrameProbeTest");
            try
            {
                var probe = host.AddComponent<FrameProbe>();
                Field("_path").SetValue(probe, Path.Combine(blocker, "perf.jsonl"));
                var update = typeof(FrameProbe).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(update, "FrameProbe has no Update");
                LogAssert.Expect(LogType.Error, new Regex("^FrameProbe: could not write "));
                Assert.DoesNotThrow(() => update.Invoke(probe, null));
                Assert.IsFalse((bool)Field("_written").GetValue(probe));
                Assert.DoesNotThrow(() => update.Invoke(probe, null));
            }
            finally
            {
                Object.DestroyImmediate(host);
                File.Delete(blocker);
            }
        }

        private static FieldInfo Field(string name)
        {
            var field = typeof(FrameProbe).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "FrameProbe has no field " + name);
            return field;
        }
    }
}
