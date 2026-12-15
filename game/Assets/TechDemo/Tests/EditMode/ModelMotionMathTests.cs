using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class ModelMotionMathTests
    {
        [Test]
        public void HeightSpan_MeshLyingOnItsBackInFile_MeasuresTheStandingHeight()
        {
            var low = float.MaxValue;
            var high = float.MinValue;
            var mesh = new Bounds(new Vector3(0f, -0.1f, 0.9f), new Vector3(0.6f, 0.4f, 1.8f));
            var standUp = Matrix4x4.TRS(new Vector3(0f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one);
            ModelMotionMath.HeightSpan(mesh, standUp, ref low, ref high);
            Assert.AreEqual(0f, low, 1e-4f);
            Assert.AreEqual(1.8f, high, 1e-4f);
        }

        [Test]
        public void HeightSpan_SecondMesh_WidensTheSpan()
        {
            var low = 0f;
            var high = 1.2f;
            ModelMotionMath.HeightSpan(new Bounds(new Vector3(0f, 1.5f, 0f), new Vector3(0.2f, 0.4f, 0.2f)), Matrix4x4.Scale(new Vector3(1f, 2f, 1f)), ref low, ref high);
            Assert.AreEqual(0f, low, 1e-4f, "a higher mesh raised the floor");
            Assert.AreEqual(3.4f, high, 1e-4f);
        }

        [Test]
        public void CenterShift_HipsAndHeadOffTheRoot_MovesTheirMiddleOntoIt()
        {
            var hips = new Vector3(0.4f, 0.2f, -0.6f);
            var head = new Vector3(1.2f, 0.15f, 0.2f);
            var shift = ModelMotionMath.CenterShift(hips, head);
            Assert.AreEqual(0f, shift.y, "the shift lifted the body");
            var middle = (hips + head) * 0.5f + shift;
            Assert.AreEqual(0f, middle.x, 1e-5f);
            Assert.AreEqual(0f, middle.z, 1e-5f);
        }

        [Test]
        public void RiseBlend_FromLying_EasesToFullByTheShareOfTheRise()
        {
            Assert.AreEqual(0f, ModelMotionMath.RiseBlend(0f, 2f, 0.8f), 1e-5f);
            Assert.AreEqual(0.5f, ModelMotionMath.RiseBlend(0.8f, 2f, 0.8f), 1e-5f);
            Assert.AreEqual(1f, ModelMotionMath.RiseBlend(1.6f, 2f, 0.8f), 1e-5f);
            Assert.AreEqual(1f, ModelMotionMath.RiseBlend(0.1f, 0f, 0.8f), "a rise with no length stayed lying");
        }

        [Test]
        public void Yaw_DirectionOnTheGround_PointsTheModelsForwardAlongIt()
        {
            Assert.AreEqual(0f, ModelMotionMath.Yaw(Vector3.forward, 33f), 1e-4f);
            Assert.AreEqual(90f, ModelMotionMath.Yaw(Vector3.right, 33f), 1e-4f);
            Assert.AreEqual(-90f, ModelMotionMath.Yaw(new Vector3(-2f, 5f, 0f), 33f), 1e-4f);
            Assert.AreEqual(33f, ModelMotionMath.Yaw(Vector3.up, 33f), "a straight-up direction turned the model");
        }

        [Test]
        public void Turn_LargeAngle_StepsAtTheTurnRate()
        {
            Assert.AreEqual(54f, ModelMotionMath.TurnToward(0f, 180f, 540f, 0.1f), 1e-3f);
            Assert.AreEqual(-44f, ModelMotionMath.TurnToward(10f, 300f, 540f, 0.1f), 1e-3f, "the turn went the long way round");
            Assert.AreEqual(20f, ModelMotionMath.TurnToward(15f, 20f, 540f, 0.1f), 1e-3f);
        }

        [Test]
        public void Gait_SpeedBetweenThresholds_KeepsTheCurrentGait()
        {
            Assert.AreEqual(ModelMotionMath.Idle, ModelMotionMath.Gait(ModelMotionMath.Idle, 0.3f, 0.45f, 0.2f, 3f, 2.4f));
            Assert.AreEqual(ModelMotionMath.Walk, ModelMotionMath.Gait(ModelMotionMath.Walk, 0.3f, 0.45f, 0.2f, 3f, 2.4f));
            Assert.AreEqual(ModelMotionMath.Run, ModelMotionMath.Gait(ModelMotionMath.Run, 2.6f, 0.45f, 0.2f, 3f, 2.4f));
            Assert.AreEqual(ModelMotionMath.Walk, ModelMotionMath.Gait(ModelMotionMath.Walk, 2.6f, 0.45f, 0.2f, 3f, 2.4f));
        }

        [Test]
        public void Gait_CrossingThresholds_ChangesGait()
        {
            Assert.AreEqual(ModelMotionMath.Walk, ModelMotionMath.Gait(ModelMotionMath.Idle, 0.5f, 0.45f, 0.2f, 3f, 2.4f));
            Assert.AreEqual(ModelMotionMath.Run, ModelMotionMath.Gait(ModelMotionMath.Idle, 3.5f, 0.45f, 0.2f, 3f, 2.4f));
            Assert.AreEqual(ModelMotionMath.Walk, ModelMotionMath.Gait(ModelMotionMath.Run, 2f, 0.45f, 0.2f, 3f, 2.4f));
            Assert.AreEqual(ModelMotionMath.Idle, ModelMotionMath.Gait(ModelMotionMath.Run, 0.1f, 0.45f, 0.2f, 3f, 2.4f));
        }

        [Test]
        public void PlaybackRate_GroundSpeed_MatchesTheClipsNaturalSpeed()
        {
            Assert.AreEqual(1.5f, ModelMotionMath.PlaybackRate(2.4f, 1.6f, 0.6f, 1.8f), 1e-4f);
            Assert.AreEqual(1.8f, ModelMotionMath.PlaybackRate(9f, 1.6f, 0.6f, 1.8f), 1e-4f);
            Assert.AreEqual(0.6f, ModelMotionMath.PlaybackRate(0.1f, 1.6f, 0.6f, 1.8f), 1e-4f);
            Assert.AreEqual(1f, ModelMotionMath.PlaybackRate(2f, 0f, 0.6f, 1.8f), "a clip without a natural speed changed rate");
        }

        [Test]
        public void Strike_HitTimeAndImpact_LandTheHitFrameOnTheImpact()
        {
            float hit = 0.9f;
            float impact = 0.3f;
            float rate = ModelMotionMath.StrikeRate(hit, impact, 0.8f, 1.6f);
            float start = ModelMotionMath.StrikeStart(hit, impact, rate);
            Assert.AreEqual(1.6f, rate, 1e-4f);
            Assert.AreEqual(hit, start + impact * rate, 1e-4f, "the clip does not reach its hit frame at the impact");
            Assert.Greater(start, 0f, "a long windup was not skipped");
        }

        [Test]
        public void Strike_ShortWindup_StartsAtTheClipStartAndSlows()
        {
            float rate = ModelMotionMath.StrikeRate(0.2f, 0.4f, 0.5f, 1.6f);
            Assert.AreEqual(0.5f, rate, 1e-4f);
            Assert.AreEqual(0f, ModelMotionMath.StrikeStart(0.2f, 0.4f, rate), 1e-5f);
            Assert.AreEqual(1f, ModelMotionMath.StrikeRate(0f, 0.4f, 0.5f, 1.6f), "a clip without a hit time changed rate");
        }

        [Test]
        public void Flash_HoldThenFade_EndsAtZero()
        {
            Assert.AreEqual(1f, ModelMotionMath.Flash(0.05f, 0.06f, 0.06f));
            Assert.AreEqual(0.5f, ModelMotionMath.Flash(0.09f, 0.06f, 0.06f), 1e-4f);
            Assert.AreEqual(0f, ModelMotionMath.Flash(0.2f, 0.06f, 0.06f));
            Assert.AreEqual(0f, ModelMotionMath.Flash(-1f, 0.06f, 0.06f));
        }

        [Test]
        public void Envelope_RiseHoldDecay_PeaksAtOneAndReturnsToZero()
        {
            Assert.AreEqual(0.5f, ModelMotionMath.Envelope(0.025f, 0.05f, 0.1f, 0.3f), 1e-4f);
            Assert.AreEqual(1f, ModelMotionMath.Envelope(0.1f, 0.05f, 0.1f, 0.3f));
            Assert.AreEqual(0.5f, ModelMotionMath.Envelope(0.3f, 0.05f, 0.1f, 0.3f), 1e-4f);
            Assert.AreEqual(0f, ModelMotionMath.Envelope(0.6f, 0.05f, 0.1f, 0.3f));
        }

        [Test]
        public void Sink_OverItsSeconds_ReachesTheDepth()
        {
            Assert.AreEqual(0f, ModelMotionMath.Sink(0f, 1.5f, 0.5f));
            Assert.AreEqual(0.25f, ModelMotionMath.Sink(0.75f, 1.5f, 0.5f), 1e-4f);
            Assert.AreEqual(0.5f, ModelMotionMath.Sink(3f, 1.5f, 0.5f));
        }

        [Test]
        public void Launch_HeavyBody_FliesSlowerSidewaysButStillLifts()
        {
            var light = ModelMotionMath.Launch(new Vector3(6f, 1f, 0f), 1f, 9f, 1.5f);
            var heavy = ModelMotionMath.Launch(new Vector3(6f, 1f, 0f), 4f, 9f, 1.5f);
            Assert.AreEqual(6f, light.x, 1e-4f);
            Assert.AreEqual(3f, heavy.x, 1e-4f);
            Assert.AreEqual(1.5f, heavy.y, 1e-4f);
            Assert.LessOrEqual(ModelMotionMath.Launch(new Vector3(40f, 0f, 0f), 1f, 9f, 1.5f).x, 9f);
        }

        [Test]
        public void PeakSpeed_Samples_FindsTheFastestStepInsideTheWindow()
        {
            var samples = new[] { Vector3.zero, new Vector3(0.1f, 0f, 0f), new Vector3(0.6f, 0f, 0f), new Vector3(0.7f, 0f, 0f), new Vector3(2f, 0f, 0f) };
            Assert.AreEqual(2, ModelMotionMath.PeakSpeed(samples, samples.Length, 0, 3));
            Assert.AreEqual(4, ModelMotionMath.PeakSpeed(samples, samples.Length, 0, 9));
            Assert.AreEqual(-1, ModelMotionMath.PeakSpeed(samples, 1, 0, 9));
        }

        [Test]
        public void StanceSpeed_FeetSlidingBack_ReadsTheWalkingSpeed()
        {
            var left = new[] { 0.3f, 0.25f, 0.2f, 0.15f, 0.1f, 0.2f, 0.3f, 0.4f };
            var right = new[] { -0.1f, 0f, 0.1f, 0.2f, 0.3f, 0.25f, 0.2f, 0.15f };
            Assert.AreEqual(1.5f, ModelMotionMath.StanceSpeed(left, right, left.Length, 1f / 30f), 1e-3f);
            Assert.AreEqual(0f, ModelMotionMath.StanceSpeed(left, right, 2, 1f / 30f));
        }

        [Test]
        public void RunStart_WalkCeilingBelowRunFloor_FeetSlideAtMostATenth()
        {
            float walk = 0.828f;
            float run = 4.263f;
            float start = ModelMotionMath.RunStart(walk, run, 1.8f, 0.7f, 0.55f);
            float walkMax = ModelMotionMath.WalkRateCeiling(start, walk, 1.8f);
            float runMin = ModelMotionMath.RunRateFloor(start, run, 0.7f);
            Assert.LessOrEqual(start / (walk * walkMax), 1.1f, "the walk clip slides too far below the run start");
            float stop = start * ModelMotionMath.RunStopShare;
            Assert.LessOrEqual(run * runMin / stop, 1.1f, "the run clip slides too far before the unit drops back to walking");
            Assert.LessOrEqual(walkMax, 1.8f * ModelMotionMath.StretchCap + 1e-4f, "the walk plays frantic");
            Assert.GreaterOrEqual(runMin, 0.7f / ModelMotionMath.StretchCap - 1e-4f, "the run plays in slow motion");
            Assert.Less(start, Mathf.Lerp(walk, run, 0.55f), "the run start did not move down into the gap");
        }

        [Test]
        public void RunStart_ClipsOverlap_KeepsTheBlendedSpeed()
        {
            float start = ModelMotionMath.RunStart(1.5f, 3f, 1.8f, 0.7f, 0.75f);
            Assert.AreEqual(Mathf.Lerp(1.5f, 3f, 0.75f), start, 1e-4f);
            Assert.AreEqual(1.8f, ModelMotionMath.WalkRateCeiling(start, 1.5f, 1.8f), 1e-4f);
            Assert.AreEqual(0.7f, ModelMotionMath.RunRateFloor(start, 3f, 0.7f), 1e-4f);
        }

        [Test]
        public void RunStart_NoMeasuredSpeeds_FallsBackToTheBlend()
        {
            Assert.AreEqual(Mathf.Lerp(0f, 0f, 0.55f), ModelMotionMath.RunStart(0f, 0f, 1.8f, 0.7f, 0.55f), 1e-4f);
            Assert.AreEqual(1.8f, ModelMotionMath.WalkRateCeiling(2f, 0f, 1.8f));
            Assert.AreEqual(0.7f, ModelMotionMath.RunRateFloor(2f, 0f, 0.7f));
        }

        [Test]
        public void Upright_HeadHighAboveHips_ReadsStanding()
        {
            Assert.IsTrue(ModelMotionMath.Upright(0.6f, 0.05f, 1.8f, 0.25f));
            Assert.IsTrue(ModelMotionMath.Upright(0.1f, 0.9f, 1.8f, 0.25f));
            Assert.IsFalse(ModelMotionMath.Upright(0.1f, 0.15f, 1.8f, 0.25f));
        }

        [Test]
        public void FlashScale_FullFlash_StaysUnderTheCeiling()
        {
            Assert.AreEqual(1f, ModelMotionMath.FlashScale(0f, 0.3f, 1.3f), 1e-5f);
            Assert.AreEqual(1.3f, ModelMotionMath.FlashScale(1f, 0.3f, 1.3f), 1e-5f);
            Assert.AreEqual(1.25f, ModelMotionMath.FlashScale(1f, 2f, 1.25f), 1e-5f);
            Assert.AreEqual(1.15f, ModelMotionMath.FlashScale(0.5f, 0.3f, 1.3f), 1e-5f);
        }

        [Test]
        public void AimWindow_HandsRaisedApartTwice_KeepsTheLongerHold()
        {
            var left = new Vector3[10];
            var right = new Vector3[10];
            for (var i = 0; i < 10; i++)
            {
                var raised = i == 2 || i == 3 || (i >= 5 && i <= 8);
                left[i] = new Vector3(raised ? -0.6f : -0.2f, raised ? 0.5f : -0.1f, 0f);
                right[i] = new Vector3(0.05f, raised ? 0.45f : -0.1f, 0f);
            }
            Assert.IsTrue(ModelMotionMath.AimWindow(left, right, 10, 0.4f, 0.3f, out var from, out var to));
            Assert.AreEqual(5, from);
            Assert.AreEqual(8, to);
        }

        [Test]
        public void AimWindow_HandsBelowTheLift_FindsNoAim()
        {
            var left = new[] { new Vector3(-0.6f, 0.2f, 0f), new Vector3(-0.6f, 0.3f, 0f) };
            var right = new[] { new Vector3(0.1f, 0.2f, 0f), new Vector3(0.1f, 0.3f, 0f) };
            Assert.IsFalse(ModelMotionMath.AimWindow(left, right, 2, 0.4f, 0.3f, out var from, out var to));
            Assert.AreEqual(-1, from);
            Assert.AreEqual(-1, to);
        }

        [Test]
        public void AimYaw_BowArmToTheLeft_TurnsAQuarterLeft()
        {
            var left = new[] { new Vector3(-0.7f, 0.5f, 0.05f), new Vector3(-0.8f, 0.5f, -0.05f) };
            var right = new[] { new Vector3(0.1f, 0.5f, 0f), new Vector3(0.1f, 0.5f, 0f) };
            Assert.AreEqual(-90f, ModelMotionMath.AimYaw(left, right, 0, 1), 0.5f);
        }

        [Test]
        public void LurchStart_ShambleCeiling_HandsOverWhereTheShambleStopsKeepingUp()
        {
            Assert.AreEqual(0.4f * 1.8f * ModelMotionMath.StretchCap, ModelMotionMath.LurchStart(0.4f, 1.8f), 1e-5f);
            Assert.AreEqual(0f, ModelMotionMath.LurchStart(-1f, 1.8f), 1e-5f);
        }

        [Test]
        public void Lurch_ChaseSpeedsOfAFaminto_FeetKeepPaceWithTheGround()
        {
            const float shamble = 0.4f;
            const float walk = 0.67f;
            var start = ModelMotionMath.LurchStart(shamble, 1.8f);
            var shambleCeiling = ModelMotionMath.WalkRateCeiling(start, shamble, 1.8f);
            var walkFloor = ModelMotionMath.RunRateFloor(start, walk, 0.7f);
            for (var speed = 0.3f; speed <= walk * 3.5f; speed += 0.05f)
            {
                var gait = speed >= start ? ModelMotionMath.Run : ModelMotionMath.Walk;
                var natural = gait == ModelMotionMath.Run ? walk : shamble;
                var rate = gait == ModelMotionMath.Run
                    ? ModelMotionMath.PlaybackRate(speed, walk, walkFloor, 3.5f)
                    : ModelMotionMath.PlaybackRate(speed, shamble, 0.6f, shambleCeiling);
                Assert.AreEqual(speed, rate * natural, speed * 0.03f, "feet slide at " + speed + " m/s");
            }
        }
        [Test]
        public void DarkScale_FullFlash_DarkensToTheFloor()
        {
            Assert.AreEqual(1f, ModelMotionMath.DarkScale(0f, 0.55f), 1e-5f);
            Assert.AreEqual(0.55f, ModelMotionMath.DarkScale(1f, 0.55f), 1e-5f);
            Assert.Less(ModelMotionMath.DarkScale(0.5f, 0.55f), 1f);
        }
    }
}
