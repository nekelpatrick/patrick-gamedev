using System;
using NUnit.Framework;
using PatrickGamedev.Core.Animation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TechDemo.Tests
{
    public class CardClipTests
    {
        private const int AtlasWidth = 1792;
        private const int AtlasHeight = 1344;

        private static readonly Vector4 Padded = new Vector4(0.1444f, 0.1444f, 0.7111f, 0.7111f);

        private Texture2D _atlas;

        [SetUp]
        public void SetUp()
        {
            _atlas = new Texture2D(AtlasWidth, AtlasHeight, TextureFormat.Alpha8, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_atlas);
        }

        [Test]
        public void CardClip_BoundAtlas_InsetsEveryCellHalfATexelOfThatAtlas()
        {
            var source = Strike();
            var clip = new CardClip(_atlas, source);
            for (var i = 0; i < source.Frames; i++)
            {
                Assert.AreEqual(source.Cell(i, AtlasWidth, AtlasHeight, AtlasFrames.HalfTexel), clip.Cell(i), "frame " + i);
            }
        }

        [Test]
        public void CardClip_WholeCellOnTheMesh_KeepsEveryBilinearTapInsideItsOwnCell()
        {
            var source = Strike();
            var clip = new CardClip(_atlas, source);
            var left = AtlasFrames.CellToCard(0f, Padded.x, Padded.z);
            var right = AtlasFrames.CellToCard(1f, Padded.x, Padded.z);
            var bottom = AtlasFrames.CellToCard(0f, Padded.y, Padded.w);
            var top = AtlasFrames.CellToCard(1f, Padded.y, Padded.w);
            for (var i = 0; i < source.Frames; i++)
            {
                var plain = AtlasFrames.CellScaleOffset(i, source.Cols, source.Rows);
                var cell = clip.Cell(i);
                Assert.AreEqual(plain.z * AtlasWidth + 0.5f, (left * cell.x + cell.z) * AtlasWidth, 0.01f, "left edge of frame " + i);
                Assert.AreEqual((plain.z + plain.x) * AtlasWidth - 0.5f, (right * cell.x + cell.z) * AtlasWidth, 0.01f, "right edge of frame " + i);
                Assert.AreEqual(plain.w * AtlasHeight + 0.5f, (bottom * cell.y + cell.w) * AtlasHeight, 0.01f, "bottom edge of frame " + i);
                Assert.AreEqual((plain.w + plain.y) * AtlasHeight - 0.5f, (top * cell.y + cell.w) * AtlasHeight, 0.01f, "top edge of frame " + i);
            }
        }

        [Test]
        public void CardClip_NoAtlas_PlaysThePlainCells()
        {
            var source = Strike();
            var clip = new CardClip(null, source);
            for (var i = 0; i < source.Frames; i++)
            {
                Assert.AreEqual(source.Cell(i), clip.Cell(i), "frame " + i);
            }
        }

        [Test]
        public void CardClip_Timing_ReadsTheSourceClip()
        {
            var source = Strike();
            var clip = new CardClip(_atlas, source);
            Assert.AreSame(_atlas, clip.Atlas);
            Assert.AreSame(source, clip.Source);
            Assert.AreEqual(source.Frames, clip.Frames);
            Assert.AreEqual(source.Cols, clip.Cols);
            Assert.AreEqual(source.Rows, clip.Rows);
            Assert.AreEqual(source.Fps, clip.Fps);
            Assert.AreEqual(source.PeakFrame, clip.PeakFrame);
            Assert.AreEqual(source.Seconds, clip.Seconds);
            Assert.AreEqual(source.CardRect, clip.CardRect);
        }

        [Test]
        public void CardClip_NoSource_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new CardClip(_atlas, null));
        }

        private static AtlasClip Strike()
        {
            return new AtlasClip(12, 4, 3, 4.889f, AtlasClipMode.OneShot, 0.75f, 3f, 2.208f, Padded);
        }
    }
}
