using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;

namespace PatrickGamedev.Core
{
    public sealed class FrameProbe : MonoBehaviour
    {
        private const int MaxHitches = 24;
        private const float PacedShare = 0.9f;

        private static long _loopStart;
        private static long _lateEnd;
        private static long _renderBegin;
        private static long _renderTicks;
        private static float _lastLogic = -1f;
        private static float _lastRender;
        private static bool _hooked;

        private readonly FrameTimeStats _stats = new FrameTimeStats(1 << 16);
        private readonly FrameTimeStats _cpuStats = new FrameTimeStats(1 << 16);
        private readonly FrameTimeStats _logicStats = new FrameTimeStats(1 << 16);
        private readonly FrameTimeStats _renderStats = new FrameTimeStats(1 << 16);
        private readonly float[] _hitchTimes = new float[MaxHitches];
        private readonly float[] _hitchMs = new float[MaxHitches];
        private readonly bool[] _hitchGc = new bool[MaxHitches];
        private string _path;
        private string _label;
        private float _warmup;
        private float _seconds;
        private int _framesBeforeWindow;
        private float _start = float.MaxValue;
        private float _end = float.MaxValue;
        private float _hitchBudgetMs;
        private long _overBudget;
        private int _hitches;
        private int _gcAtStart = -1;
        private int _gcLast;
        private bool _gcLastFrame;
        private bool _quit;
        private bool _finished;
        private bool _written;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var path = CommandLine.Value("-perf");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            QualitySettings.vSyncCount = CommandLine.Has("-perfVsync") ? 1 : 0;
            Application.targetFrameRate = -1;
            Application.runInBackground = true;
            var host = new GameObject(nameof(FrameProbe));
            DontDestroyOnLoad(host);
            var probe = host.AddComponent<FrameProbe>();
            probe._path = path;
            probe._label = CommandLine.Value("-perfLabel") ?? "perf";
            probe._warmup = CommandLine.Float("-perfWarmup", 5f);
            probe._seconds = CommandLine.Float("-perfSeconds", 20f);
            probe._hitchBudgetMs = CommandLine.Float("-perfHitchMs", 16.7f);
            probe._quit = CommandLine.Has("-perfQuit");
            Hook();
        }

        public static float Span(long from, long to, long frequency)
        {
            if (frequency <= 0 || to <= from)
            {
                return 0f;
            }
            return (float)((double)(to - from) / frequency);
        }

        private static void Hook()
        {
            if (_hooked)
            {
                return;
            }
            _hooked = true;
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            var systems = loop.subSystemList;
            for (var i = 0; i < systems.Length; i++)
            {
                if (systems[i].type == typeof(Initialization))
                {
                    systems[i] = Insert(systems[i], MarkStart, true);
                }
                else if (systems[i].type == typeof(PreLateUpdate))
                {
                    systems[i] = Insert(systems[i], MarkLateEnd, false);
                }
            }
            loop.subSystemList = systems;
            PlayerLoop.SetPlayerLoop(loop);
            RenderPipelineManager.beginContextRendering += BeginRender;
            RenderPipelineManager.endContextRendering += EndRender;
        }

        private static PlayerLoopSystem Insert(PlayerLoopSystem parent, PlayerLoopSystem.UpdateFunction function, bool first)
        {
            var children = parent.subSystemList ?? new PlayerLoopSystem[0];
            var list = new List<PlayerLoopSystem>(children);
            var probe = new PlayerLoopSystem { type = typeof(FrameProbe), updateDelegate = function };
            if (first)
            {
                list.Insert(0, probe);
            }
            else
            {
                list.Add(probe);
            }
            parent.subSystemList = list.ToArray();
            return parent;
        }

        private static void MarkStart()
        {
            var now = Stopwatch.GetTimestamp();
            if (_loopStart > 0 && _lateEnd > _loopStart)
            {
                _lastLogic = Span(_loopStart, _lateEnd, Stopwatch.Frequency);
                _lastRender = Span(0, _renderTicks, Stopwatch.Frequency);
            }
            _renderTicks = 0;
            _loopStart = now;
        }

