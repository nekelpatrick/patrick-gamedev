using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class CriticalSpringTests
    {
        private const float Frame = 1f / 60f;

        [Test]
        public void Step_ValueAtTargetWithZeroVelocity_StaysAtTarget()
        {
            var value = 3.7f;
            var velocity = 0f;
            for (var i = 0; i < 100; i++)
            {
                CriticalSpring.Step(ref value, ref velocity, 3.7f, 10f, Frame);
            }
            Assert.AreEqual(3.7f, value);
            Assert.AreEqual(0f, velocity);
        }

        [Test]
        public void Step_ReleasedFromRest_NeverCrossesTarget()
        {
            var deltaTimes = new[] { 1f / 240f, Frame, 0.1f };
            foreach (var deltaTime in deltaTimes)
            {
                var value = 1f;
                var velocity = 0f;
                var steps = Mathf.CeilToInt(2f / deltaTime);
                for (var i = 0; i < steps; i++)
                {
                    var previous = value;
                    CriticalSpring.Step(ref value, ref velocity, 0f, 16f, deltaTime);
                    Assert.GreaterOrEqual(value, 0f);
                    Assert.LessOrEqual(value, previous);
                }
            }
        }

        [Test]
        public void Step_TwoHalfSteps_MatchOneFullStep()
        {
            var fullValue = 1f;
            var fullVelocity = -2f;
            CriticalSpring.Step(ref fullValue, ref fullVelocity, 0.25f, 8f, 0.1f);
            var halfValue = 1f;
            var halfVelocity = -2f;
            CriticalSpring.Step(ref halfValue, ref halfVelocity, 0.25f, 8f, 0.05f);
            CriticalSpring.Step(ref halfValue, ref halfVelocity, 0.25f, 8f, 0.05f);
            Assert.AreEqual(fullValue, halfValue, 1e-6f);
            Assert.AreEqual(fullVelocity, halfVelocity, 1e-5f);
        }

        [Test]
        public void Step_ManyFrames_ConvergesToTarget()
        {
            var value = 5f;
            var velocity = 3f;
            for (var i = 0; i < 600; i++)
            {
                CriticalSpring.Step(ref value, ref velocity, 2f, 6f, Frame);
            }
            Assert.AreEqual(2f, value, 1e-5f);
            Assert.AreEqual(0f, velocity, 1e-4f);
        }

        [Test]
        public void Step_HugeDeltaTime_LandsOnTargetAtRest()
        {
            var value = 3f;
            var velocity = -50f;
            CriticalSpring.Step(ref value, ref velocity, 1f, 16f, 100f);
            Assert.AreEqual(1f, value);
            Assert.AreEqual(0f, velocity);
        }

        [Test]
        public void Step_NonPositiveFrequencyOrDeltaTime_LeavesStateUntouched()
        {
            var value = 1.5f;
            var velocity = 2f;
            CriticalSpring.Step(ref value, ref velocity, 0f, 0f, Frame);
            CriticalSpring.Step(ref value, ref velocity, 0f, -3f, Frame);
            CriticalSpring.Step(ref value, ref velocity, 0f, 8f, 0f);
            CriticalSpring.Step(ref value, ref velocity, 0f, 8f, -Frame);
            Assert.AreEqual(1.5f, value);
            Assert.AreEqual(2f, velocity);
            var value2 = new Vector2(1f, 2f);
            var velocity2 = new Vector2(3f, 4f);
            CriticalSpring.Step(ref value2, ref velocity2, Vector2.zero, 0f, Frame);
            CriticalSpring.Step(ref value2, ref velocity2, Vector2.zero, 8f, 0f);
            Assert.AreEqual(new Vector2(1f, 2f), value2);
            Assert.AreEqual(new Vector2(3f, 4f), velocity2);
            var value3 = new Vector3(1f, 2f, 3f);
            var velocity3 = new Vector3(4f, 5f, 6f);
            CriticalSpring.Step(ref value3, ref velocity3, Vector3.zero, 0f, Frame);
            CriticalSpring.Step(ref value3, ref velocity3, Vector3.zero, 8f, 0f);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), value3);
            Assert.AreEqual(new Vector3(4f, 5f, 6f), velocity3);
        }

        [Test]
        public void Step_Vector2_MatchesFloatStepOnEachAxis()
        {
            var value = new Vector2(4f, -1f);
            var velocity = new Vector2(-3f, 6f);
            var target = new Vector2(0.5f, 2f);
            var x = value.x;
            var velocityX = velocity.x;
            var y = value.y;
            var velocityY = velocity.y;
            for (var i = 0; i < 30; i++)
            {
                CriticalSpring.Step(ref value, ref velocity, target, 9f, Frame);
                CriticalSpring.Step(ref x, ref velocityX, target.x, 9f, Frame);
                CriticalSpring.Step(ref y, ref velocityY, target.y, 9f, Frame);
                Assert.AreEqual(x, value.x, 1e-5f);
                Assert.AreEqual(y, value.y, 1e-5f);
                Assert.AreEqual(velocityX, velocity.x, 1e-4f);
                Assert.AreEqual(velocityY, velocity.y, 1e-4f);
            }
        }

        [Test]
        public void Step_Vector3_MatchesFloatStepOnEachAxis()
        {
            var value = new Vector3(4f, -1f, 0.25f);
            var velocity = new Vector3(-3f, 6f, 10f);
            var target = new Vector3(0.5f, 2f, -7f);
            var x = value.x;
            var velocityX = velocity.x;
            var y = value.y;
            var velocityY = velocity.y;
            var z = value.z;
            var velocityZ = velocity.z;
            for (var i = 0; i < 30; i++)
            {
                CriticalSpring.Step(ref value, ref velocity, target, 9f, Frame);
                CriticalSpring.Step(ref x, ref velocityX, target.x, 9f, Frame);
                CriticalSpring.Step(ref y, ref velocityY, target.y, 9f, Frame);
                CriticalSpring.Step(ref z, ref velocityZ, target.z, 9f, Frame);
                Assert.AreEqual(x, value.x, 1e-5f);
                Assert.AreEqual(y, value.y, 1e-5f);
                Assert.AreEqual(z, value.z, 1e-5f);
                Assert.AreEqual(velocityX, velocity.x, 1e-4f);
                Assert.AreEqual(velocityY, velocity.y, 1e-4f);
                Assert.AreEqual(velocityZ, velocity.z, 1e-4f);
            }
        }

        [Test]
        public void ImpulseForPeak_KickFromRest_PeakOffsetEqualsRequestedPeak()
        {
            var deltaTime = 1f / (16f * 64f);
            var value = 0f;
            var velocity = CriticalSpring.ImpulseForPeak(1.2f, 16f);
            var peak = 0f;
            for (var i = 0; i < 256; i++)
            {
                CriticalSpring.Step(ref value, ref velocity, 0f, 16f, deltaTime);
                peak = Mathf.Max(peak, value);
            }
            Assert.AreEqual(1.2f, peak, 1e-4f);
        }

        [Test]
        public void ImpulseForPeak_UnitPeakAndFrequency_ReturnsDemoConstant()
        {
            Assert.AreEqual(2.7182817f, CriticalSpring.ImpulseForPeak(1f, 1f));
        }

        [Test]
        public void Step_DemoCameraKickAtSixtyFps_MatchesDemoFrames()
        {
            var value = 0f;
            var velocity = CriticalSpring.ImpulseForPeak(1.2f, 16f);
            Assert.AreEqual(52.191013f, velocity, 1e-5f);
            CriticalSpring.Step(ref value, ref velocity, 0f, 16f, Frame);
            Assert.AreEqual(0.66624296f, value, 1e-5f);
            Assert.AreEqual(29.314686f, velocity, 1e-4f);
            for (var i = 0; i < 3; i++)
            {
                CriticalSpring.Step(ref value, ref velocity, 0f, 16f, Frame);
            }
            Assert.AreEqual(1.197449f, value, 1e-5f);
            Assert.AreEqual(-1.19745f, velocity, 1e-4f);
        }
    }
}
