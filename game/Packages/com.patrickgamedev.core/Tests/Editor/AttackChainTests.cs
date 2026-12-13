using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Tests
{
    public class AttackChainTests
    {
        private const float Frame = 1f / 60f;
        private const float Tolerance = 1e-5f;

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void DestroyCreated()
        {
            for (var i = 0; i < _created.Count; i++)
            {
                Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
        }

        [Test]
        public void Press_BeforeBufferOpens_IsDropped()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Press();
            chain.Tick(0.2f, 0.2f);
            Assert.IsFalse(chain.IsQueued);
            chain.Tick(1.2f, 1f);
            Assert.IsFalse(chain.IsAttacking);
            Assert.AreEqual("start 0, hit 0, end 0", log.Events);
        }

        [Test]
        public void Press_AfterBufferOpens_StartsNextStepWhenCurrentEnds()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Tick(0.7f, 0.7f);
            chain.Press();
            chain.Tick(0.8f, 0.1f);
            Assert.IsTrue(chain.IsQueued);
            Assert.AreEqual(0, chain.Step);
            chain.Tick(1.1f, 0.3f);
            Assert.AreEqual(1, chain.Step);
            Assert.AreEqual(0.1f, chain.StepTime, Tolerance);
            Assert.IsFalse(chain.IsQueued);
            Assert.AreEqual("start 0, hit 0, start 1", log.Events);
        }

        [Test]
        public void Press_WithinGraceAfterStepEnds_ContinuesChain()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Tick(1.1f, 1.1f);
            chain.Press();
            chain.Tick(1.3f, 0.2f);
            Assert.AreEqual(1, chain.Step);
            Assert.AreEqual("start 0, hit 0, end 0, start 1", log.Events);
        }

        [Test]
        public void Press_AfterGraceExpires_RestartsAtFirstStep()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Tick(1.1f, 1.1f);
            chain.Press();
            chain.Tick(1.5f, 0.4f);
            Assert.AreEqual(0, chain.Step);
            Assert.AreEqual("start 0, hit 0, end 0, start 0", log.Events);
        }

        [Test]
        public void LastStep_PressQueued_WrapsToFirstStep()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Press();
            chain.Tick(0.5f, 0.5f);
            chain.Tick(1.1f, 0.6f);
            chain.Press();
            chain.Tick(1.6f, 0.5f);
            chain.Tick(2.2f, 0.6f);
            Assert.IsTrue(chain.IsAttacking);
            Assert.AreEqual(0, chain.Step);
            Assert.AreEqual("start 0, hit 0, start 1, hit 1, start 0", log.Events);
        }

        [Test]
        public void Press_JustAfterLastStepEnds_StartsFirstStep()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Press();
            chain.Tick(0.5f, 0.5f);
            chain.Tick(1.1f, 0.6f);
            chain.Tick(2.2f, 1.1f);
            chain.Press();
            chain.Tick(2.25f, 0.05f);
            Assert.AreEqual(0, chain.Step);
            Assert.AreEqual("start 0, hit 0, start 1, hit 1, end 1, start 0", log.Events);
        }

        [Test]
        public void Press_DuringZeroDeltaTick_IsHeldForNextTick()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(LightLightHeavy(), log);
            var now = 0f;
            chain.Press();
            chain.Tick(now, Frame);
            for (var tick = 1; tick <= 5; tick++)
            {
                now += Frame;
                chain.Tick(now, Frame);
            }
            Assert.AreEqual("start 0, hit 0", log.Events);
            Assert.Less(chain.StepTime, 0.28f * 0.3f);
            chain.Press();
            chain.Tick(now, 0f);
            chain.Tick(now, 0f);
            Assert.IsFalse(chain.IsQueued);
            now += Frame;
            chain.Tick(now, Frame);
            Assert.IsTrue(chain.IsQueued);
        }

        [Test]
        public void Tick_LightStepAtSixtyFps_HitsOnFiveQueuesFromSixChainsOnSeventeen()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(LightLightHeavy(), log);
            var now = 0f;
            chain.Press();
            chain.Tick(now, Frame);
            for (var tick = 1; tick <= 4; tick++)
            {
                now += Frame;
                chain.Tick(now, Frame);
            }
            Assert.AreEqual("start 0", log.Events);
            chain.Press();
            now += Frame;
            chain.Tick(now, Frame);
            Assert.AreEqual("start 0, hit 0", log.Events);
            Assert.IsFalse(chain.IsQueued);
            chain.Press();
            now += Frame;
            chain.Tick(now, Frame);
            Assert.IsTrue(chain.IsQueued);
            for (var tick = 7; tick <= 16; tick++)
            {
                now += Frame;
                chain.Tick(now, Frame);
            }
            Assert.AreEqual(0, chain.Step);
            now += Frame;
            chain.Tick(now, Frame);
            Assert.AreEqual(1, chain.Step);
            Assert.AreEqual("start 0, hit 0, start 1", log.Events);
        }

        [Test]
        public void Tick_OneTickCrossesHitAndEnd_ReportsHitBeforeNextStep()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Press();
            chain.Tick(0.4f, 0.4f);
            Assert.AreEqual("start 0", log.Events);
            chain.Tick(1.2f, 0.8f);
            Assert.AreEqual("start 0, hit 0, start 1", log.Events);
        }

        [Test]
        public void Tick_HitchCrossesQueuedStepEnd_CarriesTheRestIntoTheNextStep()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Press();
            chain.Tick(0.5f, 0.5f);
            chain.Tick(1.25f, 0.75f);
            Assert.AreEqual(1, chain.Step);
            Assert.AreEqual(1f, log.PreviousStepDeltaSum, Tolerance);
            Assert.AreEqual(0.25f, chain.StepTime, Tolerance);
            Assert.AreEqual(0.25f, log.StepDeltaSum, Tolerance);
        }

        [Test]
        public void Tick_HitchPastStepEnd_GraceCountsFromTheStepEnd()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Tick(1.3f, 1.3f);
            chain.Press();
            chain.Tick(1.4f, 0.1f);
            Assert.AreEqual(0, chain.Step);
            Assert.AreEqual("start 0, hit 0, end 0, start 0", log.Events);
        }

        [Test]
        public void StepTick_EveryLiveTick_ReportsTheRunningStepBeforeItEnds()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            Assert.AreEqual(0, log.StepTicks);
            Assert.AreEqual(0f, chain.StepTime);
            chain.Tick(0f, 0f);
            Assert.AreEqual(0, log.StepTicks);
            chain.Press();
            chain.Tick(0.5f, 0.5f);
            Assert.AreEqual(1, log.StepTicks);
            Assert.AreEqual(0, log.LastTickStep);
            Assert.AreEqual(0.5f, log.LastStepTime);
            Assert.AreEqual(0.5f, log.LastDeltaTime);
            chain.Tick(1.1f, 0.6f);
            Assert.AreEqual(3, log.StepTicks);
            Assert.AreEqual(1f, log.PreviousStepDeltaSum, Tolerance);
            Assert.AreEqual(1, log.LastTickStep);
            Assert.AreEqual(0.1f, log.LastStepTime, Tolerance);
            Assert.AreEqual(1, chain.Step);
        }

        [Test]
        public void StepTick_StepStartedEachWay_DeltaTimesSumToStepTime()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(0.28f, 0.08f), Timed(0.28f, 0.08f)), log);
            var now = 0f;
            chain.Press();
            chain.Tick(now, Frame);
            var fromPress = TickUntilIdle(chain, ref now);
            Assert.AreEqual(fromPress, log.StepDeltaSum);
            chain.Press();
            for (var tick = 0; tick < 10; tick++)
            {
                now += Frame;
                chain.Tick(now, Frame);
            }
            chain.Press();
            var fromQueue = TickUntilIdle(chain, ref now);
            Assert.AreEqual(fromQueue, log.StepDeltaSum);
            Assert.AreEqual("start 0, hit 0, end 0, start 1, hit 1, start 0, hit 0, end 0", log.Events);
            chain.StartStep(0);
            var fromStartStep = TickUntilIdle(chain, ref now);
            Assert.AreEqual(fromStartStep, log.StepDeltaSum);
            Assert.AreEqual(fromPress, fromQueue);
            Assert.AreEqual(fromPress, fromStartStep);
        }

        [Test]
        public void HitFrame_ZeroHitAt_FiresInTheFirstTickThatAdvancesTheStep()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(0.28f, 0f), Timed(0.28f, 0f)), log);
            var now = 0f;
            chain.Press();
            chain.Tick(now, Frame);
            Assert.AreEqual("start 0", log.Events);
            now += Frame;
            chain.Tick(now, Frame);
            Assert.AreEqual("start 0, hit 0", log.Events);
            for (var tick = 0; tick < 6; tick++)
            {
                now += Frame;
                chain.Tick(now, Frame);
            }
            chain.Press();
            for (var tick = 0; tick < 20 && chain.Step == 0; tick++)
            {
                now += Frame;
                chain.Tick(now, Frame);
            }
            Assert.AreEqual(1, chain.Step);
            Assert.AreEqual("start 0, hit 0, start 1, hit 1", log.Events);
            now += Frame;
            chain.Tick(now, Frame);
            Assert.AreEqual("start 0, hit 0, start 1, hit 1", log.Events);
        }

        [Test]
        public void Cancel_MidStep_ForgetsPressesAndOpensNoGrace()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Press();
            chain.Tick(0.5f, 0.5f);
            Assert.IsTrue(chain.IsQueued);
            chain.Press();
            chain.Cancel();
            Assert.IsFalse(chain.IsAttacking);
            Assert.IsFalse(chain.IsQueued);
            chain.Tick(2f, 1.5f);
            Assert.AreEqual("start 0", log.Events);
            chain.Press();
            chain.Tick(2.1f, 0.1f);
            Assert.AreEqual(0, chain.Step);
            Assert.AreEqual("start 0, start 0", log.Events);
        }

        [Test]
        public void Cancel_InsideOpenGrace_NextPressRetriesCancelledStep()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Tick(1.1f, 1.1f);
            chain.Press();
            chain.Tick(1.2f, 0.1f);
            chain.Cancel();
            chain.Press();
            chain.Tick(1.3f, 0.1f);
            Assert.AreEqual(1, chain.Step);
            Assert.AreEqual("start 0, hit 0, end 0, start 1, start 1", log.Events);
        }

        [Test]
        public void StartStep_PastLastIndex_StartsLastStep()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f), Timed(2f, 1f)), log);
            chain.StartStep(7);
            Assert.IsTrue(chain.IsAttacking);
            Assert.AreEqual(2, chain.Step);
            Assert.AreEqual(0, log.StepTicks);
            Assert.AreEqual("start 2", log.Events);
        }

        [Test]
        public void StartStep_WithHeldPress_ConsumesIt()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            chain.Press();
            chain.StartStep(0);
            chain.Tick(0.5f, 0.5f);
            Assert.IsFalse(chain.IsQueued);
            Assert.AreEqual("start 0", log.Events);
        }

        [Test]
        public void Reset_WithAnotherTable_StartsItsFirstStepWithoutGrace()
        {
            var log = new AttackChainLog();
            var first = Steps(Timed(1f, 0.6f), Timed(1f, 0.6f));
            var second = Steps(Timed(0.5f, 0.2f), Timed(0.5f, 0.2f));
            var chain = new AttackChain(first, log);
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Tick(1.1f, 1.1f);
            chain.Reset(second);
            chain.Press();
            chain.Tick(1.2f, 0.1f);
            Assert.AreSame(second, chain.Data);
            Assert.AreEqual(0, chain.Step);
            chain.Tick(1.75f, 0.55f);
            Assert.IsFalse(chain.IsAttacking);
            Assert.AreEqual("start 0, hit 0, end 0, start 0, hit 0, end 0", log.Events);
        }

        [Test]
        public void HitFrame_HandlerCancelsChain_NothingElseFollowsThatTick()
        {
            var log = new AttackChainLog();
            var chain = new AttackChain(Steps(Timed(1f, 0.6f), Timed(1f, 0.6f)), log);
            log.CancelOnHit = chain;
            chain.Press();
            chain.Tick(0f, 0.1f);
            chain.Press();
            chain.Tick(0.4f, 0.4f);
            chain.Tick(2f, 1.6f);
            Assert.IsFalse(chain.IsAttacking);
            Assert.AreEqual("start 0, hit 0", log.Events);
        }

        [Test]
        public void Constructor_NoStepsOrNoHandler_Throws()
        {
            var empty = Track(ScriptableObject.CreateInstance<AttackStepData>());
            Assert.Throws<ArgumentException>(() => new AttackChain(null, new AttackChainLog()));
            Assert.Throws<ArgumentException>(() => new AttackChain(empty, new AttackChainLog()));
            Assert.Throws<ArgumentNullException>(() => new AttackChain(Steps(Timed(1f, 0.6f)), null));
        }

        private AttackStepData Steps(params AttackStep[] steps)
        {
            return Track(AttackStepData.Create(0.3f, 0.32f, steps));
        }

        private AttackStepData LightLightHeavy()
        {
            var light = new AttackStep(0.28f, 0.08f);
            var heavy = new AttackStep(0.46f, 0.16f);
            return Track(AttackStepData.Create(0.3f, 0.32f, light, light, heavy));
        }

        private T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        private static AttackStep Timed(float duration, float hitAt)
        {
            return new AttackStep(duration, hitAt);
        }

        private static float TickUntilIdle(AttackChain chain, ref float now)
        {
            for (var tick = 0; tick < 100 && chain.IsAttacking; tick++)
            {
                now += Frame;
                chain.Tick(now, Frame);
            }
            return chain.StepTime;
        }
    }
}
