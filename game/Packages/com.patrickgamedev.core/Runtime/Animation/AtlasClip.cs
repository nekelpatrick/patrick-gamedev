using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace PatrickGamedev.Core.Animation
{
    public sealed class AtlasClip
    {
        public static readonly Vector4 FullCell = new Vector4(0f, 0f, 1f, 1f);

        public const int MaxFrames = 4096;

        private const int MaxDepth = 32;
        private const int FramesBit = 1;
        private const int ColsBit = 2;
        private const int RowsBit = 4;
        private const int FpsBit = 8;
        private const int ModeBit = 16;
        private const int StartBit = 32;
        private const int EndBit = 64;
        private const int PeakBit = 128;
        private const int RectBit = 256;

        private readonly Vector4[] _cells;

        public AtlasClip(int frames, int cols, int rows, float fps, AtlasClipMode mode, float startSeconds, float endSeconds, float peakSeconds, Vector4 cardRect)
        {
            var error = Check(frames, cols, rows, fps, mode, startSeconds, endSeconds, peakSeconds, cardRect);
            if (error != null)
            {
                throw new ArgumentException(error);
            }
            Frames = frames;
            Cols = cols;
            Rows = rows;
            Fps = fps;
            Mode = mode;
            StartSeconds = startSeconds;
            EndSeconds = endSeconds;
            PeakSeconds = peakSeconds;
            CardRect = cardRect;
            Seconds = frames / fps;
            PeakFrame = AtlasFrames.PeakFrame(startSeconds, endSeconds, peakSeconds, frames);
            _cells = new Vector4[frames];
            for (var i = 0; i < frames; i++)
            {
                _cells[i] = AtlasFrames.FitCell(AtlasFrames.CellScaleOffset(i, cols, rows), cardRect);
            }
        }

        public int Frames { get; }

        public int Cols { get; }

        public int Rows { get; }

        public float Fps { get; }

        public AtlasClipMode Mode { get; }

        public bool IsLoop => Mode == AtlasClipMode.Loop;

        public float StartSeconds { get; }

        public float EndSeconds { get; }

        public float PeakSeconds { get; }

        public bool HasPeak => !float.IsNaN(PeakSeconds);

        public int PeakFrame { get; }

        public Vector4 CardRect { get; }

        public float Seconds { get; }

        public Vector4 Cell(int index)
        {
            return _cells[Mathf.Clamp(index, 0, Frames - 1)];
        }

        public Vector4 Cell(int index, float atlasWidth, float atlasHeight, float insetTexels)
        {
            var cell = AtlasFrames.CellScaleOffset(Mathf.Clamp(index, 0, Frames - 1), Cols, Rows, atlasWidth, atlasHeight, insetTexels);
            return AtlasFrames.FitCell(cell, CardRect);
        }

        public static bool TryParse(string json, out AtlasClip clip)
        {
            return TryParse(json, out clip, out _);
        }

        public static bool TryParse(string json, out AtlasClip clip, out string error)
        {
            clip = null;
            if (string.IsNullOrEmpty(json))
            {
                error = "The atlas json is empty.";
                return false;
            }
            var at = SkipSpace(json, json[0] == '﻿' ? 1 : 0);
            if (at >= json.Length || json[at] != '{')
            {
                error = "The atlas json is not an object.";
                return false;
            }
            var seen = 0;
            var frames = 0d;
            var cols = 0d;
            var rows = 0d;
            var fps = 0d;
            var start = 0d;
            var end = 0d;
            var peak = double.NaN;
            var mode = AtlasClipMode.Loop;
            var rect = FullCell;
            at = SkipSpace(json, at + 1);
            if (at < json.Length && json[at] == '}')
            {
                at++;
            }
            else
            {
                while (true)
                {
                    if (!ReadString(json, ref at, out var key))
                    {
                        error = "Expected a quoted key at character " + at + ".";
                        return false;
                    }
                    at = SkipSpace(json, at);
                    if (at >= json.Length || json[at] != ':')
                    {
                        error = "Expected : after \"" + key + "\".";
                        return false;
                    }
                    at = SkipSpace(json, at + 1);
                    var bit = KeyBit(key);
                    if ((seen & bit) != 0)
                    {
                        error = "\"" + key + "\" appears twice.";
                        return false;
                    }
                    seen |= bit;
                    if (!ReadField(json, ref at, key, ref frames, ref cols, ref rows, ref fps, ref start, ref end, ref peak, ref mode, ref rect, out error))
                    {
                        return false;
                    }
                    at = SkipSpace(json, at);
                    if (at < json.Length && json[at] == ',')
                    {
                        at = SkipSpace(json, at + 1);
                        continue;
                    }
                    if (at < json.Length && json[at] == '}')
                    {
                        at++;
                        break;
                    }
                    error = "Expected , or } after \"" + key + "\".";
                    return false;
                }
            }
            if (SkipSpace(json, at) != json.Length)
            {
                error = "Text follows the atlas object.";
                return false;
            }
            if (!Count(frames, seen, FramesBit, "frames", out var frameCount, out error) || !Count(cols, seen, ColsBit, "cols", out var colCount, out error) || !Count(rows, seen, RowsBit, "rows", out var rowCount, out error))
            {
                return false;
            }
            if ((seen & FpsBit) == 0)
            {
                error = "\"fps\" is missing.";
                return false;
            }
            var startSeconds = (float)start;
            var endSeconds = (seen & EndBit) != 0 ? (float)end : startSeconds;
            error = Check(frameCount, colCount, rowCount, (float)fps, mode, startSeconds, endSeconds, (float)peak, rect);
            if (error != null)
            {
                return false;
            }
            clip = new AtlasClip(frameCount, colCount, rowCount, (float)fps, mode, startSeconds, endSeconds, (float)peak, rect);
            return true;
        }

        private static string Check(int frames, int cols, int rows, float fps, AtlasClipMode mode, float startSeconds, float endSeconds, float peakSeconds, Vector4 cardRect)
        {
            if (frames < 1 || cols < 1 || rows < 1)
            {
                return "\"frames\", \"cols\" and \"rows\" must be 1 or more.";
            }
            if (frames > MaxFrames)
            {
                return "\"frames\" must be " + MaxFrames + " or fewer.";
            }
            if ((long)cols * rows < frames)
            {
                return "\"frames\" is more than \"cols\" times \"rows\".";
            }
            if (!(fps > 0f) || float.IsInfinity(fps))
            {
                return "\"fps\" must be finite and above 0.";
            }
            if (mode != AtlasClipMode.Loop && mode != AtlasClipMode.OneShot)
            {
                return "\"mode\" must be \"loop\" or \"oneshot\".";
            }
            if (!(startSeconds >= 0f) || float.IsInfinity(startSeconds))
            {
                return "\"startSeconds\" must be finite and 0 or more.";
            }
            if (!(endSeconds >= startSeconds) || float.IsInfinity(endSeconds))
            {
                return "\"endSeconds\" must be finite and not before \"startSeconds\".";
            }
            if (!float.IsNaN(peakSeconds) && (peakSeconds < startSeconds || peakSeconds > endSeconds))
            {
                return "\"peakSeconds\" must lie between \"startSeconds\" and \"endSeconds\".";
            }
            if (!AtlasFrames.ValidCardRect(cardRect))
            {
                return "\"cardRect\" must be [x, y, width, height] inside the cell.";
            }
            return null;
        }

        private static bool ReadField(string json, ref int at, string key, ref double frames, ref double cols, ref double rows, ref double fps, ref double start, ref double end, ref double peak, ref AtlasClipMode mode, ref Vector4 rect, out string error)
        {
            bool ok;
            switch (key)
            {
                case "frames":
                    ok = ReadNumber(json, ref at, out frames);
                    break;
                case "cols":
                    ok = ReadNumber(json, ref at, out cols);
                    break;
                case "rows":
                    ok = ReadNumber(json, ref at, out rows);
                    break;
                case "fps":
                    ok = ReadNumber(json, ref at, out fps);
                    break;
                case "startSeconds":
                    ok = ReadNumber(json, ref at, out start);
                    break;
                case "endSeconds":
                    ok = ReadNumber(json, ref at, out end);
                    break;
                case "peakSeconds":
                    ok = ReadLiteral(json, ref at, "null") || ReadNumber(json, ref at, out peak);
                    break;
                case "mode":
                    ok = ReadString(json, ref at, out var text) && TryMode(text, out mode);
                    if (!ok)
                    {
                        error = "\"mode\" must be \"loop\" or \"oneshot\".";
                        return false;
                    }
                    break;
                case "cardRect":
                    ok = ReadRect(json, ref at, out rect);
                    break;
                default:
                    ok = SkipValue(json, ref at, 0);
                    break;
            }
            error = ok ? null : "The value of \"" + key + "\" is malformed.";
            return ok;
        }

        private static int KeyBit(string key)
        {
            switch (key)
            {
                case "frames":
                    return FramesBit;
                case "cols":
                    return ColsBit;
                case "rows":
                    return RowsBit;
                case "fps":
                    return FpsBit;
                case "mode":
                    return ModeBit;
                case "startSeconds":
                    return StartBit;
                case "endSeconds":
                    return EndBit;
                case "peakSeconds":
                    return PeakBit;
                case "cardRect":
                    return RectBit;
                default:
                    return 0;
            }
        }

        private static bool Count(double value, int seen, int bit, string key, out int count, out string error)
        {
            count = 0;
            if ((seen & bit) == 0)
            {
                error = "\"" + key + "\" is missing.";
                return false;
            }
            if (!(value >= 1d) || value > int.MaxValue || Math.Floor(value) != value)
            {
                error = "\"" + key + "\" must be a whole number of 1 or more.";
                return false;
            }
            count = (int)value;
            error = null;
            return true;
        }

        private static bool TryMode(string text, out AtlasClipMode mode)
        {
            if (string.Equals(text, "loop", StringComparison.Ordinal))
            {
                mode = AtlasClipMode.Loop;
                return true;
            }
            if (string.Equals(text, "oneshot", StringComparison.Ordinal))
            {
                mode = AtlasClipMode.OneShot;
                return true;
            }
            mode = AtlasClipMode.Loop;
            return false;
        }

        private static bool ReadRect(string json, ref int at, out Vector4 rect)
        {
            rect = FullCell;
            if (at >= json.Length || json[at] != '[')
            {
                return false;
            }
            var i = SkipSpace(json, at + 1);
            var read = Vector4.zero;
            for (var axis = 0; axis < 4; axis++)
            {
                if (!ReadNumber(json, ref i, out var value))
                {
                    return false;
                }
                read[axis] = (float)value;
                i = SkipSpace(json, i);
                var expected = axis < 3 ? ',' : ']';
                if (i >= json.Length || json[i] != expected)
                {
                    return false;
                }
                i = axis < 3 ? SkipSpace(json, i + 1) : i + 1;
            }
            at = i;
            rect = read;
            return true;
        }

        private static bool SkipValue(string json, ref int at, int depth)
        {
            if (depth > MaxDepth || at >= json.Length)
            {
                return false;
            }
            var c = json[at];
            if (c == '"')
            {
                return ReadString(json, ref at, out _);
            }
            if (c == '{')
            {
                return SkipObject(json, ref at, depth);
            }
            if (c == '[')
            {
                return SkipArray(json, ref at, depth);
            }
            if (c == '-' || IsDigit(c))
            {
                return ReadNumber(json, ref at, out _);
            }
            return ReadLiteral(json, ref at, "true") || ReadLiteral(json, ref at, "false") || ReadLiteral(json, ref at, "null");
        }

        private static bool SkipObject(string json, ref int at, int depth)
        {
            var i = SkipSpace(json, at + 1);
            if (i < json.Length && json[i] == '}')
            {
                at = i + 1;
                return true;
            }
            while (true)
            {
                if (!ReadString(json, ref i, out _))
                {
                    return false;
                }
                i = SkipSpace(json, i);
                if (i >= json.Length || json[i] != ':')
                {
                    return false;
                }
                i = SkipSpace(json, i + 1);
                if (!SkipValue(json, ref i, depth + 1))
                {
                    return false;
                }
                i = SkipSpace(json, i);
                if (i < json.Length && json[i] == ',')
                {
                    i = SkipSpace(json, i + 1);
                    continue;
                }
                if (i < json.Length && json[i] == '}')
                {
                    at = i + 1;
                    return true;
                }
                return false;
            }
        }

        private static bool SkipArray(string json, ref int at, int depth)
        {
            var i = SkipSpace(json, at + 1);
            if (i < json.Length && json[i] == ']')
            {
                at = i + 1;
                return true;
            }
            while (true)
            {
                if (!SkipValue(json, ref i, depth + 1))
                {
                    return false;
                }
                i = SkipSpace(json, i);
                if (i < json.Length && json[i] == ',')
                {
                    i = SkipSpace(json, i + 1);
                    continue;
                }
                if (i < json.Length && json[i] == ']')
                {
                    at = i + 1;
                    return true;
                }
                return false;
            }
        }

        private static bool ReadLiteral(string json, ref int at, string word)
        {
            if (at + word.Length > json.Length || string.CompareOrdinal(json, at, word, 0, word.Length) != 0)
            {
                return false;
            }
            at += word.Length;
            return true;
        }

        private static bool ReadNumber(string json, ref int at, out double value)
        {
            value = 0d;
            var i = at;
            if (i < json.Length && json[i] == '-')
            {
                i++;
            }
            if (i >= json.Length || !IsDigit(json[i]))
            {
                return false;
            }
            if (json[i] == '0')
            {
                i++;
            }
            else
            {
                i = SkipDigits(json, i);
            }
            if (i < json.Length && json[i] == '.')
            {
                i++;
                if (i >= json.Length || !IsDigit(json[i]))
                {
                    return false;
                }
                i = SkipDigits(json, i);
            }
            if (i < json.Length && (json[i] == 'e' || json[i] == 'E'))
            {
                i++;
                if (i < json.Length && (json[i] == '+' || json[i] == '-'))
                {
                    i++;
                }
                if (i >= json.Length || !IsDigit(json[i]))
                {
                    return false;
                }
                i = SkipDigits(json, i);
            }
            if (!double.TryParse(json.Substring(at, i - at), NumberStyles.Float, CultureInfo.InvariantCulture, out value) || double.IsInfinity(value) || double.IsNaN(value))
            {
                value = 0d;
                return false;
            }
            at = i;
            return true;
        }

        private static bool ReadString(string json, ref int at, out string value)
        {
            value = null;
            if (at >= json.Length || json[at] != '"')
            {
                return false;
            }
            var i = at + 1;
            var run = i;
            StringBuilder builder = null;
            while (i < json.Length)
            {
                var c = json[i];
                if (c == '"')
                {
                    if (builder == null)
                    {
                        value = json.Substring(run, i - run);
                    }
                    else
                    {
                        value = builder.Append(json, run, i - run).ToString();
                    }
                    at = i + 1;
                    return true;
                }
                if (c < ' ')
                {
                    return false;
                }
                if (c != '\\')
                {
                    i++;
                    continue;
                }
                if (builder == null)
                {
                    builder = new StringBuilder();
                }
                builder.Append(json, run, i - run);
                if (i + 1 >= json.Length)
                {
                    return false;
                }
                var escaped = json[i + 1];
                var width = 2;
                switch (escaped)
                {
                    case '"':
                    case '\\':
                    case '/':
                        builder.Append(escaped);
                        break;
                    case 'b':
                        builder.Append('\b');
                        break;
                    case 'f':
                        builder.Append('\f');
                        break;
                    case 'n':
                        builder.Append('\n');
                        break;
                    case 'r':
                        builder.Append('\r');
                        break;
                    case 't':
                        builder.Append('\t');
                        break;
                    case 'u':
                        if (i + 6 > json.Length || !int.TryParse(json.Substring(i + 2, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
                        {
                            return false;
                        }
                        builder.Append((char)code);
                        width = 6;
                        break;
                    default:
                        return false;
                }
                i += width;
                run = i;
            }
            return false;
        }

        private static int SkipDigits(string json, int at)
        {
            while (at < json.Length && IsDigit(json[at]))
            {
                at++;
            }
            return at;
        }

        private static int SkipSpace(string json, int at)
        {
            while (at < json.Length && (json[at] == ' ' || json[at] == '\t' || json[at] == '\n' || json[at] == '\r'))
            {
                at++;
            }
            return at;
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }
    }
}
