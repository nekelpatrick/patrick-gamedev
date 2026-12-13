using System;
using UnityEngine;

namespace PatrickGamedev.Core.Editor
{
    public static class CellGutter
    {
        public static bool Cleared(int texel, int size, int cells, float halfWidth)
        {
            if (size <= 0 || cells <= 0)
            {
                return false;
            }
            var span = (float)size / cells;
            if (!Keeps(span, halfWidth))
            {
                return false;
            }
            var cell = (texel + 0.5f) / span;
            var boundary = Mathf.Round(cell);
            return Mathf.Abs(cell - boundary) * span < halfWidth;
        }

        public static bool Keeps(float span, float halfWidth)
        {
            return span >= 2f * halfWidth + 1f;
        }

        public static int Clear(Color32[] pixels, int width, int height, int cols, int rows, float halfWidth)
        {
            if (pixels == null || width <= 0 || height <= 0 || pixels.Length < width * height)
            {
                return 0;
            }
            var clearColumns = new bool[width];
            for (var x = 0; x < width; x++)
            {
                clearColumns[x] = Cleared(x, width, cols, halfWidth);
            }
            var cleared = 0;
            var empty = new Color32(0, 0, 0, 0);
            for (var y = 0; y < height; y++)
            {
                var row = Cleared(y, height, rows, halfWidth);
                var start = y * width;
                for (var x = 0; x < width; x++)
                {
                    if (row || clearColumns[x])
                    {
                        pixels[start + x] = empty;
                        cleared++;
                    }
                }
            }
            return cleared;
        }

        public static int ClearMips(Texture2D texture, int cols, int rows, float halfWidth)
        {
            if (texture == null)
            {
                throw new ArgumentNullException(nameof(texture));
            }
            var cleared = 0;
            for (var level = 1; level < texture.mipmapCount; level++)
            {
                var width = Mathf.Max(1, texture.width >> level);
                var height = Mathf.Max(1, texture.height >> level);
                var pixels = texture.GetPixels32(level);
                var count = Clear(pixels, width, height, cols, rows, halfWidth);
                if (count > 0)
                {
                    texture.SetPixels32(pixels, level);
                    cleared += count;
                }
            }
            return cleared;
        }
    }
}
