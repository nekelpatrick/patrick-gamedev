using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class AutoShot : MonoBehaviour
    {
        private string _folder;
        private float _delay;
        private float _interval;
        private int _count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            var folder = Arg(args, "-autoshot");
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }
            var host = new GameObject(nameof(AutoShot));
            DontDestroyOnLoad(host);
            var shot = host.AddComponent<AutoShot>();
            shot._folder = folder;
            shot._delay = ParseFloat(Arg(args, "-autoshotDelay"), 5f);
            shot._interval = ParseFloat(Arg(args, "-autoshotInterval"), 10f);
            shot._count = Mathf.Max(1, Mathf.RoundToInt(ParseFloat(Arg(args, "-autoshotCount"), 3f)));
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_folder);
            yield return new WaitForSecondsRealtime(_delay);
            for (var i = 0; i < _count; i++)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"shot-{i:00}.png"));
                if (i < _count - 1)
                {
                    yield return new WaitForSecondsRealtime(_interval);
                }
            }
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        private static string Arg(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1].Trim('"');
                }
            }
            return null;
        }

        private static float ParseFloat(string text, float fallback)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;
        }
    }
}
