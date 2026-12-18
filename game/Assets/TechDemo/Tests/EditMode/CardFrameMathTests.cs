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
            var limited = CardFrameMath.FaceLimit(edgeOn, toCamera, 60f, true);
            var normal = limited * Vector3.forward;
            var angle = Vector3.Angle(normal, Vector3.Dot(normal, toCamera) >= 0f ? toCamera : -toCamera);
            Assert.AreEqual(60f, angle, 0.05f, "the piece still turns past the limit toward edge-on");
        }

        [Test]
        public void FaceLimit_PieceWithinTheLimit_KeepsItsTumble()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            var tilted = Quaternion.LookRotation(-toCamera, Vector3.up) * Quaternion.Euler(0f, 35f, 20f);
            var limited = CardFrameMath.FaceLimit(tilted, toCamera, 60f, false);
            Assert.AreEqual(1f, Mathf.Abs(Quaternion.Dot(tilted, limited)), Tolerance);
        }

        [Test]
        public void FaceLimit_PieceLyingFlatOnTheGround_StaysFlat()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            var flat = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            var limited = CardFrameMath.FaceLimit(flat, toCamera, 60f, true);
            Assert.AreEqual(1f, Mathf.Abs(Quaternion.Dot(flat, limited)), Tolerance, "a corpse lying flat is turned up off the ground");
        }

        [Test]
        public void FaceLimit_PieceTumblesAcrossEdgeOn_DoesNotJump()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            var side = Vector3.Cross(toCamera, Vector3.up).normalized;
            var front = true;
            var last = CardFrameMath.FaceLimit(Quaternion.LookRotation(toCamera, Vector3.up), toCamera, 60f, front);
            for (var step = 1; step <= 36; step++)
            {
                var body = Quaternion.AngleAxis(step * 5f, side) * Quaternion.LookRotation(toCamera, Vector3.up);
                var wasFront = front;
                front = CardFrameMath.FrontFacing(body, toCamera, front, 0.35f);
                var limited = CardFrameMath.FaceLimit(body, toCamera, 60f, front);
                if (front == wasFront)
                {
                    Assert.Less(Quaternion.Angle(last, limited), 10f, "the painted side jumped at " + (step * 5) + " degrees of tumble");
                }
                last = limited;
            }
            Assert.IsFalse(front, "a piece turned fully round still shows its old side");
        }

        [Test]
        public void FrontFacing_NearEdgeOn_KeepsTheSideItHad()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            var edge = Quaternion.LookRotation(Vector3.Cross(Vector3.up, toCamera).normalized, Vector3.up);
            Assert.IsTrue(CardFrameMath.FrontFacing(edge, toCamera, true, 0.35f));
            Assert.IsFalse(CardFrameMath.FrontFacing(edge, toCamera, false, 0.35f));
        }

        [Test]
        public void ToCamera_PitchedCamera_PointsBackAndUp()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            Assert.AreEqual(Mathf.Sin(40f * Mathf.Deg2Rad), toCamera.y, Tolerance);
            Assert.AreEqual(-Mathf.Cos(40f * Mathf.Deg2Rad), toCamera.z, Tolerance);
            Assert.AreEqual(1f, toCamera.magnitude, Tolerance);
        }

        [Test]
        public void Shadow_CardHopsOrLifts_ProxyStaysOnTheGround()
        {
            var light = new Vector3(0.6f, 0f, 0.8f);
            var spot = CardFrameMath.ShadowSpot(new Vector3(2f, 1.4f, -3f), 0f, light, 0.15f);
            Assert.AreEqual(0f, spot.y, Tolerance, "the shadow proxy rose with the hop");
            Assert.AreEqual(2.09f, spot.x, Tolerance);
            Assert.AreEqual(-2.88f, spot.z, Tolerance);
        }

        [Test]
        public void Shadow_GroundedCard_OnlyShiftsAlongTheLight()
        {
            var light = new Vector3(-1f, 0f, 0f);
            var spot = CardFrameMath.ShadowSpot(new Vector3(1f, 0.25f, 1f), 0.25f, light, 0.2f);
            Assert.AreEqual(0.8f, spot.x, Tolerance);
            Assert.AreEqual(0.25f, spot.y, Tolerance);
            Assert.AreEqual(1f, spot.z, Tolerance);
        }
    }
}
