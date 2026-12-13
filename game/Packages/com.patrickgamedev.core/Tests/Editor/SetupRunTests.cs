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
        private const string OuterPrefix = "Outer: ";
        private const string InnerPrefix = "Inner: ";

        [SetUp]
        public void SetUp()
        {
            CloseOpenRuns();
            SetupLog.Reset(DemoPrefix);
        }

        [TearDown]
        public void TearDown()
        {
            CloseOpenRuns();
        }

        [Test]
        public void Begin_AfterEarlierLog_StartsAtZeroAndLogsStart()
        {
            SetupLog.Reset("Earlier: ");
            SetupLog.Change("one");
            SetupLog.Warn("two");
            LogAssert.Expect(LogType.Log, "DemoSetup: start");
            using var run = SetupRun.Begin(DemoPrefix);
            Assert.AreEqual(0, SetupLog.Changes);
            Assert.AreEqual(0, SetupLog.Warnings);
            Assert.AreEqual(DemoPrefix, SetupLog.Prefix);
            Assert.AreSame(run, SetupLog.Current);
        }

        [Test]
        public void Guard_StepSucceeds_LogsOkAndRecordsNoFailure()
        {
            using var run = SetupRun.Begin(DemoPrefix);
            var calls = 0;
            LogAssert.Expect(LogType.Log, "DemoSetup: Textures ok");
            Assert.IsTrue(run.Guard("Textures", () => calls++));
            Assert.AreEqual(1, calls);
            Assert.AreEqual(0, run.Failures.Count);
        }

        [Test]
        public void Guard_StepThrows_RecordsFailureAndKeepsRunning()
        {
            using var run = SetupRun.Begin(DemoPrefix);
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
            using var run = SetupRun.Begin(DemoPrefix);
            LogAssert.Expect(LogType.Exception, new Regex("first"));
            LogAssert.Expect(LogType.Exception, new Regex("second"));
            run.Guard("First", () => throw new InvalidOperationException("first"));
            run.Guard("Second", () => throw new InvalidOperationException("second"));
            var error = Assert.Throws<InvalidOperationException>(run.End);
            Assert.AreEqual("DemoSetup: failed steps: First, Second", error.Message);
            Assert.IsFalse(run.IsOpen);
            Assert.IsNull(SetupLog.Current);
        }

        [Test]
        public void End_NoFailures_LogsDoneLineWithCounts()
        {
            using var run = SetupRun.Begin(DemoPrefix);
            SetupLog.Change("one");
            SetupLog.Warn("two");
            LogAssert.Expect(LogType.Log, "DemoSetup: done, 1 changes, 1 warnings");
            run.End();
            Assert.AreEqual(1, run.Changes);
            Assert.AreEqual(1, run.Warnings);
        }

        [Test]
        public void End_Twice_Throws()
        {
            using var run = SetupRun.Begin(DemoPrefix);
            run.End();
            Assert.Throws<InvalidOperationException>(run.End);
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
            Assert.IsNull(SetupLog.Current);
        }

        [Test]
        public void ChangesOnSecondRun_InsideARun_KeepsTheRunsEarlierChanges()
        {
            using var run = SetupRun.Begin(OuterPrefix);
            SetupLog.Change("before");
            Assert.AreEqual(1, SetupRun.ChangesOnSecondRun(() => SetupLog.Change("tick")));
            Assert.AreSame(run, SetupLog.Current);
            Assert.AreEqual(OuterPrefix, SetupLog.Prefix);
            Assert.AreEqual(3, run.Changes);
        }

        [Test]
        public void Guard_StepExitsTheGui_LetsTheExceptionThroughWithoutAFailure()
        {
            using var run = SetupRun.Begin(DemoPrefix);
            Assert.Throws<ExitGUIException>(() => run.Guard("Window", GUIUtility.ExitGUI));
            Assert.AreEqual(0, run.Failures.Count);
        }

        [Test]
        public void Begin_InsideARun_KeepsTheOuterPrefixAndCounters()
        {
            using var outer = SetupRun.Begin(OuterPrefix);
            SetupLog.Change("outer change");
            using (var inner = SetupRun.Begin(InnerPrefix))
            {
                Assert.AreEqual(InnerPrefix, SetupLog.Prefix);
                Assert.AreEqual(0, SetupLog.Changes);
                LogAssert.Expect(LogType.Log, "Inner: inner change");
                SetupLog.Change("inner change");
                SetupLog.Warn("inner warning");
                LogAssert.Expect(LogType.Log, "Inner: done, 1 changes, 1 warnings");
                inner.End();
            }
            Assert.AreSame(outer, SetupLog.Current);
            Assert.AreEqual(OuterPrefix, SetupLog.Prefix);
            Assert.AreEqual(2, outer.Changes);
            Assert.AreEqual(1, outer.Warnings);
            LogAssert.Expect(LogType.Log, "Outer: done, 2 changes, 1 warnings");
            outer.End();
        }

        [Test]
        public void End_InnerRunLeftOpen_ClosesItAndLogsWithItsOwnPrefix()
        {
            using var outer = SetupRun.Begin(OuterPrefix);
            var inner = SetupRun.Begin(InnerPrefix);
            SetupLog.Change("inner change");
            LogAssert.Expect(LogType.Log, "Outer: done, 1 changes, 0 warnings");
            outer.End();
            Assert.IsFalse(inner.IsOpen);
            Assert.IsNull(SetupLog.Current);
            Assert.AreEqual(DemoPrefix, SetupLog.Prefix);
        }

        [Test]
        public void Guard_StepLeavesANestedRunOpen_ClosesItAndKeepsTheOuterRun()
        {
            using var outer = SetupRun.Begin(OuterPrefix);
            SetupRun leaked = null;
            LogAssert.Expect(LogType.Log, "Outer: Nested ok");
            Assert.IsTrue(outer.Guard("Nested", () =>
            {
                leaked = SetupRun.Begin(InnerPrefix);
                SetupLog.Change("inner change");
            }));
            Assert.IsFalse(leaked.IsOpen);
            Assert.AreSame(outer, SetupLog.Current);
            Assert.AreEqual(1, outer.Changes);
        }

        [Test]
        public void Guard_NestedRunThrows_ClosesItAndCountsTheWarningOnTheOuterRun()
        {
            using var outer = SetupRun.Begin(OuterPrefix);
            LogAssert.Expect(LogType.Exception, new Regex("nested boom"));
            LogAssert.Expect(LogType.Warning, "Outer: Nested threw InvalidOperationException: nested boom");
            Assert.IsFalse(outer.Guard("Nested", () =>
            {
                SetupRun.Begin(InnerPrefix);
                throw new InvalidOperationException("nested boom");
            }));
            Assert.AreSame(outer, SetupLog.Current);
            Assert.AreEqual(1, outer.Warnings);
            Assert.AreEqual(1, outer.Failures.Count);
        }

        [Test]
        public void Reset_InsideANestedRun_ResetsOnlyThatRun()
        {
            using var outer = SetupRun.Begin(OuterPrefix);
            SetupLog.Change("outer change");
            using (var inner = SetupRun.Begin(InnerPrefix))
            {
                SetupLog.Change("inner change");
                SetupLog.Reset("Fresh: ");
                Assert.AreEqual(0, inner.Changes);
                Assert.AreEqual("Fresh: ", SetupLog.Prefix);
            }
            Assert.AreEqual(OuterPrefix, outer.Prefix);
            Assert.AreEqual(1, outer.Changes);
        }

        [Test]
        public void Dispose_WithoutEnd_ClosesTheRunAndHandsItsCountsToTheLog()
        {
            var run = SetupRun.Begin(OuterPrefix);
            SetupLog.Change("one");
            run.Dispose();
            run.Dispose();
            Assert.IsFalse(run.IsOpen);
            Assert.IsNull(SetupLog.Current);
            Assert.AreEqual(DemoPrefix, SetupLog.Prefix);
            Assert.AreEqual(1, SetupLog.Changes);
        }

        private static void WriteFixture(SetupFieldFixture fixture)
        {
            using var writer = new SerializedFieldWriter(fixture, "Fixture");
            writer.Int("_count", 7);
            writer.Bool("_flag", true);
            writer.Apply();
        }

        private static void CloseOpenRuns()
        {
            while (SetupLog.Current != null)
            {
                SetupLog.Current.Dispose();
            }
        }

        [Test]
        public void Guard_StepLogsAnErrorWithoutThrowing_RecordsAFailure()
        {
            using var run = SetupRun.Begin(DemoPrefix);
            LogAssert.Expect(LogType.Error, "half the textures");
            LogAssert.Expect(LogType.Warning, "DemoSetup: Textures logged 1 errors, the first: half the textures");
            Assert.IsFalse(run.Guard("Textures", () => Debug.LogError("half the textures")));
            Assert.AreEqual(1, run.Failures.Count);
            Assert.AreEqual("Textures", run.Failures[0]);
        }

        [Test]
        public void Guard_StepLogsAWarning_StaysOkAndStopsWatchingAfterIt()
        {
            using var run = SetupRun.Begin(DemoPrefix);
            LogAssert.Expect(LogType.Warning, "only a warning");
            Assert.IsTrue(run.Guard("Textures", () => Debug.LogWarning("only a warning")));
            LogAssert.Expect(LogType.Error, "after the step");
            Debug.LogError("after the step");
            Assert.AreEqual(0, run.Failures.Count);
        }
    }
}
