using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class FrameProbe : MonoBehaviour
    {
        private const int MaxHitches = 24;

        private readonly FrameTimeStats _stats = new FrameTimeStats(1 << 16);
        private readonly float[] _hitchTimes = new float[MaxHitches];
        private readonly float[] _hitchMs = new float[MaxHitches];
        private readonly bool[] _hitchGc = new bool[MaxHitches];
        private string _path;
        private string _label;
        private float _start;
        private float _end;
        private float _hitchBudgetMs;
        private int _hitches;
        private int _gcAtStart = -1;
        private int _gcLast;
        private bool _gcLastFrame;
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
            probe._hitchBudgetMs = CommandLine.Float("-perfHitchMs", 16.7f);
            probe._quit = CommandLine.Has("-perfQuit");
        }

        private void Update()
        {
            var now = Time.unscaledTime;
            if (_written || now < _start)
            {
                return;
            }
            var gc = GC.CollectionCount(0);
            if (_gcAtStart < 0)
            {
                _gcAtStart = gc;
                _gcLast = gc;
            }
            var gcThisFrame = gc != _gcLast;
            var gcNear = gcThisFrame || _gcLastFrame;
            _gcLast = gc;
            _gcLastFrame = gcThisFrame;
            var frameMs = Time.unscaledDeltaTime * 1000f;
            _stats.Add(Time.unscaledDeltaTime);
            if (frameMs > _hitchBudgetMs && _hitches < MaxHitches)
            {
                _hitchTimes[_hitches] = now;
                _hitchMs[_hitches] = frameMs;
                _hitchGc[_hitches] = gcNear;
                _hitches++;
            }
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
            var log = new RunLog(8 + MaxHitches);
            log.Begin(_label);
            var now = Time.unscaledTime;
            log.Mark("frames", now, _stats.Count);
            log.Mark("avg_ms", now, _stats.AverageMs());
            log.Mark("p99_ms", now, _stats.PercentileMs(99f));
            log.Mark("max_ms", now, _stats.MaxMs());
            log.Mark("over_budget", now, _stats.CountOverMs(_hitchBudgetMs));
            log.Mark("gc_collections", now, _gcAtStart < 0 ? 0 : _gcLast - _gcAtStart);
            for (var i = 0; i < _hitches; i++)
            {
                log.Mark(_hitchGc[i] ? "hitch_gc_ms" : "hitch_ms", _hitchTimes[i], _hitchMs[i]);
            }
            log.AppendTo(_path);
        }
    }
}