        private static void MarkLateEnd()
        {
            _lateEnd = Stopwatch.GetTimestamp();
        }

        private static void BeginRender(ScriptableRenderContext context, List<Camera> cameras)
        {
            _renderBegin = Stopwatch.GetTimestamp();
        }

        private static void EndRender(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (_renderBegin > 0)
            {
                _renderTicks += Stopwatch.GetTimestamp() - _renderBegin;
                _renderBegin = 0;
            }
        }

        private void Update()
        {
            var now = Time.unscaledTime;
            if (_framesBeforeWindow < 2 && ++_framesBeforeWindow == 2)
            {
                _start = now + _warmup;
                _end = _start + _seconds;
            }
            if (_finished || _written || now < _start)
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
            if (_lastLogic >= 0f)
            {
                _logicStats.Add(_lastLogic);
                _renderStats.Add(_lastRender);
                _cpuStats.Add(_lastLogic + _lastRender);
            }
            if (frameMs > _hitchBudgetMs)
            {
                _overBudget++;
                if (_hitches < MaxHitches)
                {
                    _hitchTimes[_hitches] = FrameStart(now, Time.unscaledDeltaTime);
                    _hitchMs[_hitches] = frameMs;
                    _hitchGc[_hitches] = gcNear;
                    _hitches++;
                }
            }
            if (now < _end)
            {
                return;
            }
            _finished = true;
            try
            {
                Write();
            }
            finally
            {
                if (_quit)
                {
                    Application.Quit();
                }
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
            var log = new RunLog(20 + MaxHitches);
            log.Begin(_label);
            var now = Time.unscaledTime;
            log.Mark("frames", now, _stats.Total);
            log.Mark("avg_ms", now, _stats.TotalAverageMs());
            log.Mark("p99_ms", now, _stats.PercentileMs(99f));
            log.Mark("p99_frames", now, _stats.Count);
            log.Mark("max_ms", now, _stats.TotalMaxMs());
            log.Mark("over_budget", now, _overBudget);
            var refreshHz = Screen.currentResolution.refreshRateRatio.value;
            var averageMs = _stats.TotalAverageMs();
            log.Mark("vsync", now, QualitySettings.vSyncCount);
            log.Mark("refresh_hz", now, (float)refreshHz);
            log.Mark("vsync_held", now, QualitySettings.vSyncCount > 0 && PacedToRefresh(averageMs, refreshHz) ? 1f : 0f);
            log.Mark("gc_collections", now, _gcAtStart < 0 ? 0 : _gcLast - _gcAtStart);
            log.Mark("cpu_avg_ms", now, _cpuStats.TotalAverageMs());
            log.Mark("cpu_p99_ms", now, _cpuStats.PercentileMs(99f));
            log.Mark("cpu_max_ms", now, _cpuStats.TotalMaxMs());
            log.Mark("logic_avg_ms", now, _logicStats.TotalAverageMs());
            log.Mark("render_avg_ms", now, _renderStats.TotalAverageMs());
            log.Mark("sampled_s", now, _stats.TotalAverageMs() * _stats.Total / 1000f);
            log.Mark("complete", now, _finished ? 1f : 0f);
            for (var i = 0; i < _hitches; i++)
            {
                log.Mark(_hitchGc[i] ? "hitch_gc_ms" : "hitch_ms", _hitchTimes[i], _hitchMs[i]);
            }
            try
            {
                log.AppendTo(_path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                UnityEngine.Debug.LogError($"FrameProbe: could not write {_path}: {e.Message}");
                return;
            }
            _written = true;
        }

        public static float FrameStart(float now, float deltaTime)
        {
            if (!(deltaTime > 0f) || float.IsInfinity(deltaTime))
            {
                return now;
            }
            return Mathf.Max(0f, now - deltaTime);
        }

        public static bool PacedToRefresh(float averageMs, double refreshHz)
        {
            if (refreshHz <= 0d)
            {
                return false;
            }
            return averageMs >= PacedShare * 1000d / refreshHz;
        }
    }
}
