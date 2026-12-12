using NUnit.Framework;
using PatrickGamedev.Core.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PatrickGamedev.Core.Tests
{
    public class SetupLogTests
    {
        private const string DemoPrefix = "DemoSetup: ";

        [SetUp]
        public void SetUp()
        {
            SetupLog.Reset(DemoPrefix);
        }

        [Test]
        public void Change_DemoPrefix_LogsPrefixedLineAndCountsOne()
        {
            LogAssert.Expect(LogType.Log, "DemoSetup: created folder Assets/Generated");
            SetupLog.Change("created folder Assets/Generated");
            Assert.AreEqual(1, SetupLog.Changes);
            Assert.AreEqual(0, SetupLog.Warnings);
        }

        [Test]
        public void Warn_AnyMessage_LogsWarningAndCountsOne()
        {
            LogAssert.Expect(LogType.Warning, "DemoSetup: shader not found, materials skipped");
            SetupLog.Warn("shader not found, materials skipped");
            Assert.AreEqual(1, SetupLog.Warnings);
            Assert.AreEqual(0, SetupLog.Changes);
        }

        [Test]
        public void Info_AnyMessage_LeavesCountersAtZero()
        {
            LogAssert.Expect(LogType.Log, "DemoSetup: build list unchanged");
            SetupLog.Info("build list unchanged");
            Assert.AreEqual(0, SetupLog.Changes);
            Assert.AreEqual(0, SetupLog.Warnings);
        }

        [Test]
        public void Reset_AfterChangesAndWarnings_ZeroesCountersAndTakesPrefix()
        {
            SetupLog.Change("one");
            SetupLog.Warn("two");
            SetupLog.Reset("Next: ");
            Assert.AreEqual(0, SetupLog.Changes);
            Assert.AreEqual(0, SetupLog.Warnings);
            Assert.AreEqual("Next: ", SetupLog.Prefix);
        }

        [Test]
        public void Ensure_AlreadyRight_SkipsFixAndCountsNothing()
        {
            var fixes = 0;
            Assert.IsFalse(SetupLog.Ensure(true, "fog on", () => fixes++));
            Assert.AreEqual(0, fixes);
            Assert.AreEqual(0, SetupLog.Changes);
        }

        [Test]
        public void Ensure_NotRight_RunsFixAndLogsLabelAsChange()
        {
            var fixes = 0;
            LogAssert.Expect(LogType.Log, "DemoSetup: scene render settings: fog on");
            Assert.IsTrue(SetupLog.Ensure(false, "scene render settings: fog on", () => fixes++));
            Assert.AreEqual(1, fixes);
            Assert.AreEqual(1, SetupLog.Changes);
        }
    }
}
