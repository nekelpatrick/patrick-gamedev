using System;
using UnityEngine;

namespace PatrickGamedev.Core.Editor
{
    public static class SetupLog
    {
        public const string DefaultPrefix = "Setup: ";

        private static string _prefix = DefaultPrefix;
        private static int _changes;
        private static int _warnings;
        private static SetupRun _current;

        public static SetupRun Current => _current;

        public static string Prefix => _current != null ? _current.Prefix : _prefix;

        public static int Changes => _current != null ? _current.Changes : _changes;

        public static int Warnings => _current != null ? _current.Warnings : _warnings;

        public static void Reset(string prefix)
        {
            if (_current != null)
            {
                _current.Restart(prefix);
                return;
            }
            _prefix = prefix ?? string.Empty;
            _changes = 0;
            _warnings = 0;
        }

        public static void Change(string message)
        {
            Count(_current, 1, 0);
            Write(LogType.Log, Prefix, message);
        }

        public static void Info(string message)
        {
            Write(LogType.Log, Prefix, message);
        }

        public static void Warn(string message)
        {
            Count(_current, 0, 1);
            Write(LogType.Warning, Prefix, message);
        }

        public static bool Ensure(bool alreadyRight, string label, Action fix)
        {
            if (alreadyRight)
            {
                return false;
            }
            fix();
            Change(label);
            return true;
        }

        internal static void Open(SetupRun run)
        {
            _current = run;
        }

        internal static void Unwind(SetupRun keep)
        {
            if (keep != null && !IsOpen(keep))
            {
                return;
            }
            while (_current != null && _current != keep)
            {
                CloseCurrent();
            }
        }

        internal static void Close(SetupRun run)
        {
            if (run == null || !IsOpen(run))
            {
                return;
            }
            Unwind(run);
            CloseCurrent();
        }

        internal static void Count(SetupRun run, int changes, int warnings)
        {
            if (run != null)
            {
                run.Count(changes, warnings);
                return;
            }
            _changes += changes;
            _warnings += warnings;
        }

        internal static void Write(LogType type, string prefix, string message)
        {
            Debug.LogFormat(type, LogOption.NoStacktrace, null, "{0}{1}", prefix, message);
        }

        private static bool IsOpen(SetupRun run)
        {
            for (var open = _current; open != null; open = open.Parent)
            {
                if (open == run)
                {
                    return true;
                }
            }
            return false;
        }

        private static void CloseCurrent()
        {
            var closing = _current;
            _current = closing.Parent;
            closing.MarkClosed();
            Count(_current, closing.Changes, closing.Warnings);
        }
    }
}
