using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class FrameProbe : MonoBehaviour
    {
        private readonly FrameTimeStats _stats = new FrameTimeStats(1 << 16);
        private string _path;
        private string _label;
        private float _start;
        private float _end;
        private bool _quit;
        private bool _written;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var path = CommandLine.Value("-perf");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Application.runInBackground = true;
            var host = new GameObject(nameof(FrameProbe));
            DontDestroyOnLoad(host);
            var probe = host.AddComponent<FrameProbe>();
            probe._path = path;
            probe._label = CommandLine.Value("-perfLabel") ?? "perf";
            probe._start = Time.unscaledTime + CommandLine.Float("-perfWarmup", 5f);
            probe._end = probe._start + CommandLine.Float("-perfSeconds", 20f);
            probe._quit = CommandLine.Has("-perfQuit");
        }

        private void Update()
        {
            var now = Time.unscaledTime;
            if (_written || now < _start)
            {
                return;
            }
            _stats.Add(Time.unscaledDeltaTime);
            if (now < _end)
            {
                return;
            }
            Write();
            if (_quit)
            {
                Application.Quit();
            }
        }

        private void OnApplicationQuit()
        {
            Write();
        }

        private void Write()
        {
            if (_written)
            {
                return;
            }
            _written = true;
            var log = new RunLog(8);
            log.Begin(_label);
            var now = Time.unscaledTime;
            log.Mark("frames", now, _stats.Count);
            log.Mark("avg_ms", now, _stats.AverageMs());
            log.Mark("p99_ms", now, _stats.PercentileMs(99f));
            log.Mark("max_ms", now, _stats.MaxMs());
            log.AppendTo(_path);
        }
    }
}
