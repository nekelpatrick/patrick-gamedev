using System;
using System.Globalization;
using UnityEngine;

namespace TechDemo
{
    public sealed class CardClip
    {
        private const float DefaultFps = 12f;

        public static readonly Vector4 FullCard = new Vector4(0f, 0f, 1f, 1f);

        private readonly Vector4[] _cells;

        public CardClip(Texture2D atlas, int frames, int cols, int rows, float fps, int peakFrame) : this(atlas, frames, cols, rows, fps, peakFrame, FullCard)
        {
        }

        public CardClip(Texture2D atlas, int frames, int cols, int rows, float fps, int peakFrame, Vector4 cardRect)
        {
            Atlas = atlas;
            Cols = Mathf.Max(1, cols);
            Rows = Mathf.Max(1, rows);
            Frames = Mathf.Clamp(frames, 1, Cols * Rows);
            Fps = fps > 0.01f ? fps : DefaultFps;
            PeakFrame = Mathf.Clamp(peakFrame, 0, Frames - 1);
            Seconds = Frames / Fps;
            CardRect = CardFrameMath.ValidCardRect(cardRect) ? cardRect : FullCard;
            _cells = new Vector4[Frames];
            for (int i = 0; i < Frames; i++)
            {
                _cells[i] = CardFrameMath.FitCell(CardFrameMath.CellScaleOffset(i, Cols, Rows), CardRect);
            }
        }

        public Texture2D Atlas { get; }

        public Vector4 CardRect { get; }

        public int Frames { get; }

        public int Cols { get; }

        public int Rows { get; }

        public float Fps { get; }

        public int PeakFrame { get; }

        public float Seconds { get; }

        public Vector4 Cell(int index)
        {
            return _cells[Mathf.Clamp(index, 0, Frames - 1)];
        }

        public static bool TryParse(string json, Texture2D atlas, out CardClip clip)
        {
            clip = null;
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }
            if (!TryNumber(json, "frames", out float frames) || !TryNumber(json, "cols", out float cols) || !TryNumber(json, "rows", out float rows) || !TryNumber(json, "fps", out float fps))
            {
                return false;
            }
            int frameCount = Mathf.RoundToInt(frames);
            int colCount = Mathf.RoundToInt(cols);
            int rowCount = Mathf.RoundToInt(rows);
            if (frameCount < 1 || colCount < 1 || rowCount < 1 || frameCount > colCount * rowCount || fps <= 0f)
            {
                return false;
            }
            TryNumber(json, "startSeconds", out float start);
            TryNumber(json, "endSeconds", out float end);
            if (!TryNumber(json, "peakSeconds", out float peak))
            {
                peak = float.NaN;
            }
            if (!TryRect(json, "cardRect", out var cardRect))
            {
                return false;
            }
            clip = new CardClip(atlas, frameCount, colCount, rowCount, fps, CardFrameMath.PeakFrame(start, end, peak, frameCount), cardRect);
            return true;
        }

        private static bool TryRect(string json, string key, out Vector4 rect)
        {
            rect = FullCard;
            int at = ValueStart(json, key);
            if (at < 0)
            {
                return json.IndexOf("\"" + key + "\"", StringComparison.Ordinal) < 0;
            }
            if (json[at] != '[')
            {
                return false;
            }
            at++;
            var read = Vector4.zero;
            for (int i = 0; i < 4; i++)
            {
                at = SkipSpace(json, at);
                int end = at;
                while (end < json.Length && IsNumberChar(json[end]))
                {
                    end++;
                }
                if (end == at || !float.TryParse(json.Substring(at, end - at), NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                {
                    return false;
                }
                read[i] = value;
                at = SkipSpace(json, end);
                char expected = i < 3 ? ',' : ']';
                if (at >= json.Length || json[at] != expected)
                {
                    return false;
                }
                at++;
            }
            if (!CardFrameMath.ValidCardRect(read))
            {
                return false;
            }
            rect = read;
            return true;
        }

        private static int SkipSpace(string json, int at)
        {
            while (at < json.Length && char.IsWhiteSpace(json[at]))
            {
                at++;
            }
            return at;
        }

        private static bool TryNumber(string json, string key, out float value)
        {
            value = 0f;
            int start = ValueStart(json, key);
            if (start < 0)
            {
                return false;
            }
            int end = start;
            while (end < json.Length && IsNumberChar(json[end]))
            {
                end++;
            }
            return end > start && float.TryParse(json.Substring(start, end - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static int ValueStart(string json, string key)
        {
            string quoted = "\"" + key + "\"";
            int at = json.IndexOf(quoted, StringComparison.Ordinal);
            if (at < 0)
            {
                return -1;
            }
            at += quoted.Length;
            while (at < json.Length && char.IsWhiteSpace(json[at]))
            {
                at++;
            }
            if (at >= json.Length || json[at] != ':')
            {
                return -1;
            }
            at++;
            while (at < json.Length && char.IsWhiteSpace(json[at]))
            {
                at++;
            }
            return at < json.Length ? at : -1;
        }

        private static bool IsNumberChar(char c)
        {
            return (c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E';
        }
    }
}
