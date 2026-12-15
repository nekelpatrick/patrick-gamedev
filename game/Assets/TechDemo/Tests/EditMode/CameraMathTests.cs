using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class CameraMathTests
    {
        [Test]
        public void WheelSteps_OneMouseNotch_IsOneStep()
        {
            Assert.AreEqual(1f, CameraMath.WheelSteps(120f), 1e-5f);
            Assert.AreEqual(-2f, CameraMath.WheelSteps(-240f), 1e-5f);
        }

        [Test]
        public void WheelSteps_PrecisionPadDelta_PassesThrough()
        {
            Assert.AreEqual(0.5f, CameraMath.WheelSteps(0.5f), 1e-5f);
        }

        [Test]
        public void WheelSteps_NoScroll_IsZero()
        {
            Assert.AreEqual(0f, CameraMath.WheelSteps(0f));
            Assert.AreEqual(0f, CameraMath.WheelSteps(0.004f));
        }

        [Test]
        public void Zoomed_ScrollUp_MovesCloser()
        {
            Assert.Less(CameraMath.Zoomed(20f, 1f, 0.12f, 10f, 37f), 20f);
        }

        [Test]
        public void Zoomed_ScrollDown_MovesFarther()
        {
            Assert.Greater(CameraMath.Zoomed(20f, -1f, 0.12f, 10f, 37f), 20f);
        }

        [Test]
        public void Zoomed_PastEitherEnd_Clamps()
        {
            Assert.AreEqual(10f, CameraMath.Zoomed(11f, 30f, 0.12f, 10f, 37f), 1e-4f);
            Assert.AreEqual(37f, CameraMath.Zoomed(30f, -30f, 0.12f, 10f, 37f), 1e-4f);
        }

        [Test]
        public void Zoomed_InAndOutOneStep_ReturnsCloseToTheStart()
        {
            var back = CameraMath.Zoomed(CameraMath.Zoomed(20f, 1f, 0.12f, 10f, 37f), -1f, 0.12f, 10f, 37f);
            Assert.AreEqual(20f, back, 0.6f);
        }

        [Test]
        public void ArmyPull_SmallArmy_DoesNotPullBack()
        {
            Assert.AreEqual(0f, CameraMath.ArmyPull(3, 3f, 13f, 0.18f), 1e-5f);
        }

        [Test]
        public void ArmyPull_FullArmy_PullsBackTheWholeShare()
        {
            Assert.AreEqual(0.18f, CameraMath.ArmyPull(20, 3f, 13f, 0.18f), 1e-5f);
        }

        [Test]
        public void Lead_NoInput_StaysCentred()
        {
            Assert.AreEqual(Vector2.zero, CameraMath.Lead(Vector2.zero, Vector2.zero, 1.5f, 1.1f, 2f));
        }

        [Test]
        public void Lead_MoveAndAimTogether_NeverPassesTheCap()
        {
            var lead = CameraMath.Lead(Vector2.right, Vector2.right * 9f, 1.5f, 1.1f, 2f);
            Assert.AreEqual(2f, lead.magnitude, 1e-4f);
            Assert.Greater(lead.x, 0f);
        }

        [Test]
        public void Lead_AimDistance_DoesNotScaleTheLead()
        {
            var near = CameraMath.Lead(Vector2.zero, Vector2.up * 2f, 1.5f, 1.1f, 2f);
            var far = CameraMath.Lead(Vector2.zero, Vector2.up * 20f, 1.5f, 1.1f, 2f);
            Assert.AreEqual(near.magnitude, far.magnitude, 1e-4f);
        }
    }
}
