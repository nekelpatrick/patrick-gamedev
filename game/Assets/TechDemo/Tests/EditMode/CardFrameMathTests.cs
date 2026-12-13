using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class CardFrameMathTests
    {
        private const float Tolerance = 0.0001f;
        private const float PilotFps = 6.621f;
        private const int PilotFrames = 16;
        private const int StrikeFrames = 12;
        private const int StrikePeak = 7;
        private const float StrikeLead = 0.22f;
        private const float StrikeRecover = 0.16f;

        [Test]
        public void Cell_FirstFrame_IsTheTopLeftCell()
        {
            AssertVector(new Vector4(0.25f, 0.25f, 0f, 0.75f), CardFrameMath.CellScaleOffset(0, 4, 4));
        }

        [Test]
        public void Cell_SixthFrame_StepsOneRowDownAndOneColumnAcross()
        {
            AssertVector(new Vector4(0.25f, 0.25f, 0.25f, 0.5f), CardFrameMath.CellScaleOffset(5, 4, 4));
        }

        [Test]
        public void Cell_LastFrameOfFourByThree_IsTheBottomRightCell()
        {
            AssertVector(new Vector4(0.25f, 1f / 3f, 0.75f, 0f), CardFrameMath.CellScaleOffset(11, 4, 3));
        }

        [Test]
        public void Cell_IndexPastTheGrid_ClampsToTheLastCell()
        {
            AssertVector(CardFrameMath.CellScaleOffset(15, 4, 4), CardFrameMath.CellScaleOffset(40, 4, 4));
        }

        [Test]
        public void Cell_EveryFrame_StaysInsideTheAtlas()
        {
            for (int i = 0; i < 12; i++)
            {
                var cell = CardFrameMath.CellScaleOffset(i, 4, 3);
                Assert.GreaterOrEqual(cell.z, 0f, "left edge of frame " + i);
                Assert.GreaterOrEqual(cell.w, 0f, "bottom edge of frame " + i);
                Assert.LessOrEqual(cell.z + cell.x, 1f + Tolerance, "right edge of frame " + i);
                Assert.LessOrEqual(cell.w + cell.y, 1f + Tolerance, "top edge of frame " + i);
            }
        }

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
        public void Loop_ClockPastTheCycle_WrapsToTheFirstFrame()
        {
            float cycle = PilotFrames / PilotFps;
            Assert.AreEqual(0, CardFrameMath.LoopFrame(cycle + 0.01f, PilotFps, PilotFrames));
        }

        [Test]
        public void Loop_NegativeClock_WrapsToTheLastFrame()
        {
            Assert.AreEqual(PilotFrames - 1, CardFrameMath.LoopFrame(-0.01f, PilotFps, PilotFrames));
        }

        [Test]
        public void Loop_MidCycle_ShowsTheFrameUnderTheClock()
        {
            Assert.AreEqual(5, CardFrameMath.LoopFrame(5.5f / PilotFps, PilotFps, PilotFrames));
        }

        [Test]
        public void Loop_FrameBoundary_ShowsTheNewFrame()
        {
            Assert.AreEqual(3, CardFrameMath.LoopFrame(3f / PilotFps, PilotFps, PilotFrames));
        }

        [Test]
        public void Peak_PilotAttack_LandsOnFrameSeven()
        {
            Assert.AreEqual(StrikePeak, CardFrameMath.PeakFrame(1.5f, 4.917f, 3.75f, StrikeFrames));
        }

        [Test]
        public void Peak_NoPeakInTheJson_FallsBackToTheMiddleFrame()
        {
            Assert.AreEqual(6, CardFrameMath.PeakFrame(1.5f, 4.917f, float.NaN, StrikeFrames));
        }

        [Test]
        public void Strike_AtTheImpact_ShowsThePeakFrame()
        {
            Assert.AreEqual(StrikePeak, CardFrameMath.StrikeFrame(StrikeLead, StrikeFrames, StrikePeak, StrikeLead, StrikeRecover));
        }

        [Test]
        public void Strike_JustBeforeTheImpact_ShowsTheFrameBeforeThePeak()
        {
            Assert.AreEqual(StrikePeak - 1, CardFrameMath.StrikeFrame(StrikeLead - 0.0001f, StrikeFrames, StrikePeak, StrikeLead, StrikeRecover));
        }

        [Test]
        public void Strike_BeforeItStarts_ClampsToTheFirstFrame()
        {
            Assert.AreEqual(0, CardFrameMath.StrikeFrame(-0.5f, StrikeFrames, StrikePeak, StrikeLead, StrikeRecover));
        }

        [Test]
        public void Strike_PastTheEnd_ClampsToTheLastFrame()
        {
            Assert.AreEqual(StrikeFrames - 1, CardFrameMath.StrikeFrame(5f, StrikeFrames, StrikePeak, StrikeLead, StrikeRecover));
        }

        [Test]
        public void Strike_LastMomentOfTheRecovery_ShowsTheLastFrame()
        {
            Assert.AreEqual(StrikeFrames - 1, CardFrameMath.StrikeFrame(StrikeLead + StrikeRecover - 0.0001f, StrikeFrames, StrikePeak, StrikeLead, StrikeRecover));
        }

        [Test]
        public void Strike_Windup_ClimbsWithoutReachingThePeakEarly()
        {
            int previous = 0;
            for (int step = 0; step < 44; step++)
            {
                int frame = CardFrameMath.StrikeFrame(step * 0.005f, StrikeFrames, StrikePeak, StrikeLead, StrikeRecover);
                Assert.Less(frame, StrikePeak, "frame at step " + step);
                Assert.GreaterOrEqual(frame, previous, "frame at step " + step);
                previous = frame;
            }
        }

        [Test]
        public void StrikeRecover_ShortLead_ClampsToTheMinimum()
        {
            Assert.AreEqual(0.16f, CardFrameMath.StrikeRecover(StrikeFrames, StrikePeak, 0.08f, 0.16f, 0.4f), Tolerance);
        }

        [Test]
        public void StrikeRecover_LongLead_ClampsToTheMaximum()
        {
            Assert.AreEqual(0.4f, CardFrameMath.StrikeRecover(StrikeFrames, StrikePeak, 0.8f, 0.16f, 0.4f), Tolerance);
        }

        [Test]
        public void StrikeRecover_MiddleLead_KeepsTheWindupFrameRate()
        {
            Assert.AreEqual(0.25f, CardFrameMath.StrikeRecover(StrikeFrames, StrikePeak, 0.35f, 0.16f, 0.4f), Tolerance);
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
        public void StrideRate_NearlyStill_ClampsToTheFloor()
        {
            Assert.AreEqual(0.4f, CardFrameMath.StrideRate(0.1f, 2.4f, 2.4f, 0.4f, 5f), Tolerance);
        }

        [Test]
        public void StrideRate_Sprint_ClampsToTheCeiling()
        {
            Assert.AreEqual(5f, CardFrameMath.StrideRate(9f, 2.4f, 2.4f, 0.4f, 5f), Tolerance);
        }

        [Test]
        public void StrideRate_SlowMarchClip_PlaysFastEnoughToCoverTheGround()
        {
            float rate = CardFrameMath.StrideRate(4.6f, 2.42f, 2.4f, 0.4f, 5f);
            Assert.AreEqual(2.4f, 4.6f * 2.42f / rate, Tolerance);
        }

        [Test]
        public void StrideRate_ClipThatAlreadyCoversItsCycle_PlaysAsAuthored()
        {
            Assert.AreEqual(1f, CardFrameMath.StrideRate(3f, 0.8f, 2.4f, 0.4f, 5f), Tolerance);
        }

        [Test]
        public void StrideRate_NoCycleLength_UsesTheCeiling()
        {
            Assert.AreEqual(5f, CardFrameMath.StrideRate(1f, 2.4f, 0f, 0.4f, 5f), Tolerance);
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

        [Test]
        public void FitCell_FullCard_KeepsTheCell()
        {
            var cell = CardFrameMath.CellScaleOffset(5, 4, 4);
            AssertVector(cell, CardFrameMath.FitCell(cell, new Vector4(0f, 0f, 1f, 1f)));
        }

        [Test]
        public void FitCell_PaddedCard_ShowsOnlyTheCardInsideTheCell()
        {
            var cell = CardFrameMath.CellScaleOffset(5, 4, 4);
            var fitted = CardFrameMath.FitCell(cell, new Vector4(0.1444f, 0.1444f, 0.7111f, 0.7111f));
            AssertVector(new Vector4(0.25f * 0.7111f, 0.25f * 0.7111f, 0.25f + 0.25f * 0.1444f, 0.5f + 0.25f * 0.1444f), fitted);
            Assert.AreEqual(0.25f + 0.25f * (0.1444f + 0.7111f), fitted.z + fitted.x, Tolerance, "the card's right edge");
        }

        [Test]
        public void FitCell_TallCardInASquareCell_TakesTheMiddleColumn()
        {
            var fitted = CardFrameMath.FitCell(CardFrameMath.CellScaleOffset(0, 4, 4), new Vector4(0.25f, 0f, 0.5f, 1f));
            AssertVector(new Vector4(0.125f, 0.25f, 0.0625f, 0.75f), fitted);
        }

        [Test]
        public void CellToCard_PaddedCellEdges_LieOutsideTheCard()
        {
            Assert.AreEqual(-0.1444f / 0.7111f, CardFrameMath.CellToCard(0f, 0.1444f, 0.7111f), Tolerance);
            Assert.AreEqual((1f - 0.1444f) / 0.7111f, CardFrameMath.CellToCard(1f, 0.1444f, 0.7111f), Tolerance);
            Assert.AreEqual(0f, CardFrameMath.CellToCard(0.1444f, 0.1444f, 0.7111f), Tolerance);
        }

        [Test]
        public void FramedAspect_TallCardInSquareCells_ReadsTheCardAspect()
        {
            Assert.AreEqual(0.5f, CardFrameMath.FramedAspect(1280f, 1280f, 4, 4, new Vector4(0.25f, 0f, 0.5f, 1f)), Tolerance);
            Assert.AreEqual(2f, CardFrameMath.FramedAspect(1280f, 1280f, 4, 4, new Vector4(0f, 0.25f, 1f, 0.5f)), Tolerance);
            Assert.AreEqual(1f, CardFrameMath.FramedAspect(1792f, 1344f, 4, 3, new Vector4(0.1444f, 0.1444f, 0.7111f, 0.7111f)), Tolerance);
        }

        [Test]
        public void ValidCardRect_RectLeavingTheCell_IsRejected()
        {
            Assert.IsTrue(CardFrameMath.ValidCardRect(new Vector4(0.1444f, 0.1444f, 0.7111f, 0.7111f)));
            Assert.IsFalse(CardFrameMath.ValidCardRect(new Vector4(0.5f, 0f, 0.6f, 1f)));
            Assert.IsFalse(CardFrameMath.ValidCardRect(new Vector4(-0.1f, 0f, 0.5f, 1f)));
            Assert.IsFalse(CardFrameMath.ValidCardRect(new Vector4(0f, 0f, 0f, 1f)));
        }

        private static void AssertVector(Vector4 expected, Vector4 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance, "tiling x");
            Assert.AreEqual(expected.y, actual.y, Tolerance, "tiling y");
            Assert.AreEqual(expected.z, actual.z, Tolerance, "offset x");
            Assert.AreEqual(expected.w, actual.w, Tolerance, "offset y");
        }
    }
}
