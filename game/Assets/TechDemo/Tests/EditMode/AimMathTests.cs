using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class AimMathTests
    {
        private static readonly float Cone = Mathf.Cos(75f * Mathf.Deg2Rad);

        [Test]
        public void Score_TargetBehind_IsRejected()
        {
            Assert.Less(AimMath.Score(new Vector2(-2f, 0f), Vector2.right, 4f, Cone), 0f);
        }

        [Test]
        public void Score_TargetOutOfReach_IsRejected()
        {
            Assert.Less(AimMath.Score(new Vector2(4.5f, 0f), Vector2.right, 4f, Cone), 0f);
        }

        [Test]
        public void Score_NearerTargetAhead_BeatsFartherTargetAhead()
        {
            var near = AimMath.Score(new Vector2(1.5f, 0f), Vector2.right, 4f, Cone);
            var far = AimMath.Score(new Vector2(3f, 0f), Vector2.right, 4f, Cone);
            Assert.Less(near, far);
        }

        [Test]
        public void Score_SameDistanceOffToTheSide_LosesToStraightAhead()
        {
            var ahead = AimMath.Score(new Vector2(2f, 0f), Vector2.right, 4f, Cone);
            var side = AimMath.Score(new Vector2(2f, 2f).normalized * 2f, Vector2.right, 4f, Cone);
            Assert.Less(ahead, side);
        }

        [Test]
        public void Score_TargetOnTop_ScoresBest()
        {
            Assert.AreEqual(0f, AimMath.Score(Vector2.zero, Vector2.right, 4f, Cone));
        }

        [Test]
        public void Buffered_PressWithinTheWindow_IsKept()
        {
            Assert.IsTrue(AimMath.Buffered(1f, 1.14f, 0.15f));
        }

        [Test]
        public void Buffered_PressPastTheWindow_IsDropped()
        {
            Assert.IsFalse(AimMath.Buffered(1f, 1.16f, 0.15f));
        }

        [Test]
        public void Buffered_NoPress_IsDropped()
        {
            Assert.IsFalse(AimMath.Buffered(float.NegativeInfinity, 3f, 0.15f));
        }

        [Test]
        public void CancelAt_LightSwing_OpensAfterTheHitAndBeforeTheEnd()
        {
            var at = AimMath.CancelAt(0.08f, 0.28f, 0.1f, 0.65f);
            Assert.Greater(at, 0.08f);
            Assert.Less(at, 0.28f);
        }

        [Test]
        public void CancelAt_LateHit_NeverPassesTheSwing()
        {
            Assert.AreEqual(0.3f, AimMath.CancelAt(0.28f, 0.3f, 0.1f, 0.65f), 1e-5f);
        }

        [Test]
        public void StepIndex_ThreeStrikeChain_LastIsTheHeavy()
        {
            Assert.AreEqual(0, AimMath.StepIndex(0, 3, 3));
            Assert.AreEqual(1, AimMath.StepIndex(1, 3, 3));
            Assert.AreEqual(2, AimMath.StepIndex(2, 3, 3));
        }

        [Test]
        public void StepIndex_FourStrikeChain_RepeatsTheLightAndEndsHeavy()
        {
            Assert.AreEqual(1, AimMath.StepIndex(2, 4, 3));
            Assert.AreEqual(2, AimMath.StepIndex(3, 4, 3));
        }

        [Test]
        public void Lead_TargetRunsSideways_AimsWhereItWillBe()
        {
            var aim = AimMath.Lead(Vector2.zero, new Vector2(3f, 0f), new Vector2(0f, 6f), 0.2f, Vector2.up);
            Assert.AreEqual(1f, aim.magnitude, 1e-4f);
            Assert.AreEqual(Mathf.Atan2(1.2f, 3f), Mathf.Atan2(aim.y, aim.x), 1e-4f);
        }

        [Test]
        public void Lead_TargetOnTopOfTheHunter_KeepsTheFallback()
        {
            Assert.AreEqual(Vector2.left, AimMath.Lead(Vector2.one, Vector2.one, Vector2.zero, 0.2f, Vector2.left));
        }
    }
}
