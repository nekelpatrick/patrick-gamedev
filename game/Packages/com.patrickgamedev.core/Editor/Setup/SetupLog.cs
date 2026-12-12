using System;
using UnityEngine;

namespace PatrickGamedev.Core.Editor
{
    public static class SetupLog
    {
        public static string Prefix { get; private set; } = "Setup: ";

        public static int Changes { get; private set; }

        public static int Warnings { get; private set; }

        public static void Reset(string prefix)
        {
            Prefix = prefix ?? string.Empty;
            Changes = 0;
            Warnings = 0;
        }

        public static void Change(string message)
        {
            Changes++;
            Write(LogType.Log, message);
        }

        public static void Info(string message)
        {
            Write(LogType.Log, message);
        }

        public static void Warn(string message)
        {
            Warnings++;
            Write(LogType.Warning, message);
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

        private static void Write(LogType type, string message)
        {
            Debug.LogFormat(type, LogOption.NoStacktrace, null, "{0}{1}", Prefix, message);
        }
    }
}
