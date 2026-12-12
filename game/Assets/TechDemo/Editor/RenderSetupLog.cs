using UnityEditor;
using UnityEngine;

namespace TechDemo.Editor
{
    public static class RenderSetupLog
    {
        private const string Prefix = "DemoSetup: ";

        public static int Changes { get; private set; }

        public static int Warnings { get; private set; }

        public static void Reset()
        {
            Changes = 0;
            Warnings = 0;
        }

        public static void Change(string message)
        {
            Changes++;
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}{1}", Prefix, message);
        }

        public static void Info(string message)
        {
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}{1}", Prefix, message);
        }

        public static void Warn(string message)
        {
            Warnings++;
            Debug.LogFormat(LogType.Warning, LogOption.NoStacktrace, null, "{0}{1}", Prefix, message);
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var slash = path.LastIndexOf('/');
            var parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
            Change("created folder " + path);
        }
    }
}
