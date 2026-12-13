using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace PatrickGamedev.Core
{
    public sealed class RunLog
    {
        private readonly List<Entry> _entries;
        private string _runId = "run";

        public RunLog(int capacity = 4096)
        {
            _entries = new List<Entry>(capacity);
        }

        public int Count => _entries.Count;
        public string RunId => _runId;

        public void Begin(string runId)
        {
            _runId = string.IsNullOrEmpty(runId) ? "run" : runId;
            _entries.Clear();
        }

        public void Mark(string eventName, float time, float value = 0f)
        {
            _entries.Add(new Entry(eventName, time, value));
        }

        public int CountOf(string eventName)
        {
            var count = 0;
            for (var i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Name == eventName)
                {
                    count++;
                }
            }
            return count;
        }

        public string ToJsonLines()
        {
            var builder = new StringBuilder(_entries.Count * 48);
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                builder.Append("{\"run\":\"");
                AppendEscaped(builder, _runId);
                builder.Append("\",\"t\":");
                AppendNumber(builder, entry.Time);
                builder.Append(",\"e\":\"");
                AppendEscaped(builder, entry.Name);
                builder.Append("\",\"v\":");
                AppendNumber(builder, entry.Value);
                builder.Append("}\n");
            }
            return builder.ToString();
        }

        public void AppendTo(string path)
        {
            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }
            File.AppendAllText(path, ToJsonLines(), new UTF8Encoding(false));
        }

        private static void AppendNumber(StringBuilder builder, float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                builder.Append("null");
                return;
            }
            builder.Append(value.ToString("0.###", CultureInfo.InvariantCulture));
        }

        private static void AppendEscaped(StringBuilder builder, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < ' ')
                        {
                            builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }
                        break;
                }
            }
        }

        private readonly struct Entry
        {
            public readonly string Name;
            public readonly float Time;
            public readonly float Value;

            public Entry(string name, float time, float value)
            {
                Name = name;
                Time = time;
                Value = value;
            }
        }
    }
}
