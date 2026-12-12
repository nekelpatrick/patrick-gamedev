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
            var run = Escape(_runId);
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                builder.Append("{\"run\":\"").Append(run)
                    .Append("\",\"t\":").Append(entry.Time.ToString("0.###", CultureInfo.InvariantCulture))
                    .Append(",\"e\":\"").Append(Escape(entry.Name))
                    .Append("\",\"v\":").Append(entry.Value.ToString("0.###", CultureInfo.InvariantCulture))
                    .Append("}\n");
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

        private static string Escape(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            return text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ");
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
