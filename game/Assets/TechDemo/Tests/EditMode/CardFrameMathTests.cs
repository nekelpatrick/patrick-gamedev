using NUnit.Framework;

namespace TechDemo.Tests
{
    public class CardFrameMathTests
    {
        private const float Tolerance = 0.0001f;
        private const float StrikeLead = 0.22f;
        private const float StrikeRecover = 0.16f;

        [Test]
        public void Flip_FacingScreenLeft_MirrorsTheCard()
        {
            Assert.AreEqual(-1f, CardFrameMath.FlipScale(-1f, -1f, 0.03f), Tolerance);
        }

        [Test]
        public void Flip_FacingScreenRight_KeepsTheArtAsPainted()
        {
            Assert.AreEqual(1f, CardFrameMath.FlipScale(1f, 1f, 0.03f), Tolerance);
        }

        [Test]
        public void Flip_MidTurn_KeepsASliverOnTheTargetSide()
        {
            Assert.AreEqual(-0.03f, CardFrameMath.FlipScale(0f, -1f, 0.03f), Tolerance);
            Assert.AreEqual(0.03f, CardFrameMath.FlipScale(0.001f, 1f, 0.03f), Tolerance);
        }

        [Test]
        public void StrikePose_AtTheImpact_MapsToThePoseLungePeak()
        {
            Assert.AreEqual(0.14f, CardFrameMath.StrikePoseTime(StrikeLead, StrikeLead, StrikeRecover, 0.14f, 0.2f), Tolerance);
        }

        [Test]
        public void StrikePose_EndOfTheRecovery_MapsToThePoseEnd()
        {
            Assert.AreEqual(0.34f, CardFrameMath.StrikePoseTime(StrikeLead + StrikeRecover, StrikeLead, StrikeRecover, 0.14f, 0.2f), Tolerance);
        }

        [Test]
        public void Walking_SpeedBetweenThresholds_KeepsTheCurrentState()
        {
            Assert.IsTrue(CardFrameMath.Walking(true, 0.3f, 0.45f, 0.2f));
            Assert.IsFalse(CardFrameMath.Walking(false, 0.3f, 0.45f, 0.2f));
        }

        [Test]
        public void Walking_SpeedPastAThreshold_SwitchesState()
        {
            Assert.IsTrue(CardFrameMath.Walking(false, 0.5f, 0.45f, 0.2f));
            Assert.IsFalse(CardFrameMath.Walking(true, 0.1f, 0.45f, 0.2f));
        }
    }
}
