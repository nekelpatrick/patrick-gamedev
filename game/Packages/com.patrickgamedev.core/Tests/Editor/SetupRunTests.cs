using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PatrickGamedev.Core.Editor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Tests
{
    public class SetupRunTests
    {
        private const string DemoPrefix = "DemoSetup: ";

        [SetUp]
        public void SetUp()
        {
            SetupLog.Reset(DemoPrefix);
        }

        [Test]
        public void Begin_AfterEarlierRun_ResetsCountersAndLogsStart()
        {
            SetupLog.Reset("Earlier: ");
            SetupLog.Change("one");
            SetupLog.Warn("two");
            LogAssert.Expect(LogType.Log, "DemoSetup: start");
            SetupRun.Begin(DemoPrefix);
            Assert.AreEqual(0, SetupLog.Changes);
            Assert.AreEqual(0, SetupLog.Warnings);
            Assert.AreEqual(DemoPrefix, SetupLog.Prefix);
        }

        [Test]
        public void Guard_StepSucceeds_LogsOkAndRecordsNoFailure()
        {
            var run = SetupRun.Begin(DemoPrefix);
            var calls = 0;
            LogAssert.Expect(LogType.Log, "DemoSetup: Textures ok");
            Assert.IsTrue(run.Guard("Textures", () => calls++));
            Assert.AreEqual(1, calls);
            Assert.AreEqual(0, run.Failures.Count);
        }

        [Test]
        public void Guard_StepThrows_RecordsFailureAndKeepsRunning()
        {
            var run = SetupRun.Begin(DemoPrefix);
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            LogAssert.Expect(LogType.Warning, "DemoSetup: Textures threw InvalidOperationException: boom");
            Assert.IsFalse(run.Guard("Textures", () => throw new InvalidOperationException("boom")));
            Assert.IsTrue(run.Guard("Materials", () => { }));
            Assert.AreEqual(1, run.Failures.Count);
            Assert.AreEqual("Textures", run.Failures[0]);
            Assert.AreEqual(1, SetupLog.Warnings);
        }

        [Test]
        public void End_FailedSteps_ThrowsWithPrefixAndLabels()
        {
            var run = SetupRun.Begin(DemoPrefix);
            LogAssert.Expect(LogType.Exception, new Regex("first"));
            LogAssert.Expect(LogType.Exception, new Regex("second"));
            run.Guard("First", () => throw new InvalidOperationException("first"));
            run.Guard("Second", () => throw new InvalidOperationException("second"));
            var error = Assert.Throws<InvalidOperationException>(run.End);
            Assert.AreEqual("DemoSetup: failed steps: First, Second", error.Message);
        }

        [Test]
        public void End_NoFailures_LogsDoneLineWithCounts()
        {
            var run = SetupRun.Begin(DemoPrefix);
            SetupLog.Change("one");
            SetupLog.Warn("two");
            LogAssert.Expect(LogType.Log, "DemoSetup: done, 1 changes, 1 warnings");
            run.End();
        }

        [Test]
        public void ChangesOnSecondRun_StepWritesSameValues_ReturnsZero()
        {
            var fixture = ScriptableObject.CreateInstance<SetupFieldFixture>();
            try
            {
                Assert.AreEqual(0, SetupRun.ChangesOnSecondRun(() => WriteFixture(fixture)));
                Assert.AreEqual(7, fixture.Count);
                Assert.IsTrue(fixture.Flag);
            }
            finally
            {
                Object.DestroyImmediate(fixture);
            }
        }

        [Test]
        public void ChangesOnSecondRun_StepChangesEveryRun_CountsSecondRunOnly()
        {
            Assert.AreEqual(1, SetupRun.ChangesOnSecondRun(() => SetupLog.Change("tick")));
        }

        [Test]
        public void Guard_StepExitsTheGui_LetsTheExceptionThroughWithoutAFailure()
        {
            var run = SetupRun.Begin(DemoPrefix);
            Assert.Throws<ExitGUIException>(() => run.Guard("Window", GUIUtility.ExitGUI));
            Assert.AreEqual(0, run.Failures.Count);
        }

        private static void WriteFixture(SetupFieldFixture fixture)
        {
            var writer = new SerializedFieldWriter(fixture, "Fixture");
            writer.Int("_count", 7);
            writer.Bool("_flag", true);
            writer.Apply();
        }
    }
}
