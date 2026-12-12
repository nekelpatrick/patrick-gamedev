using System;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class SlowMotionStackTests
    {
        [Test]
        public void Evaluate_NoRequests_IsOne()
        {
            var stack = new SlowMotionStack(4);
            Assert.AreEqual(1f, stack.Evaluate(3f));
            Assert.IsFalse(stack.IsActive(3f));
            Assert.AreEqual(4, stack.Capacity);
        }

        [Test]
        public void Evaluate_InsideARequest_ReturnsItsScale()
        {
            var stack = new SlowMotionStack(4);
            Assert.IsTrue(stack.Request(0.3f, 1f, 0f, 0f));
            Assert.AreEqual(0.3f, stack.Evaluate(0f));
            Assert.AreEqual(0.3f, stack.Evaluate(0.99f));
            Assert.IsTrue(stack.IsActive(0.5f));
        }

        [Test]
        public void Evaluate_AtTheEnd_IsOne()
        {
            var stack = new SlowMotionStack(4);
            stack.Request(0.3f, 1f, 0f, 0f);
            Assert.AreEqual(1f, stack.Evaluate(1f));
            Assert.IsFalse(stack.IsActive(1f));
        }

        [Test]
        public void Evaluate_OverlappingRequests_TakesTheSlowest()
        {
            var stack = new SlowMotionStack(4);
            stack.Request(0.5f, 2f, 0f, 0f);
            stack.Request(0.2f, 1f, 0f, 0f);
            Assert.AreEqual(2, stack.ActiveCount(0.5f));
            Assert.AreEqual(0.2f, stack.Evaluate(0.5f));
            Assert.AreEqual(0.5f, stack.Evaluate(1.5f));
        }

        [Test]
        public void Evaluate_InsideTheRampOut_EasesBackTowardOne()
        {
            var stack = new SlowMotionStack(4);
            stack.Request(0.2f, 1f, 0.4f, 0f);
            Assert.AreEqual(0.2f, stack.Evaluate(0.6f), 0.0001f);
            Assert.AreEqual(0.6f, stack.Evaluate(0.8f), 0.0001f);
            Assert.Greater(stack.Evaluate(0.95f), 0.9f);
            Assert.Less(stack.Evaluate(0.95f), 1f);
        }

        [Test]
        public void Evaluate_ClockWentBackwards_IgnoresRequestsFromLater()
        {
            var stack = new SlowMotionStack(2);
            Assert.IsTrue(stack.Request(0.2f, 1f, 0f, 10f));
            Assert.AreEqual(0.2f, stack.Evaluate(10.5f));
            Assert.AreEqual(1f, stack.Evaluate(2f));
            Assert.IsFalse(stack.IsActive(2f));
        }

        [Test]
        public void Request_RampLongerThanTheRequest_IsCappedToIt()
        {
            var stack = new SlowMotionStack(4);
            stack.Request(0.2f, 0.5f, 2f, 0f);
            Assert.AreEqual(0.2f, stack.Evaluate(0f), 0.0001f);
            Assert.AreEqual(0.6f, stack.Evaluate(0.25f), 0.0001f);
        }

        [Test]
        public void Request_SameScaleWhileActive_ExtendsTheSameSlot()
        {
            var stack = new SlowMotionStack(4);
            stack.Request(0.4f, 1f, 0f, 0f);
            Assert.IsTrue(stack.Request(0.4f, 1f, 0f, 0.5f));
            Assert.AreEqual(1, stack.ActiveCount(0.6f));
            Assert.AreEqual(0.4f, stack.Evaluate(1.2f));
            Assert.AreEqual(1f, stack.Evaluate(1.5f));
        }

        [Test]
        public void Request_SameScaleButShorter_DoesNotShorten()
        {
            var stack = new SlowMotionStack(4);
            stack.Request(0.4f, 2f, 0f, 0f);
            Assert.IsTrue(stack.Request(0.4f, 0.1f, 0.1f, 0.5f));
            Assert.AreEqual(0.4f, stack.Evaluate(1.5f));
        }

        [Test]
        public void Request_SameScaleEndingLater_TakesTheLaterRampOut()
        {
            var stack = new SlowMotionStack(4);
            stack.Request(0.4f, 1f, 0f, 0f);
            stack.Request(0.4f, 1f, 0.5f, 0.5f);
            Assert.AreEqual(0.7f, stack.Evaluate(1.25f), 0.0001f);
        }

        [Test]
        public void Request_ZeroOrNegativeSeconds_IsIgnored()
        {
            var stack = new SlowMotionStack(4);
            Assert.IsFalse(stack.Request(0.3f, 0f, 0f, 0f));
            Assert.IsFalse(stack.Request(0.3f, -1f, 0f, 0f));
            Assert.IsFalse(stack.IsActive(0f));
        }

        [Test]
        public void Request_ScaleOfOneOrMoreOrNaN_IsIgnored()
        {
            var stack = new SlowMotionStack(1);
            Assert.IsFalse(stack.Request(1f, 1f, 0f, 0f));
            Assert.IsFalse(stack.Request(2f, 1f, 0f, 0f));
            Assert.IsFalse(stack.Request(float.NaN, 1f, 0f, 0f));
            Assert.AreEqual(0, stack.ActiveCount(0.5f));
        }

        [Test]
        public void Request_NegativeScale_ClampsToAFullStop()
        {
            var stack = new SlowMotionStack(2);
            stack.Request(-0.5f, 1f, 0f, 0f);
            Assert.AreEqual(0f, stack.Evaluate(0.5f));
        }

        [Test]
        public void Request_NonFiniteTime_IsIgnoredAndKeepsTheActiveRequest()
        {
            var stack = new SlowMotionStack(1);
            Assert.IsTrue(stack.Request(0.5f, 5f, 0f, 0f));
            Assert.IsFalse(stack.Request(0.3f, 1f, 0f, double.NaN));
            Assert.IsFalse(stack.Request(0.3f, 1f, 0f, double.PositiveInfinity));
            Assert.IsFalse(stack.Request(0.3f, 1f, 0f, double.NegativeInfinity));
            Assert.AreEqual(1, stack.ActiveCount(1f));
            Assert.AreEqual(0.5f, stack.Evaluate(1f));
        }

        [Test]
        public void Request_LongUptime_KeepsAShortRequest()
        {
            var stack = new SlowMotionStack(1);
            Assert.IsTrue(stack.Request(0.5f, 0.05f, 0f, 1048576.0));
            Assert.AreEqual(0.5f, stack.Evaluate(1048576.025));
            Assert.AreEqual(1f, stack.Evaluate(1048576.06));
        }

        [Test]
        public void Request_CapacityReached_ReplacesTheRequestEndingSoonest()
        {
            var stack = new SlowMotionStack(2);
            stack.Request(0.5f, 3f, 0f, 0f);
            stack.Request(0.6f, 1f, 0f, 0f);
            Assert.IsTrue(stack.Request(0.3f, 2f, 0f, 0f));
            Assert.AreEqual(2, stack.ActiveCount(0.5f));
            Assert.AreEqual(0.3f, stack.Evaluate(1.5f));
            Assert.AreEqual(0.5f, stack.Evaluate(2.5f));
        }

        [Test]
        public void Request_SlotFromBeforeTheClockWentBack_IsReused()
        {
            var stack = new SlowMotionStack(1);
            Assert.IsTrue(stack.Request(0.2f, 5f, 0f, 10f));
            Assert.AreEqual(0.2f, stack.Evaluate(12f));
            Assert.IsTrue(stack.Request(0.5f, 1f, 0f, 2f));
            Assert.AreEqual(0.5f, stack.Evaluate(2.5f));
            Assert.AreEqual(1f, stack.Evaluate(12f));
        }

        [Test]
        public void Constructor_CapacityBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlowMotionStack(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlowMotionStack(-3));
        }

        [Test]
        public void Clear_ActiveRequests_ReturnsToOne()
        {
            var stack = new SlowMotionStack(2);
            stack.Request(0.2f, 5f, 0f, 0f);
            stack.Request(0.4f, 5f, 0f, 0f);
            stack.Clear();
            Assert.AreEqual(1f, stack.Evaluate(1f));
            Assert.AreEqual(0, stack.ActiveCount(1f));
        }
    }
}
