using System;
using UnityEngine;

namespace PatrickGamedev.Core.Animation
{
    public static class AtlasFrames
    {
        public const float HalfTexel = 0.5f;

        private const float Edge = 0.0001f;
        private const float RectSlack = 0.001f;

        public static Vector4 CellScaleOffset(int index, int cols, int rows, float atlasWidth, float atlasHeight, float insetTexels)
        {
            var cell = CellScaleOffset(index, cols, rows);
            if (!(insetTexels > 0f) || float.IsInfinity(insetTexels) || !(atlasWidth > 0f) || !(atlasHeight > 0f) || float.IsInfinity(atlasWidth) || float.IsInfinity(atlasHeight))
            {
                return cell;
            }
            var insetX = Mathf.Min(insetTexels / atlasWidth, cell.x * 0.5f);
            var insetY = Mathf.Min(insetTexels / atlasHeight, cell.y * 0.5f);
            return new Vector4(cell.x - 2f * insetX, cell.y - 2f * insetY, cell.z + insetX, cell.w + insetY);
        }

        public static Vector4 CellScaleOffset(int index, int cols, int rows)
        {
            if (cols < 1)
            {
                cols = 1;
            }
            if (rows < 1)
            {
                rows = 1;
            }
            var last = (int)Math.Min((long)cols * rows - 1L, int.MaxValue);
            index = Mathf.Clamp(index, 0, last);
            var col = index % cols;
            var row = index / cols;
            var width = 1f / cols;
            var height = 1f / rows;
            return new Vector4(width, height, col * width, (rows - 1 - row) * height);
        }

        public static Vector4 FitCell(Vector4 cell, Vector4 cardRect)
        {
            return new Vector4(cell.x * cardRect.z, cell.y * cardRect.w, cell.z + cell.x * cardRect.x, cell.w + cell.y * cardRect.y);
        }

        public static float CellToCard(float cellValue, float rectStart, float rectSize)
        {
            return rectSize > Edge ? (cellValue - rectStart) / rectSize : cellValue;
        }

        public static float FramedAspect(float atlasWidth, float atlasHeight, int cols, int rows, Vector4 cardRect)
        {
            if (!(atlasWidth > 0f) || !(atlasHeight > 0f) || cols < 1 || rows < 1 || !(cardRect.w > Edge))
            {
                return 0f;
            }
            return atlasWidth * rows / (atlasHeight * cols) * cardRect.z / cardRect.w;
        }

        public static bool ValidCardRect(Vector4 cardRect)
        {
            return cardRect.x >= 0f && cardRect.y >= 0f && cardRect.z > Edge && cardRect.w > Edge && cardRect.x + cardRect.z <= 1f + RectSlack && cardRect.y + cardRect.w <= 1f + RectSlack;
        }

        public static int LoopFrame(float seconds, float fps, int frames)
        {
            if (frames <= 1 || !(fps > 0f))
            {
                return 0;
            }
            var position = (double)seconds * fps + Edge;
            if (double.IsNaN(position) || double.IsInfinity(position))
            {
                return 0;
            }
            var wrapped = position % frames;
            if (wrapped < 0d)
            {
                wrapped += frames;
            }
            var index = (int)wrapped;
            return index < frames ? index : frames - 1;
        }

        public static int PeakFrame(float startSeconds, float endSeconds, float peakSeconds, int frames)
        {
            if (frames <= 1)
            {
                return 0;
            }
            var span = endSeconds - startSeconds;
            var share = span > 0f && !float.IsNaN(peakSeconds) ? Mathf.Clamp01((peakSeconds - startSeconds) / span) : 0.5f;
            return Mathf.FloorToInt(share * (frames - 1) + 0.5f);
        }

        public static float StrikeRecover(int frames, int peakFrame, float impactSeconds, float minSeconds, float maxSeconds)
        {
            peakFrame = Mathf.Clamp(peakFrame, 0, Mathf.Max(0, frames - 1));
            var natural = peakFrame > 0 ? (frames - peakFrame) * impactSeconds / peakFrame : maxSeconds;
            if (float.IsNaN(natural))
            {
                natural = maxSeconds;
            }
            return Mathf.Clamp(natural, minSeconds, maxSeconds);
        }

        public static int StrikeFrame(float seconds, int frames, int peakFrame, float impactSeconds, float recoverSeconds)
        {
            if (frames <= 1 || !(seconds > 0f))
            {
                return 0;
            }
            peakFrame = Mathf.Clamp(peakFrame, 0, frames - 1);
            if (seconds < impactSeconds)
            {
                return peakFrame == 0 ? 0 : Mathf.Min(peakFrame - 1, Mathf.FloorToInt(seconds / impactSeconds * peakFrame + Edge));
            }
            var progress = 1f;
            if (recoverSeconds > 0f)
            {
                var share = (seconds - impactSeconds) / recoverSeconds;
                if (share < 1f)
                {
                    progress = share;
                }
            }
            return Mathf.Min(frames - 1, peakFrame + Mathf.FloorToInt(progress * (frames - peakFrame) + Edge));
        }

        public static float StrideRate(float speed, float cycleSeconds, float cycleMeters, float minRate, float maxRate)
        {
            if (!(cycleMeters > Edge) || !(cycleSeconds > Edge))
            {
                return maxRate;
            }
            var rate = speed * cycleSeconds / cycleMeters;
            if (float.IsNaN(rate))
            {
                return minRate;
            }
            return Mathf.Clamp(rate, minRate, maxRate);
        }
    }
}
