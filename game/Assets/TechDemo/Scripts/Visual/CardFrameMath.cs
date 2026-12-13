using UnityEngine;

namespace TechDemo
{
    public static class CardFrameMath
    {
        private const float Edge = 0.0001f;
        private const float RectSlack = 0.001f;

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
            index = Mathf.Clamp(index, 0, cols * rows - 1);
            int col = index % cols;
            int row = index / cols;
            float width = 1f / cols;
            float height = 1f / rows;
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
            if (atlasHeight <= 0f || cols < 1 || rows < 1 || cardRect.w <= Edge)
            {
                return 0f;
            }
            return atlasWidth * rows / (atlasHeight * cols) * cardRect.z / cardRect.w;
        }

        public static bool ValidCardRect(Vector4 cardRect)
        {
            return cardRect.x >= 0f && cardRect.y >= 0f && cardRect.z > Edge && cardRect.w > Edge && cardRect.x + cardRect.z <= 1f + RectSlack && cardRect.y + cardRect.w <= 1f + RectSlack;
        }

        public static float FlipScale(float facing, float target, float minWidth)
        {
            float width = Mathf.Sin(facing * Mathf.PI * 0.5f);
            if (width > -minWidth && width < minWidth)
            {
                width = target >= 0f ? minWidth : -minWidth;
            }
            return width;
        }

        public static int LoopFrame(float seconds, float fps, int frames)
        {
            if (frames <= 1 || fps <= 0f)
            {
                return 0;
            }
            int index = Mathf.FloorToInt(seconds * fps + Edge) % frames;
            return index < 0 ? index + frames : index;
        }

        public static int PeakFrame(float startSeconds, float endSeconds, float peakSeconds, int frames)
        {
            if (frames <= 1)
            {
                return 0;
            }
            float span = endSeconds - startSeconds;
            float share = span > 0f && !float.IsNaN(peakSeconds) ? Mathf.Clamp01((peakSeconds - startSeconds) / span) : 0.5f;
            return Mathf.FloorToInt(share * (frames - 1) + 0.5f);
        }

        public static float StrikeRecover(int frames, int peak, float lead, float min, float max)
        {
            peak = Mathf.Clamp(peak, 0, Mathf.Max(0, frames - 1));
            float natural = peak > 0 ? (frames - peak) * lead / peak : max;
            return Mathf.Clamp(natural, min, max);
        }

        public static int StrikeFrame(float seconds, int frames, int peak, float lead, float recover)
        {
            if (frames <= 1 || seconds <= 0f)
            {
                return 0;
            }
            peak = Mathf.Clamp(peak, 0, frames - 1);
            if (seconds < lead)
            {
                return peak == 0 ? 0 : Mathf.Min(peak - 1, Mathf.FloorToInt(seconds / lead * peak + Edge));
            }
            float progress = recover > 0f ? (seconds - lead) / recover : 1f;
            return Mathf.Min(frames - 1, peak + Mathf.FloorToInt(progress * (frames - peak) + Edge));
        }

        public static float StrikePoseTime(float seconds, float lead, float recover, float poseLead, float poseRecover)
        {
            if (seconds < lead)
            {
                return lead > 0f ? seconds / lead * poseLead : poseLead;
            }
            float progress = recover > 0f ? Mathf.Clamp01((seconds - lead) / recover) : 1f;
            return poseLead + progress * poseRecover;
        }

        public static float StrideRate(float speed, float cycleSeconds, float cycleMeters, float min, float max)
        {
            if (cycleMeters <= Edge || cycleSeconds <= Edge)
            {
                return max;
            }
            return Mathf.Clamp(speed * cycleSeconds / cycleMeters, min, max);
        }

        public static bool Walking(bool walking, float speed, float startSpeed, float stopSpeed)
        {
            return walking ? speed > stopSpeed : speed > startSpeed;
        }
    }
}
