using NUnit.Framework;
using PatrickGamedev.Core.Animation;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class AtlasFramesTests
    {
        private const float Tolerance = 0.0001f;
        private const float LoopFps = 6.621f;
        private const int LoopFrames = 16;
        private const int StrikeFrames = 12;
        private const int StrikePeak = 7;
        private const float StrikeImpact = 0.22f;
        private const float StrikeRecover = 0.16f;

        private static readonly Vector4 Padded = new Vector4(0.1444f, 0.1444f, 0.7111f, 0.7111f);

        [Test]
        public void CellScaleOffset_FirstFrame_IsTheTopLeftCell()
        {
            AssertVector(new Vector4(0.25f, 0.25f, 0f, 0.75f), AtlasFrames.CellScaleOffset(0, 4, 4));
        }

        [Test]
        public void CellScaleOffset_SixthFrame_StepsOneRowDownAndOneColumnAcross()
        {
            AssertVector(new Vector4(0.25f, 0.25f, 0.25f, 0.5f), AtlasFrames.CellScaleOffset(5, 4, 4));
        }

        [Test]
        public void CellScaleOffset_LastFrameOfFourByThree_IsTheBottomRightCell()
        {
            AssertVector(new Vector4(0.25f, 1f / 3f, 0.75f, 0f), AtlasFrames.CellScaleOffset(11, 4, 3));
        }

        [Test]
        public void CellScaleOffset_IndexOutsideTheGrid_ClampsToTheNearestEnd()
        {
            AssertVector(AtlasFrames.CellScaleOffset(15, 4, 4), AtlasFrames.CellScaleOffset(40, 4, 4));
            AssertVector(AtlasFrames.CellScaleOffset(0, 4, 4), AtlasFrames.CellScaleOffset(-3, 4, 4));
        }

        [Test]
        public void CellScaleOffset_ZeroColsAndRows_CoversTheWholeAtlas()
        {
            AssertVector(new Vector4(1f, 1f, 0f, 0f), AtlasFrames.CellScaleOffset(3, 0, -2));
        }

        [Test]
        public void CellScaleOffset_EveryFrame_StaysInsideTheAtlas()
        {
            for (var i = 0; i < 12; i++)
            {
                var cell = AtlasFrames.CellScaleOffset(i, 4, 3);
                Assert.GreaterOrEqual(cell.z, 0f, "left edge of frame " + i);
                Assert.GreaterOrEqual(cell.w, 0f, "bottom edge of frame " + i);
                Assert.LessOrEqual(cell.z + cell.x, 1f + Tolerance, "right edge of frame " + i);
                Assert.LessOrEqual(cell.w + cell.y, 1f + Tolerance, "top edge of frame " + i);
            }
        }

        [Test]
        public void CellScaleOffset_HalfTexelInset_MovesEveryEdgeHalfATexelIn()
        {
            var texel = 1f / 1280f;
            AssertVector(new Vector4(0.25f - texel, 0.25f - texel, 0.25f + 0.5f * texel, 0.5f + 0.5f * texel), AtlasFrames.CellScaleOffset(5, 4, 4, 1280f, 1280f, AtlasFrames.HalfTexel));
        }

        [Test]
        public void CellScaleOffset_HalfTexelInset_PutsEveryEdgeOnATexelCenterOfItsOwnCell()
        {
            const float Width = 2560f;
            const float Height = 1920f;
            for (var i = 0; i < 48; i++)
            {
                var plain = AtlasFrames.CellScaleOffset(i, 8, 6);
                var inset = AtlasFrames.CellScaleOffset(i, 8, 6, Width, Height, AtlasFrames.HalfTexel);
                Assert.AreEqual(plain.z * Width + 0.5f, inset.z * Width, 0.01f, "left edge of frame " + i);
                Assert.AreEqual((plain.z + plain.x) * Width - 0.5f, (inset.z + inset.x) * Width, 0.01f, "right edge of frame " + i);
                Assert.AreEqual(plain.w * Height + 0.5f, inset.w * Height, 0.01f, "bottom edge of frame " + i);
                Assert.AreEqual((plain.w + plain.y) * Height - 0.5f, (inset.w + inset.y) * Height, 0.01f, "top edge of frame " + i);
            }
        }

        [Test]
        public void CellScaleOffset_Inset_StaysInsideItsCell()
        {
            for (var i = 0; i < 12; i++)
            {
                var plain = AtlasFrames.CellScaleOffset(i, 4, 3);
                var inset = AtlasFrames.CellScaleOffset(i, 4, 3, 2132f, 1599f, 3f);
                Assert.Greater(inset.z, plain.z, "left edge of frame " + i);
                Assert.Greater(inset.w, plain.w, "bottom edge of frame " + i);
                Assert.Less(inset.z + inset.x, plain.z + plain.x, "right edge of frame " + i);
                Assert.Less(inset.w + inset.y, plain.w + plain.y, "top edge of frame " + i);
            }
        }

        [TestCase(0f)]
        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void CellScaleOffset_NoUsableInset_ReturnsThePlainCell(float insetTexels)
        {
            AssertVector(AtlasFrames.CellScaleOffset(5, 4, 4), AtlasFrames.CellScaleOffset(5, 4, 4, 1280f, 1280f, insetTexels));
        }

        [TestCase(0f, 1280f)]
        [TestCase(1280f, -1f)]
        [TestCase(float.NaN, 1280f)]
        [TestCase(1280f, float.PositiveInfinity)]
        public void CellScaleOffset_NoUsableAtlasSize_ReturnsThePlainCell(float width, float height)
        {
            AssertVector(AtlasFrames.CellScaleOffset(5, 4, 4), AtlasFrames.CellScaleOffset(5, 4, 4, width, height, AtlasFrames.HalfTexel));
        }

        [Test]
        public void CellScaleOffset_InsetWiderThanTheCell_CollapsesToTheCellCenter()
        {
            AssertVector(new Vector4(0f, 0f, 0.375f, 0.625f), AtlasFrames.CellScaleOffset(5, 4, 4, 4f, 4f, 2f));
        }

        [Test]
        public void FitCell_FullCellRect_LeavesTheCellAlone()
        {
            var cell = AtlasFrames.CellScaleOffset(5, 4, 4);
            AssertVector(cell, AtlasFrames.FitCell(cell, AtlasClip.FullCell));
        }

        [Test]
        public void FitCell_PaddedRect_ShrinksAndShiftsInsideTheCell()
        {
            var cell = AtlasFrames.CellScaleOffset(5, 4, 4);
            var fitted = AtlasFrames.FitCell(cell, Padded);
            AssertVector(new Vector4(0.25f * 0.7111f, 0.25f * 0.7111f, 0.25f + 0.25f * 0.1444f, 0.5f + 0.25f * 0.1444f), fitted);
            Assert.LessOrEqual(fitted.z + fitted.x, cell.z + cell.x + Tolerance);
            Assert.LessOrEqual(fitted.w + fitted.y, cell.w + cell.y + Tolerance);
        }

        [Test]
        public void CellToCard_RectEdges_MapToZeroAndOne()
        {
            Assert.AreEqual(0f, AtlasFrames.CellToCard(0.1444f, 0.1444f, 0.7111f), Tolerance);
            Assert.AreEqual(1f, AtlasFrames.CellToCard(0.1444f + 0.7111f, 0.1444f, 0.7111f), Tolerance);
            Assert.AreEqual(-0.1444f / 0.7111f, AtlasFrames.CellToCard(0f, 0.1444f, 0.7111f), Tolerance);
        }

        [Test]
        public void CellToCard_EmptyRect_ReturnsTheCellValue()
        {
            Assert.AreEqual(0.3f, AtlasFrames.CellToCard(0.3f, 0.2f, 0f), Tolerance);
        }

        [Test]
        public void FramedAspect_RectsInsideTheCell_GiveTheCardShape()
        {
            Assert.AreEqual(0.5f, AtlasFrames.FramedAspect(1280f, 1280f, 4, 4, new Vector4(0.25f, 0f, 0.5f, 1f)), Tolerance);
            Assert.AreEqual(2f, AtlasFrames.FramedAspect(1280f, 1280f, 4, 4, new Vector4(0f, 0.25f, 1f, 0.5f)), Tolerance);
            Assert.AreEqual(1f, AtlasFrames.FramedAspect(1792f, 1344f, 4, 3, Padded), Tolerance);
        }

        [TestCase(1280f, 0f, 4, 4, 1f)]
        [TestCase(0f, 1280f, 4, 4, 1f)]
        [TestCase(1280f, 1280f, 0, 4, 1f)]
        [TestCase(1280f, 1280f, 4, 0, 1f)]
        [TestCase(1280f, 1280f, 4, 4, 0f)]
        [TestCase(float.NaN, 1280f, 4, 4, 1f)]
        public void FramedAspect_DegenerateInput_ReturnsZero(float width, float height, int cols, int rows, float rectHeight)
        {
            Assert.AreEqual(0f, AtlasFrames.FramedAspect(width, height, cols, rows, new Vector4(0f, 0f, 1f, rectHeight)));
        }

        [TestCase(0f, 0f, 1f, 1f)]
        [TestCase(0.1444f, 0.1444f, 0.7111f, 0.7111f)]
        [TestCase(0.25f, 0f, 0.7505f, 1f)]
        public void ValidCardRect_InsideTheCell_IsValid(float x, float y, float width, float height)
        {
            Assert.IsTrue(AtlasFrames.ValidCardRect(new Vector4(x, y, width, height)));
        }

        [TestCase(0.5f, 0f, 0.6f, 1f)]
        [TestCase(0f, 0.5f, 1f, 0.6f)]
        [TestCase(-0.1f, 0f, 0.5f, 1f)]
        [TestCase(0f, -0.1f, 1f, 0.5f)]
        [TestCase(0f, 0f, 0f, 1f)]
        [TestCase(0f, 0f, 1f, 0f)]
        [TestCase(float.NaN, 0f, 1f, 1f)]
        [TestCase(0f, 0f, float.PositiveInfinity, 1f)]
        public void ValidCardRect_OutsideTheCellOrEmpty_IsInvalid(float x, float y, float width, float height)
        {
            Assert.IsFalse(AtlasFrames.ValidCardRect(new Vector4(x, y, width, height)));
        }

        [Test]
        public void LoopFrame_OneCycleLater_WrapsToTheFirstFrame()
        {
            var cycle = LoopFrames / LoopFps;
            Assert.AreEqual(0, AtlasFrames.LoopFrame(cycle + 0.01f, LoopFps, LoopFrames));
        }

        [Test]
        public void LoopFrame_JustBeforeZero_ShowsTheLastFrame()
        {
            Assert.AreEqual(LoopFrames - 1, AtlasFrames.LoopFrame(-0.01f, LoopFps, LoopFrames));
        }

        [Test]
        public void LoopFrame_HalfwayThroughAFrame_ShowsThatFrame()
        {
            Assert.AreEqual(5, AtlasFrames.LoopFrame(5.5f / LoopFps, LoopFps, LoopFrames));
        }

        [Test]
        public void LoopFrame_ExactlyOnAFrameTime_ShowsThatFrame()
        {
            for (var i = 0; i < LoopFrames; i++)
            {
                Assert.AreEqual(i, AtlasFrames.LoopFrame(i / LoopFps, LoopFps, LoopFrames), "frame " + i);
            }
        }

        [Test]
        public void LoopFrame_HugeClock_StaysInsideTheClip()
        {
            var frame = AtlasFrames.LoopFrame(1e9f, LoopFps, LoopFrames);
            Assert.GreaterOrEqual(frame, 0);
            Assert.Less(frame, LoopFrames);
        }

        [TestCase(1f, 12f, 1)]
        [TestCase(1f, 12f, 0)]
        [TestCase(1f, 0f, 16)]
        [TestCase(1f, -12f, 16)]
        [TestCase(1f, float.NaN, 16)]
        [TestCase(1f, float.PositiveInfinity, 16)]
        [TestCase(float.NaN, 12f, 16)]
        [TestCase(float.PositiveInfinity, 12f, 16)]
        public void LoopFrame_DegenerateInput_ReturnsTheFirstFrame(float seconds, float fps, int frames)
        {
            Assert.AreEqual(0, AtlasFrames.LoopFrame(seconds, fps, frames));
        }

        [Test]
        public void PeakFrame_PeakInsideTheWindow_RoundsToTheNearestFrame()
        {
            Assert.AreEqual(StrikePeak, AtlasFrames.PeakFrame(1.5f, 4.917f, 3.75f, StrikeFrames));
        }

        [Test]
        public void PeakFrame_NoPeak_ReturnsTheMiddleFrame()
        {
            Assert.AreEqual(6, AtlasFrames.PeakFrame(1.5f, 4.917f, float.NaN, StrikeFrames));
            Assert.AreEqual(8, AtlasFrames.PeakFrame(0f, 2.4f, float.NaN, LoopFrames));
        }

        [Test]
        public void PeakFrame_EmptyWindow_ReturnsTheMiddleFrame()
        {
            Assert.AreEqual(6, AtlasFrames.PeakFrame(2f, 2f, 2f, StrikeFrames));
        }

        [Test]
        public void PeakFrame_PeakOutsideTheWindow_ClampsToTheEnds()
        {
            Assert.AreEqual(0, AtlasFrames.PeakFrame(1f, 2f, 0.5f, StrikeFrames));
            Assert.AreEqual(StrikeFrames - 1, AtlasFrames.PeakFrame(1f, 2f, 9f, StrikeFrames));
        }

        [Test]
        public void PeakFrame_OneFrame_ReturnsZero()
        {
            Assert.AreEqual(0, AtlasFrames.PeakFrame(0f, 1f, 0.9f, 1));
        }

        [Test]
        public void StrikeRecover_FastImpact_ClampsToTheMinimum()
        {
            Assert.AreEqual(0.16f, AtlasFrames.StrikeRecover(StrikeFrames, StrikePeak, 0.08f, 0.16f, 0.4f), Tolerance);
        }

        [Test]
        public void StrikeRecover_SlowImpact_ClampsToTheMaximum()
        {
            Assert.AreEqual(0.4f, AtlasFrames.StrikeRecover(StrikeFrames, StrikePeak, 0.8f, 0.16f, 0.4f), Tolerance);
        }

        [Test]
        public void StrikeRecover_ImpactInRange_KeepsThePaceOfTheWindup()
        {
            Assert.AreEqual(5f * 0.35f / 7f, AtlasFrames.StrikeRecover(StrikeFrames, StrikePeak, 0.35f, 0.16f, 0.4f), Tolerance);
        }

        [Test]
        public void StrikeRecover_PeakOnTheFirstFrame_ReturnsTheMaximum()
        {
            Assert.AreEqual(0.4f, AtlasFrames.StrikeRecover(StrikeFrames, 0, 0.2f, 0.16f, 0.4f), Tolerance);
        }

        [Test]
        public void StrikeRecover_PeakPastTheLastFrame_ClampsThePeak()
        {
            Assert.AreEqual(AtlasFrames.StrikeRecover(StrikeFrames, StrikeFrames - 1, 0.35f, 0f, 1f), AtlasFrames.StrikeRecover(StrikeFrames, 40, 0.35f, 0f, 1f), Tolerance);
        }

        [Test]
        public void StrikeRecover_NaNImpact_ReturnsTheMaximum()
        {
            Assert.AreEqual(0.4f, AtlasFrames.StrikeRecover(StrikeFrames, StrikePeak, float.NaN, 0.16f, 0.4f), Tolerance);
        }

        [Test]
        public void StrikeFrame_AtTheImpact_ShowsThePeak()
        {
            Assert.AreEqual(StrikePeak, AtlasFrames.StrikeFrame(StrikeImpact, StrikeFrames, StrikePeak, StrikeImpact, StrikeRecover));
        }

        [Test]
        public void StrikeFrame_JustBeforeTheImpact_ShowsTheFrameBeforeThePeak()
        {
            Assert.AreEqual(StrikePeak - 1, AtlasFrames.StrikeFrame(StrikeImpact - 0.0001f, StrikeFrames, StrikePeak, StrikeImpact, StrikeRecover));
        }

        [Test]
        public void StrikeFrame_HalfwayToTheImpact_ShowsHalfTheWindup()
        {
            Assert.AreEqual(3, AtlasFrames.StrikeFrame(StrikeImpact * 0.5f, StrikeFrames, StrikePeak, StrikeImpact, StrikeRecover));
        }

        [TestCase(0f)]
        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        public void StrikeFrame_NotStarted_ShowsTheFirstFrame(float seconds)
        {
            Assert.AreEqual(0, AtlasFrames.StrikeFrame(seconds, StrikeFrames, StrikePeak, StrikeImpact, StrikeRecover));
        }

        [TestCase(5f)]
        [TestCase(1e9f)]
        [TestCase(float.PositiveInfinity)]
        public void StrikeFrame_LongAfterTheRecovery_HoldsTheLastFrame(float seconds)
        {
            Assert.AreEqual(StrikeFrames - 1, AtlasFrames.StrikeFrame(seconds, StrikeFrames, StrikePeak, StrikeImpact, StrikeRecover));
        }

        [Test]
        public void StrikeFrame_JustBeforeTheRecoveryEnds_ReachesTheLastFrame()
        {
            Assert.AreEqual(StrikeFrames - 1, AtlasFrames.StrikeFrame(StrikeImpact + StrikeRecover - 0.0001f, StrikeFrames, StrikePeak, StrikeImpact, StrikeRecover));
        }

        [Test]
        public void StrikeFrame_ZeroImpact_StartsOnThePeak()
        {
            Assert.AreEqual(StrikePeak, AtlasFrames.StrikeFrame(0.001f, StrikeFrames, StrikePeak, 0f, StrikeRecover));
        }

        [Test]
        public void StrikeFrame_ZeroRecovery_JumpsToTheLastFrameAfterTheImpact()
        {
            Assert.AreEqual(StrikeFrames - 1, AtlasFrames.StrikeFrame(StrikeImpact + 0.01f, StrikeFrames, StrikePeak, StrikeImpact, 0f));
        }

        [Test]
        public void StrikeFrame_NaNTimings_StaysInsideTheClip()
        {
            var frame = AtlasFrames.StrikeFrame(0.1f, StrikeFrames, StrikePeak, float.NaN, float.NaN);
            Assert.GreaterOrEqual(frame, 0);
            Assert.Less(frame, StrikeFrames);
        }

        [Test]
        public void StrikeFrame_OneFrame_ReturnsZero()
        {
            Assert.AreEqual(0, AtlasFrames.StrikeFrame(0.5f, 1, 0, StrikeImpact, StrikeRecover));
        }

        [Test]
        public void StrikeFrame_Sweep_NeverStepsBackAndShowsEveryFrame()
        {
            var last = 0;
            var shown = new bool[StrikeFrames];
            for (var step = 0; step <= 100; step++)
            {
                var frame = AtlasFrames.StrikeFrame(step * 0.005f, StrikeFrames, StrikePeak, StrikeImpact, StrikeRecover);
                Assert.GreaterOrEqual(frame, last, "step " + step);
                last = frame;
                shown[frame] = true;
            }
            for (var i = 0; i < StrikeFrames; i++)
            {
                Assert.IsTrue(shown[i], "frame " + i + " never showed");
            }
        }

        [Test]
        public void StrideRate_SlowWalk_ClampsToTheMinimum()
        {
            Assert.AreEqual(0.4f, AtlasFrames.StrideRate(0.1f, 2.4f, 2.4f, 0.4f, 5f), Tolerance);
        }

        [Test]
        public void StrideRate_Sprint_ClampsToTheMaximum()
        {
            Assert.AreEqual(5f, AtlasFrames.StrideRate(9f, 2.4f, 2.4f, 0.4f, 5f), Tolerance);
        }

        [Test]
        public void StrideRate_NaturalPace_PlaysAtOne()
        {
            Assert.AreEqual(1f, AtlasFrames.StrideRate(3f, 0.8f, 2.4f, 0.4f, 5f), Tolerance);
        }

        [Test]
        public void StrideRate_FasterThanTheCycle_ScalesWithSpeed()
        {
            Assert.AreEqual(4.6f * 2.42f / 2.4f, AtlasFrames.StrideRate(4.6f, 2.42f, 2.4f, 0.4f, 5f), Tolerance);
        }

        [TestCase(0f, 2.4f)]
        [TestCase(2.4f, 0f)]
        [TestCase(float.NaN, 2.4f)]
        public void StrideRate_NoCycle_ReturnsTheMaximum(float cycleSeconds, float cycleMeters)
        {
            Assert.AreEqual(5f, AtlasFrames.StrideRate(1f, cycleSeconds, cycleMeters, 0.4f, 5f), Tolerance);
        }

        [Test]
        public void StrideRate_NaNSpeed_ReturnsTheMinimum()
        {
            Assert.AreEqual(0.4f, AtlasFrames.StrideRate(float.NaN, 2.4f, 2.4f, 0.4f, 5f), Tolerance);
        }

        private static void AssertVector(Vector4 expected, Vector4 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance, "x");
            Assert.AreEqual(expected.y, actual.y, Tolerance, "y");
            Assert.AreEqual(expected.z, actual.z, Tolerance, "z");
            Assert.AreEqual(expected.w, actual.w, Tolerance, "w");
        }
    }
}
