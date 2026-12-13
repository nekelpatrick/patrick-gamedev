using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class AutoShot : MonoBehaviour
    {
        public const float MinQuitDelaySeconds = 1f;
        public const float SettleTimeoutSeconds = 10f;
        private const float SettlePollSeconds = 0.25f;

        private string _folder;
        private float _delay;
        private float _interval;
        private int _count;
        private bool _keep;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var folder = CommandLine.Value("-autoshot");
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }
            Application.runInBackground = true;
            var host = new GameObject(nameof(AutoShot));
            DontDestroyOnLoad(host);
            var shot = host.AddComponent<AutoShot>();
            shot._folder = folder;
            shot._delay = CommandLine.Float("-autoshotDelay", 5f);
            shot._interval = CommandLine.Float("-autoshotInterval", 10f);
            shot._count = Mathf.Max(1, CommandLine.Int("-autoshotCount", 3));
            shot._keep = CommandLine.Has("-autoshotKeep");
        }

        public static float ShotTime(float delay, float interval, int index)
        {
            return delay + interval * index;
        }

        public static float ShotTime(float origin, float delay, float interval, int index)
        {
            return origin + ShotTime(delay, interval, index);
        }

        public static string ShotPath(string folder, int index)
        {
            return Path.Combine(folder, "shot-" + index.ToString("00", CultureInfo.InvariantCulture) + ".png");
        }

        public static long WrittenBytes(string folder, int count)
        {
            var total = 0L;
            for (var i = 0; i < count; i++)
            {
                var file = new FileInfo(ShotPath(folder, i));
                if (!file.Exists || file.Length == 0)
                {
                    return -1L;
                }
                total += file.Length;
            }
            return total;
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_folder);
            yield return null;
            var origin = Time.unscaledTime;
            for (var i = 0; i < _count; i++)
            {
                var at = ShotTime(origin, _delay, _interval, i);
                while (Time.unscaledTime < at)
                {
                    yield return null;
                }
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(ShotPath(_folder, i));
            }
            if (_keep)
            {
                yield break;
            }
            var poll = new WaitForSecondsRealtime(SettlePollSeconds);
            var started = Time.realtimeSinceStartup;
            var last = -1L;
            while (true)
            {
                yield return poll;
                var waited = Time.realtimeSinceStartup - started;
                var bytes = WrittenBytes(_folder, _count);
                if (bytes > 0L && bytes == last && waited >= MinQuitDelaySeconds)
                {
                    break;
                }
                if (waited >= SettleTimeoutSeconds)
                {
                    Debug.LogWarning("AutoShot: the shots in " + _folder + " were still missing or growing after " + SettleTimeoutSeconds + " s");
                    break;
                }
                last = bytes;
            }
            Application.Quit();
        }
    }
}
