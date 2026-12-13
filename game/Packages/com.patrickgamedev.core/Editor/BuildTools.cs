using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PatrickGamedev.Core.Editor
{
    public static class BuildTools
    {
        private static readonly string[] ReservedFolders = { "Assets", "Library", "Packages", "ProjectSettings", "Temp", "UserSettings" };

        public static void BuildWindows()
        {
            var args = Environment.GetCommandLineArgs();
            var output = ArgValue(args, "-buildOutput");
            var productName = ArgValue(args, "-productName");
            if ((HasFlag(args, "-buildOutput") && string.IsNullOrEmpty(output)) || (HasFlag(args, "-productName") && string.IsNullOrEmpty(productName)))
            {
                Debug.LogError("BuildTools: -buildOutput and -productName each need a value that is not another flag.");
                EditorApplication.Exit(2);
                return;
            }
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            if (string.IsNullOrEmpty(output))
            {
                output = DefaultOutput(projectRoot);
            }
            else if (!Path.IsPathRooted(output))
            {
                output = Path.Combine(projectRoot, output);
            }
            var reserved = ReservedFolder(projectRoot, output);
            if (reserved != null)
            {
                Debug.LogError("BuildTools: -buildOutput points inside the project's " + reserved + " folder, which Unity manages; build outside it.");
                EditorApplication.Exit(2);
                return;
            }
            var scenes = EnabledScenes();
            if (scenes.Length == 0)
            {
                Debug.LogError("BuildTools: no enabled scenes in Build Settings.");
                EditorApplication.Exit(2);
                return;
            }
            var keptName = PlayerSettings.productName;
            int code;
            try
            {
                if (!string.IsNullOrEmpty(productName))
                {
                    PlayerSettings.productName = productName;
                }
                code = Build(output, scenes, HasFlag(args, "-developmentBuild"));
            }
            finally
            {
                PlayerSettings.productName = keptName;
            }
            if (code != 0)
            {
                EditorApplication.Exit(code);
            }
        }

        private static int Build(string output, string[] scenes, bool development)
        {
            var folder = Path.Combine(output, "Windows");
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(folder, PlayerSettings.productName + ".exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"BuildTools: {summary.result}, {summary.totalErrors} errors, {summary.totalWarnings} warnings, {summary.totalSize / 1048576UL} MB in {summary.totalTime}");
            if (summary.result != BuildResult.Succeeded)
            {
                return 1;
            }
            if (summary.totalErrors > 0)
            {
                Debug.LogError($"BuildTools: the build logged {summary.totalErrors} errors, so it does not count as built.");
                return 1;
            }
            var info = $"product: {PlayerSettings.productName}\nversion: {PlayerSettings.bundleVersion}\nunity: {Application.unityVersion}\nbuilt: {DateTime.Now:yyyy-MM-dd HH:mm}\n";
            File.WriteAllText(Path.Combine(folder, "build-info.txt"), info);
            return 0;
        }

        public static string DefaultOutput(string projectRoot)
        {
            return Path.Combine(projectRoot, "Builds");
        }

        public static string ReservedFolder(string projectRoot, string output)
        {
            var root = Canonical(projectRoot);
            var target = Canonical(Path.IsPathRooted(output) ? output : Path.Combine(root, output));
            for (var i = 0; i < ReservedFolders.Length; i++)
            {
                var folder = Path.Combine(root, ReservedFolders[i]);
                if (string.Equals(target, folder, StringComparison.OrdinalIgnoreCase) || target.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    return ReservedFolders[i];
                }
            }
            return null;
        }

        public static string Canonical(string path)
        {
            var raw = path;
            if (raw.StartsWith(@"\\?\", StringComparison.Ordinal) || raw.StartsWith(@"\\.\", StringComparison.Ordinal))
            {
                raw = raw.Substring(4);
                if (raw.StartsWith(@"UNC\", StringComparison.OrdinalIgnoreCase))
                {
                    raw = @"\\" + raw.Substring(4);
                }
            }
            var full = Path.GetFullPath(raw);
            var parts = full.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            for (var i = 1; i < parts.Length; i++)
            {
                parts[i] = parts[i].TrimEnd('.', ' ');
            }
            return string.Join(Path.DirectorySeparatorChar.ToString(), parts).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static string[] EnabledScenes()
        {
            var scenes = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    scenes.Add(scene.path);
                }
            }
            return scenes.ToArray();
        }

        public static string ArgValue(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    var value = args[i + 1].Trim('"');
                    return value.StartsWith("-", StringComparison.Ordinal) ? null : value;
                }
            }
            return null;
        }

        private static bool HasFlag(string[] args, string name)
        {
            foreach (var arg in args)
            {
                if (string.Equals(arg, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
