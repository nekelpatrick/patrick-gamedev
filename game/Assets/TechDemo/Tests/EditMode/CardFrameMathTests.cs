using NUnit.Framework;
using UnityEngine;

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
        public void RiseFacing_TurnDone_EndsFacingTheTarget()
        {
            Assert.AreEqual(1f, CardFrameMath.RiseFacing(-1f, 1f, 1f), Tolerance);
            Assert.AreEqual(-1f, CardFrameMath.RiseFacing(1f, -1f, 1f), Tolerance);
        }

        [Test]
        public void RiseFacing_BeforeTheTurn_KeepsTheLyingMirror()
        {
            Assert.AreEqual(-1f, CardFrameMath.RiseFacing(-1f, 1f, 0f), Tolerance);
            Assert.AreEqual(-1f, CardFrameMath.RiseFacing(-1f, 1f, -2f), Tolerance);
        }

        [Test]
        public void RiseFacing_MidTurn_FlipsThroughEdgeOnTowardTheTarget()
        {
            float facing = CardFrameMath.RiseFacing(-1f, 1f, 0.5f);
            Assert.AreEqual(0f, facing, Tolerance);
            Assert.AreEqual(0.03f, CardFrameMath.FlipScale(facing, 1f, 0.03f), Tolerance);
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
        public void ProgressFrame_StartMiddleAndEnd_SpanTheWholeClip()
        {
            Assert.AreEqual(0, CardFrameMath.ProgressFrame(0f, 30));
            Assert.AreEqual(15, CardFrameMath.ProgressFrame(0.5f, 30));
            Assert.AreEqual(29, CardFrameMath.ProgressFrame(1f, 30));
        }

        [Test]
        public void ProgressFrame_OutOfRange_ClampsToTheClip()
        {
            Assert.AreEqual(0, CardFrameMath.ProgressFrame(-0.4f, 30));
            Assert.AreEqual(0, CardFrameMath.ProgressFrame(float.NaN, 30));
            Assert.AreEqual(29, CardFrameMath.ProgressFrame(3f, 30));
            Assert.AreEqual(0, CardFrameMath.ProgressFrame(0.7f, 1));
        }

        [Test]
        public void Walking_SpeedPastAThreshold_SwitchesState()
        {
            Assert.IsTrue(CardFrameMath.Walking(false, 0.5f, 0.45f, 0.2f));
            Assert.IsFalse(CardFrameMath.Walking(true, 0.1f, 0.45f, 0.2f));
        }

        [Test]
        public void FaceLimit_PieceTumbledEdgeOn_TurnsBackToTheLimit()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            var edgeOn = Quaternion.LookRotation(Vector3.right, Vector3.up);
            var limited = CardFrameMath.FaceLimit(edgeOn, toCamera, 60f);
            var normal = limited * Vector3.forward;
            var angle = Vector3.Angle(normal, Vector3.Dot(normal, toCamera) >= 0f ? toCamera : -toCamera);
            Assert.AreEqual(60f, angle, 0.05f, "the piece still turns past the limit toward edge-on");
        }

        [Test]
        public void FaceLimit_PieceWithinTheLimit_KeepsItsTumble()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            var tilted = Quaternion.LookRotation(-toCamera, Vector3.up) * Quaternion.Euler(0f, 35f, 20f);
            var limited = CardFrameMath.FaceLimit(tilted, toCamera, 60f);
            Assert.AreEqual(1f, Mathf.Abs(Quaternion.Dot(tilted, limited)), Tolerance);
        }

        [Test]
        public void FaceLimit_PieceLyingFlatOnTheGround_StaysFlat()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            var flat = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            var limited = CardFrameMath.FaceLimit(flat, toCamera, 60f);
            Assert.AreEqual(1f, Mathf.Abs(Quaternion.Dot(flat, limited)), Tolerance, "a corpse lying flat is turned up off the ground");
        }

        [Test]
        public void ToCamera_PitchedCamera_PointsBackAndUp()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            Assert.AreEqual(Mathf.Sin(40f * Mathf.Deg2Rad), toCamera.y, Tolerance);
            Assert.AreEqual(-Mathf.Cos(40f * Mathf.Deg2Rad), toCamera.z, Tolerance);
            Assert.AreEqual(1f, toCamera.magnitude, Tolerance);
        }
    }
}