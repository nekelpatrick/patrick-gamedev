using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class CardClipTests
    {
        private const string PilotWalk = "{\n  \"name\": \"templar-walk-hailuofast\",\n  \"source\": \"templar-walk-hailuofast.mp4\",\n  \"mode\": \"loop\",\n  \"frames\": 16,\n  \"cols\": 4,\n  \"rows\": 4,\n  \"cellWidth\": 256,\n  \"cellHeight\": 256,\n  \"fps\": 6.621,\n  \"sourceFps\": 24.0,\n  \"sourceFrames\": 142,\n  \"startSeconds\": 0.0,\n  \"endSeconds\": 2.417,\n  \"matchError\": 0.00109,\n  \"peakSeconds\": null,\n  \"anchorDriftPixels\": 47.23,\n  \"heightRange\": [\n    738.0,\n    762.0\n  ],\n  \"pivot\": [\n    0.505,\n    0.0013\n  ]\n}";
        private const string PilotAttack = "{ \"name\": \"templar-attack-v2\", \"mode\": \"oneshot\", \"frames\": 12, \"cols\": 4, \"rows\": 3, \"cellWidth\": 256, \"cellHeight\": 256, \"fps\": 3.22, \"sourceFps\": 24.0, \"sourceFrames\": 141, \"startSeconds\": 1.5, \"endSeconds\": 4.917, \"peakSeconds\": 3.75 }";
        private const string SourceFieldsFirst = "{ \"sourceFrames\": 141, \"sourceFps\": 24.0, \"frames\": 12, \"cols\": 4, \"rows\": 3, \"fps\": 3.22 }";

        [Test]
        public void Parse_PilotWalk_ReadsTheGridAndTheRate()
        {
            Assert.IsTrue(CardClip.TryParse(PilotWalk, null, out var clip));
            Assert.AreEqual(16, clip.Frames);
            Assert.AreEqual(4, clip.Cols);
            Assert.AreEqual(4, clip.Rows);
            Assert.AreEqual(6.621f, clip.Fps, 0.0001f);
            Assert.AreEqual(16f / 6.621f, clip.Seconds, 0.0001f);
        }

        [Test]
        public void Parse_PilotAttack_FindsThePeakFrame()
        {
            Assert.IsTrue(CardClip.TryParse(PilotAttack, null, out var clip));
            Assert.AreEqual(7, clip.PeakFrame);
        }

        [Test]
        public void Parse_NullPeak_FallsBackToTheMiddleFrame()
        {
            Assert.IsTrue(CardClip.TryParse(PilotWalk, null, out var clip));
            Assert.AreEqual(8, clip.PeakFrame);
        }

        [Test]
        public void Parse_SourceFieldsFirst_ReadsThePlaybackFields()
        {
            Assert.IsTrue(CardClip.TryParse(SourceFieldsFirst, null, out var clip));
            Assert.AreEqual(12, clip.Frames);
            Assert.AreEqual(3.22f, clip.Fps, 0.0001f);
        }

        [Test]
        public void Parse_NoFrameCount_Fails()
        {
            Assert.IsFalse(CardClip.TryParse("{ \"cols\": 4, \"rows\": 4, \"fps\": 12 }", null, out var clip));
            Assert.IsNull(clip);
        }

        [Test]
        public void Parse_MoreFramesThanCells_Fails()
        {
            Assert.IsFalse(CardClip.TryParse("{ \"frames\": 17, \"cols\": 4, \"rows\": 4, \"fps\": 12 }", null, out _));
        }

        [Test]
        public void Parse_ZeroFps_Fails()
        {
            Assert.IsFalse(CardClip.TryParse("{ \"frames\": 16, \"cols\": 4, \"rows\": 4, \"fps\": 0 }", null, out _));
        }

        [Test]
        public void Parse_NoCardRect_UsesTheFullCell()
        {
            Assert.IsTrue(CardClip.TryParse(PilotAttack, null, out var clip));
            Assert.AreEqual(CardClip.FullCard, clip.CardRect);
        }

        [Test]
        public void Parse_PaddedCardRect_FoldsTheCardIntoEveryCell()
        {
            const string Padded = "{ \"frames\": 12, \"cols\": 4, \"rows\": 3, \"fps\": 4.889, \"peakSeconds\": null, \"cardRect\": [\n    0.1444,\n    0.1444,\n    0.7111,\n    0.7111\n  ] }";
            Assert.IsTrue(CardClip.TryParse(Padded, null, out var clip));
            Assert.AreEqual(new Vector4(0.1444f, 0.1444f, 0.7111f, 0.7111f), clip.CardRect);
            Assert.AreEqual(CardFrameMath.FitCell(CardFrameMath.CellScaleOffset(9, 4, 3), clip.CardRect), clip.Cell(9));
        }

        [Test]
        public void Parse_BrokenCardRect_Fails()
        {
            Assert.IsFalse(CardClip.TryParse("{ \"frames\": 16, \"cols\": 4, \"rows\": 4, \"fps\": 6, \"cardRect\": [0.25, 0.0, 0.5] }", null, out _));
            Assert.IsFalse(CardClip.TryParse("{ \"frames\": 16, \"cols\": 4, \"rows\": 4, \"fps\": 6, \"cardRect\": null }", null, out _));
        }

        [Test]
        public void Parse_CardRectLeavingTheCell_Fails()
        {
            Assert.IsFalse(CardClip.TryParse("{ \"frames\": 16, \"cols\": 4, \"rows\": 4, \"fps\": 6, \"cardRect\": [0.5, 0.0, 0.75, 1.0] }", null, out _));
        }

        [Test]
        public void Cell_ParsedClip_MatchesTheGridMath()
        {
            Assert.IsTrue(CardClip.TryParse(PilotAttack, null, out var clip));
            Assert.AreEqual(CardFrameMath.CellScaleOffset(9, 4, 3), clip.Cell(9));
        }
    }
}
