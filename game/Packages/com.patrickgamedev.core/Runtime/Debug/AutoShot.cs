using System.Collections;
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
                ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"shot-{i:00}.png"));
            }
            if (_keep)
            {
                yield break;
            }
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }
    }
}
