using System;
using NUnit.Framework;
using PatrickGamedev.Core.Editor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Tests
{
    public class CellGutterTests
    {
        [Test]
        public void Cleared_MipOfASixColumnAtlas_ClearsOnlyTheTexelsAtCellEdges()
        {
            const int width = 400;
            const int cols = 6;
            var cleared = 0;
            for (var x = 0; x < width; x++)
            {
                var span = (float)width / cols;
                var cell = (x + 0.5f) / span;
                var distance = Mathf.Abs(cell - Mathf.Round(cell)) * span;
                Assert.AreEqual(distance < 1f, CellGutter.Cleared(x, width, cols, 1f), "texel " + x);
                if (CellGutter.Cleared(x, width, cols, 1f))
                {
                    cleared++;
                }
            }
            Assert.That(cleared, Is.InRange(cols + 1, (cols + 1) * 2), "the gutter is not one or two texels at each cell edge");
            Assert.IsFalse(CellGutter.Cleared(33, width, cols, 1f), "a texel in the middle of a cell was cleared");
        }

        [Test]
        public void Cleared_NoCellsOrNoSize_ClearsNothing()
        {
            Assert.IsFalse(CellGutter.Cleared(0, 64, 0, 1f));
            Assert.IsFalse(CellGutter.Cleared(0, 0, 4, 1f));
            Assert.IsFalse(CellGutter.Cleared(0, 64, 4, 0f));
        }

        [Test]
        public void Clear_ThreeByTwoGrid_MakesEdgeTexelsTransparentAndKeepsTheRest()
        {
            const int width = 12;
            const int height = 8;
            var pixels = Opaque(width * height);
            var count = CellGutter.Clear(pixels, width, height, 3, 2, 1f);
            Assert.Greater(count, 0);
            Assert.AreEqual(0, pixels[0].a, "the corner texel kept its alpha");
            Assert.AreEqual(0, pixels[4 * width + 2].a, "the texel on the row boundary kept its alpha");
            Assert.AreEqual(0, pixels[2 * width + 4].a, "the texel on the column boundary kept its alpha");
            Assert.AreEqual(255, pixels[2 * width + 2].a, "a texel inside a cell was cleared");
        }

        [Test]
        public void Clear_NullOrShortBuffer_ReturnsZero()
        {
            Assert.AreEqual(0, CellGutter.Clear(null, 12, 8, 3, 2, 1f));
            Assert.AreEqual(0, CellGutter.Clear(Opaque(10), 12, 8, 3, 2, 1f));
        }

        [Test]
        public void ClearMips_FourByTwoGrid_KeepsTheTopLevelAndClearsEdgesBelowIt()
        {
            var texture = new Texture2D(64, 32, TextureFormat.RGBA32, true);
            try
            {
                for (var level = 0; level < texture.mipmapCount; level++)
                {
                    texture.SetPixels32(Opaque(Mathf.Max(1, 64 >> level) * Mathf.Max(1, 32 >> level)), level);
                }
                var count = CellGutter.ClearMips(texture, 4, 2, 1f);
                Assert.Greater(count, 0);
                foreach (var pixel in texture.GetPixels32(0))
                {
                    Assert.AreEqual(255, pixel.a, "the full-size level lost a texel");
                }
                var mip = texture.GetPixels32(1);
                Assert.AreEqual(0, mip[4 * 32 + 0].a, "the left edge of level 1 kept its alpha");
                Assert.AreEqual(0, mip[4 * 32 + 8].a, "the column boundary of level 1 kept its alpha");
                Assert.AreEqual(255, mip[4 * 32 + 4].a, "a texel inside a cell of level 1 was cleared");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void ClearMips_NullTexture_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CellGutter.ClearMips(null, 4, 2, 1f));
        }

        private static Color32[] Opaque(int count)
        {
            var pixels = new Color32[count];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(200, 100, 50, 255);
            }
            return pixels;
        }

        [Test]
        public void Cleared_CellsTwoTexelsWide_ClearsNothing()
        {
            for (var x = 0; x < 12; x++)
            {
                Assert.IsFalse(CellGutter.Cleared(x, 12, 6, 1f), "texel " + x + " of a two-texel cell was cleared");
            }
        }

        [Test]
        public void Cleared_CellsThreeTexelsWide_KeepsTheMiddleTexel()
        {
            Assert.IsTrue(CellGutter.Cleared(0, 18, 6, 1f));
            Assert.IsFalse(CellGutter.Cleared(1, 18, 6, 1f));
            Assert.IsTrue(CellGutter.Cleared(2, 18, 6, 1f));
        }

        [TestCase(3f, 1f, true)]
        [TestCase(2.99f, 1f, false)]
        [TestCase(2f, 0.5f, true)]
        [TestCase(5f, float.NaN, false)]
        public void Keeps_SpanAgainstTheGutter_NeedsOneInteriorTexel(float span, float halfWidth, bool expected)
        {
            Assert.AreEqual(expected, CellGutter.Keeps(span, halfWidth));
        }

        [Test]
        public void ClearMips_DownToOneTexel_LeavesEveryLevelAnOpaqueTexel()
        {
            var texture = new Texture2D(96, 48, TextureFormat.RGBA32, true);
            try
            {
                for (var level = 0; level < texture.mipmapCount; level++)
                {
                    texture.SetPixels32(Opaque(Mathf.Max(1, 96 >> level) * Mathf.Max(1, 48 >> level)), level);
                }
                CellGutter.ClearMips(texture, 6, 2, 1f);
                for (var level = 0; level < texture.mipmapCount; level++)
                {
                    var opaque = 0;
                    foreach (var pixel in texture.GetPixels32(level))
                    {
                        if (pixel.a == 255)
                        {
                            opaque++;
                        }
                    }
                    Assert.Greater(opaque, 0, "mip " + level + " went fully transparent");
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
