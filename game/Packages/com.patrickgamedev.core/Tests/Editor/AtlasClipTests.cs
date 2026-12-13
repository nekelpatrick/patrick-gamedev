using System;
using System.Globalization;
using System.Threading;
using NUnit.Framework;
using PatrickGamedev.Core.Animation;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class AtlasClipTests
    {
        private const float Tolerance = 0.0001f;
        private const string Grid = "\"frames\": 16, \"cols\": 4, \"rows\": 4, \"fps\": 6";
        private const string LoopJson = "{\n  \"name\": \"sample_walk\",\n  \"source\": \"sample_walk-v1.mp4\",\n  \"mode\": \"loop\",\n  \"frames\": 16,\n  \"cols\": 4,\n  \"rows\": 4,\n  \"cellWidth\": 320,\n  \"cellHeight\": 320,\n  \"fps\": 6.621,\n  \"sourceFps\": 24.0,\n  \"sourceFrames\": 142,\n  \"startSeconds\": 1.625,\n  \"endSeconds\": 4.042,\n  \"matchError\": 0.000153,\n  \"withinLoopError\": true,\n  \"speed\": 1.0,\n  \"peakSeconds\": null,\n  \"anchorDriftPixels\": 0.83,\n  \"stabilized\": true,\n  \"heightRange\": [\n    754.0,\n    767.0\n  ],\n  \"pivot\": [\n    0.4935,\n    0.0013\n  ],\n  \"cardRect\": [\n    0.25,\n    0.0,\n    0.5,\n    1.0\n  ]\n}";
        private const string OneShotJson = "{ \"name\": \"sample_attack\", \"mode\": \"oneshot\", \"frames\": 12, \"cols\": 4, \"rows\": 3, \"cellWidth\": 448, \"cellHeight\": 448, \"fps\": 4.889, \"sourceFps\": 24.0, \"sourceFrames\": 141, \"startSeconds\": 2.0, \"endSeconds\": 4.25, \"matchError\": 0.013251, \"withinLoopError\": null, \"speed\": 1.0, \"peakSeconds\": 3.333, \"stabilized\": true, \"heightRange\": [487.0, 652.0], \"pivot\": [0.4989, 0.151], \"cardRect\": [0.1444, 0.1444, 0.7111, 0.7111] }";

        [Test]
        public void TryParse_ToolLoopJson_ReadsTheGridRateAndWindow()
        {
            Assert.IsTrue(AtlasClip.TryParse(LoopJson, out var clip, out var error), error);
            Assert.IsNull(error);
            Assert.AreEqual(16, clip.Frames);
            Assert.AreEqual(4, clip.Cols);
            Assert.AreEqual(4, clip.Rows);
            Assert.AreEqual(6.621f, clip.Fps, Tolerance);
            Assert.AreEqual(AtlasClipMode.Loop, clip.Mode);
            Assert.IsTrue(clip.IsLoop);
            Assert.AreEqual(1.625f, clip.StartSeconds, Tolerance);
            Assert.AreEqual(4.042f, clip.EndSeconds, Tolerance);
            Assert.IsFalse(clip.HasPeak);
            Assert.IsTrue(float.IsNaN(clip.PeakSeconds));
            Assert.AreEqual(16f / 6.621f, clip.Seconds, Tolerance);
            Assert.AreEqual(new Vector4(0.25f, 0f, 0.5f, 1f), clip.CardRect);
        }

        [Test]
        public void TryParse_ToolOneShotJson_FindsThePeakFrame()
        {
            Assert.IsTrue(AtlasClip.TryParse(OneShotJson, out var clip));
            Assert.AreEqual(AtlasClipMode.OneShot, clip.Mode);
            Assert.IsFalse(clip.IsLoop);
            Assert.IsTrue(clip.HasPeak);
            Assert.AreEqual(3.333f, clip.PeakSeconds, Tolerance);
            Assert.AreEqual(AtlasFrames.PeakFrame(2f, 4.25f, 3.333f, 12), clip.PeakFrame);
            Assert.AreEqual(7, clip.PeakFrame);
        }

        [Test]
        public void TryParse_NullPeak_FallsBackToTheMiddleFrame()
        {
            Assert.IsTrue(AtlasClip.TryParse(LoopJson, out var clip));
            Assert.AreEqual(8, clip.PeakFrame);
        }

        [Test]
        public void TryParse_PaddedCardRect_FitsTheCardIntoEveryCell()
        {
            Assert.IsTrue(AtlasClip.TryParse(OneShotJson, out var clip));
            Assert.AreEqual(0.1444f, clip.CardRect.x, Tolerance);
            Assert.AreEqual(0.1444f, clip.CardRect.y, Tolerance);
            Assert.AreEqual(0.7111f, clip.CardRect.z, Tolerance);
            Assert.AreEqual(0.7111f, clip.CardRect.w, Tolerance);
            for (var i = 0; i < clip.Frames; i++)
            {
                Assert.AreEqual(AtlasFrames.FitCell(AtlasFrames.CellScaleOffset(i, 4, 3), clip.CardRect), clip.Cell(i), "frame " + i);
            }
        }

        [Test]
        public void TryParse_OnlyTheRequiredKeys_UsesTheDefaults()
        {
            Assert.IsTrue(AtlasClip.TryParse("{ " + Grid + " }", out var clip));
            Assert.AreEqual(AtlasClipMode.Loop, clip.Mode);
            Assert.AreEqual(AtlasClip.FullCell, clip.CardRect);
            Assert.AreEqual(0f, clip.StartSeconds);
            Assert.AreEqual(0f, clip.EndSeconds);
            Assert.IsFalse(clip.HasPeak);
            Assert.AreEqual(AtlasFrames.CellScaleOffset(9, 4, 4), clip.Cell(9));
        }

        [Test]
        public void TryParse_StartWithoutEnd_EndsWhereItStarts()
        {
            Assert.IsTrue(AtlasClip.TryParse("{ " + Grid + ", \"startSeconds\": 1.5 }", out var clip));
            Assert.AreEqual(1.5f, clip.EndSeconds, Tolerance);
        }

        [Test]
        public void TryParse_PlaybackKeysAfterOtherKeys_ReadsThem()
        {
            Assert.IsTrue(AtlasClip.TryParse("{ \"sourceFrames\": 141, \"sourceFps\": 24.0, \"frames\": 12, \"cols\": 4, \"rows\": 3, \"fps\": 3.22 }", out var clip));
            Assert.AreEqual(12, clip.Frames);
            Assert.AreEqual(3.22f, clip.Fps, Tolerance);
        }

        [Test]
        public void TryParse_KeyTextInsideAString_IsNotReadAsAKey()
        {
            Assert.IsTrue(AtlasClip.TryParse("{ \"note\": \"\\\"frames\\\": 99, \\\"fps\\\": 1\", " + Grid + " }", out var clip));
            Assert.AreEqual(16, clip.Frames);
            Assert.AreEqual(6f, clip.Fps, Tolerance);
        }

        [Test]
        public void TryParse_UnknownNestedValues_AreSkipped()
        {
            Assert.IsTrue(AtlasClip.TryParse("{ \"extra\": { \"a\": [1, -2.5e3, true, false, null, \"x\", {}], \"b\": [] }, " + Grid + " }", out var clip));
            Assert.AreEqual(16, clip.Frames);
        }

        [Test]
        public void TryParse_EscapedModeText_DecodesTheEscapes()
        {
            Assert.IsTrue(AtlasClip.TryParse("{ " + Grid + ", \"mode\": \"one\\u0073hot\" }", out var clip));
            Assert.AreEqual(AtlasClipMode.OneShot, clip.Mode);
        }

        [Test]
        public void TryParse_ByteOrderMarkAndNewlines_AreAccepted()
        {
            Assert.IsTrue(AtlasClip.TryParse("﻿\r\n{\r\n\t" + Grid + "\r\n}\r\n", out var clip));
            Assert.AreEqual(16, clip.Frames);
        }

        [Test]
        public void TryParse_WholeNumberWrittenAsDecimal_IsACount()
        {
            Assert.IsTrue(AtlasClip.TryParse("{ \"frames\": 16.0, \"cols\": 4e0, \"rows\": 4, \"fps\": 6 }", out var clip));
            Assert.AreEqual(16, clip.Frames);
            Assert.AreEqual(4, clip.Cols);
        }

        [Test]
        public void TryParse_CommaDecimalCulture_StillReadsDotDecimals()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("pt-BR");
                Assert.IsTrue(AtlasClip.TryParse(LoopJson, out var clip));
                Assert.AreEqual(6.621f, clip.Fps, Tolerance);
                Assert.AreEqual(0.25f, clip.CardRect.x, Tolerance);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void TryParse_NullText_Fails()
        {
            AssertFails(null);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("[]")]
        [TestCase("42")]
        [TestCase("\"frames\"")]
        public void TryParse_NoObject_Fails(string json)
        {
            AssertFails(json);
        }

        [TestCase("{")]
        [TestCase("{ " + Grid)]
        [TestCase("{ " + Grid + ", }")]
        [TestCase("{ " + Grid + " } x")]
        [TestCase("{ " + Grid + " }{}")]
        [TestCase("{ frames: 16, \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\" 16, \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\": 16 \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ " + Grid + ", \"note\": \"open }")]
        [TestCase("{ " + Grid + ", \"note\": \"bad \\x escape\" }")]
        [TestCase("{ " + Grid + ", \"note\": \"short \\u00 escape\" }")]
        [TestCase("{ " + Grid + ", \"note\": \"tab\there\" }")]
        [TestCase("{ " + Grid + ", \"note\": [1, 2 }")]
        [TestCase("{ " + Grid + ", \"note\": nul }")]
        [TestCase("{ " + Grid + ", \"note\": undefined }")]
        [TestCase("{ " + Grid + " // comment\n }")]
        public void TryParse_BrokenSyntax_Fails(string json)
        {
            AssertFails(json);
        }

        [TestCase("01")]
        [TestCase(".5")]
        [TestCase("1.")]
        [TestCase("+1")]
        [TestCase("1e")]
        [TestCase("-")]
        [TestCase("NaN")]
        [TestCase("Infinity")]
        [TestCase("0x10")]
        [TestCase("1,5")]
        [TestCase("1e999")]
        public void TryParse_NumberOutsideJsonGrammar_Fails(string fps)
        {
            AssertFails("{ \"frames\": 16, \"cols\": 4, \"rows\": 4, \"fps\": " + fps + " }");
        }

        [TestCase("{ \"cols\": 4, \"rows\": 4, \"fps\": 6 }", "frames")]
        [TestCase("{ \"frames\": 16, \"rows\": 4, \"fps\": 6 }", "cols")]
        [TestCase("{ \"frames\": 16, \"cols\": 4, \"fps\": 6 }", "rows")]
        [TestCase("{ \"frames\": 16, \"cols\": 4, \"rows\": 4 }", "fps")]
        [TestCase("{}", "frames")]
        public void TryParse_MissingRequiredKey_NamesTheKey(string json, string key)
        {
            var error = AssertFails(json);
            StringAssert.Contains(key, error);
        }

        [TestCase("{ \"frames\": 0, \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\": -1, \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\": 16.5, \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\": \"16\", \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\": null, \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\": 16, \"cols\": 0, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\": 16, \"cols\": 4, \"rows\": 0, \"fps\": 6 }")]
        [TestCase("{ \"frames\": 3e9, \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\": 17, \"cols\": 4, \"rows\": 4, \"fps\": 6 }")]
        [TestCase("{ \"frames\": 4097, \"cols\": 65536, \"rows\": 65536, \"fps\": 6 }")]
        [TestCase("{ \"frames\": 2000000000, \"cols\": 65536, \"rows\": 65536, \"fps\": 6 }")]
        public void TryParse_BadFrameGrid_Fails(string json)
        {
            AssertFails(json);
        }

        [Test]
        public void TryParse_FramesAtTheCap_Reads()
        {
            Assert.IsTrue(AtlasClip.TryParse("{ \"frames\": 4096, \"cols\": 64, \"rows\": 64, \"fps\": 6 }", out var clip, out var error), error);
            Assert.AreEqual(AtlasClip.MaxFrames, clip.Frames);
        }

        [Test]
        public void TryParse_FramesPastTheCap_NamesTheCap()
        {
            var error = AssertFails("{ \"frames\": 4097, \"cols\": 65, \"rows\": 65, \"fps\": 6 }");
            StringAssert.Contains("4096", error);
        }

        [TestCase("0")]
        [TestCase("-6")]
        [TestCase("null")]
        [TestCase("\"6\"")]
        [TestCase("1e-50")]
        [TestCase("1e300")]
        public void TryParse_BadFps_Fails(string fps)
        {
            AssertFails("{ \"frames\": 16, \"cols\": 4, \"rows\": 4, \"fps\": " + fps + " }");
        }

        [TestCase("\"pingpong\"")]
        [TestCase("\"Loop\"")]
        [TestCase("\"\"")]
        [TestCase("1")]
        [TestCase("null")]
        public void TryParse_UnknownMode_Fails(string mode)
        {
            var error = AssertFails("{ " + Grid + ", \"mode\": " + mode + " }");
            StringAssert.Contains("mode", error);
        }

        [TestCase(", \"startSeconds\": -1")]
        [TestCase(", \"startSeconds\": 2, \"endSeconds\": 1")]
        [TestCase(", \"startSeconds\": null")]
        [TestCase(", \"endSeconds\": \"4\"")]
        [TestCase(", \"startSeconds\": 1, \"endSeconds\": 2, \"peakSeconds\": 0.5")]
        [TestCase(", \"startSeconds\": 1, \"endSeconds\": 2, \"peakSeconds\": 2.5")]
        [TestCase(", \"peakSeconds\": 1")]
        [TestCase(", \"peakSeconds\": \"1\"")]
        [TestCase(", \"endSeconds\": 1e300")]
        public void TryParse_BadTimeWindow_Fails(string fields)
        {
            AssertFails("{ " + Grid + fields + " }");
        }

        [TestCase("null")]
        [TestCase("[]")]
        [TestCase("[0.25, 0.0, 0.5]")]
        [TestCase("[0.25, 0.0, 0.5, 1.0, 0.0]")]
        [TestCase("[0.25, 0.0, 0.5, \"1\"]")]
        [TestCase("[0.25 0.0, 0.5, 1.0]")]
        [TestCase("[0.5, 0.0, 0.75, 1.0]")]
        [TestCase("[-0.1, 0.0, 0.5, 1.0]")]
        [TestCase("[0.0, 0.0, 0.0, 1.0]")]
        [TestCase("{ \"x\": 0 }")]
        public void TryParse_BadCardRect_Fails(string rect)
        {
            var error = AssertFails("{ " + Grid + ", \"cardRect\": " + rect + " }");
            StringAssert.Contains("cardRect", error);
        }

        [TestCase("\"frames\": 16")]
        [TestCase("\"fps\": 6")]
        [TestCase("\"mode\": \"loop\", \"mode\": \"oneshot\"")]
        [TestCase("\"peakSeconds\": null, \"peakSeconds\": null")]
        [TestCase("\"cardRect\": [0, 0, 1, 1], \"cardRect\": [0, 0, 1, 1]")]
        public void TryParse_DuplicateKey_Fails(string fields)
        {
            var error = AssertFails("{ " + Grid + ", " + fields + " }");
            StringAssert.Contains("twice", error);
        }

        [Test]
        public void TryParse_DuplicateUnknownKey_IsIgnored()
        {
            Assert.IsTrue(AtlasClip.TryParse("{ \"name\": \"a\", \"name\": \"b\", " + Grid + " }", out _));
        }

        [Test]
        public void TryParse_DeepNesting_FailsWithoutThrowing()
        {
            var json = "{ " + Grid + ", \"deep\": " + new string('[', 5000) + new string(']', 5000) + " }";
            AssertFails(json);
        }

        [Test]
        public void Constructor_ValidArguments_PrecomputesEveryCell()
        {
            var clip = new AtlasClip(12, 4, 3, 8f, AtlasClipMode.OneShot, 0f, 1f, 0.5f, AtlasClip.FullCell);
            Assert.AreEqual(1.5f, clip.Seconds, Tolerance);
            Assert.AreEqual(6, clip.PeakFrame);
            for (var i = 0; i < 12; i++)
            {
                Assert.AreEqual(AtlasFrames.CellScaleOffset(i, 4, 3), clip.Cell(i), "frame " + i);
            }
        }

        [Test]
        public void Cell_IndexOutsideTheClip_ClampsToTheNearestEnd()
        {
            var clip = new AtlasClip(10, 4, 3, 8f, AtlasClipMode.Loop, 0f, 0f, float.NaN, AtlasClip.FullCell);
            Assert.AreEqual(clip.Cell(0), clip.Cell(-5));
            Assert.AreEqual(clip.Cell(9), clip.Cell(10));
            Assert.AreEqual(clip.Cell(9), clip.Cell(int.MaxValue));
        }

        [Test]
        public void Cell_AtlasSizeAndInset_FitsTheCardIntoTheInsetCell()
        {
            var rect = new Vector4(0.1444f, 0.1444f, 0.7111f, 0.7111f);
            var clip = new AtlasClip(12, 4, 3, 8f, AtlasClipMode.OneShot, 0f, 1f, 0.5f, rect);
            for (var i = 0; i < 12; i++)
            {
                var expected = AtlasFrames.FitCell(AtlasFrames.CellScaleOffset(i, 4, 3, 1792f, 1344f, AtlasFrames.HalfTexel), rect);
                Assert.AreEqual(expected, clip.Cell(i, 1792f, 1344f, AtlasFrames.HalfTexel), "frame " + i);
            }
        }

        [Test]
        public void Cell_ZeroInset_MatchesThePrecomputedCell()
        {
            var clip = new AtlasClip(12, 4, 3, 8f, AtlasClipMode.Loop, 0f, 0f, float.NaN, new Vector4(0.25f, 0f, 0.5f, 1f));
            for (var i = 0; i < 12; i++)
            {
                Assert.AreEqual(clip.Cell(i), clip.Cell(i, 1280f, 960f, 0f), "frame " + i);
            }
        }

        [Test]
        public void Cell_InsetIndexOutsideTheClip_ClampsToTheNearestEnd()
        {
            var clip = new AtlasClip(10, 4, 3, 8f, AtlasClipMode.Loop, 0f, 0f, float.NaN, AtlasClip.FullCell);
            Assert.AreEqual(clip.Cell(0, 1280f, 960f, AtlasFrames.HalfTexel), clip.Cell(-5, 1280f, 960f, AtlasFrames.HalfTexel));
            Assert.AreEqual(clip.Cell(9, 1280f, 960f, AtlasFrames.HalfTexel), clip.Cell(10, 1280f, 960f, AtlasFrames.HalfTexel));
        }

        [TestCase(0, 4, 4, 6f, 0, 0f, 0f, float.NaN, 0f, 1f)]
        [TestCase(16, 0, 4, 6f, 0, 0f, 0f, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 0, 6f, 0, 0f, 0f, float.NaN, 0f, 1f)]
        [TestCase(17, 4, 4, 6f, 0, 0f, 0f, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 4, 0f, 0, 0f, 0f, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 4, float.NaN, 0, 0f, 0f, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 4, float.PositiveInfinity, 0, 0f, 0f, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 4, 6f, 7, 0f, 0f, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 4, 6f, 0, -1f, 0f, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 4, 6f, 0, float.NaN, 0f, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 4, 6f, 0, 2f, 1f, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 4, 6f, 0, 0f, float.PositiveInfinity, float.NaN, 0f, 1f)]
        [TestCase(16, 4, 4, 6f, 1, 1f, 2f, 3f, 0f, 1f)]
        [TestCase(16, 4, 4, 6f, 1, 1f, 2f, float.NegativeInfinity, 0f, 1f)]
        [TestCase(16, 4, 4, 6f, 0, 0f, 0f, float.NaN, 0.5f, 1f)]
        [TestCase(16, 4, 4, 6f, 0, 0f, 0f, float.NaN, 0f, 0f)]
        [TestCase(4097, 65, 65, 6f, 0, 0f, 0f, float.NaN, 0f, 1f)]
        public void Constructor_BrokenArguments_Throws(int frames, int cols, int rows, float fps, int mode, float start, float end, float peak, float rectX, float rectWidth)
        {
            Assert.Throws<ArgumentException>(() => new AtlasClip(frames, cols, rows, fps, (AtlasClipMode)mode, start, end, peak, new Vector4(rectX, 0f, rectWidth, 1f)));
        }

        private static string AssertFails(string json)
        {
            Assert.IsFalse(AtlasClip.TryParse(json, out var clip, out var error));
            Assert.IsNull(clip);
            Assert.IsFalse(string.IsNullOrEmpty(error), "no error message");
            Assert.IsFalse(AtlasClip.TryParse(json, out var shortClip));
            Assert.IsNull(shortClip);
            return error;
        }
    }
}
