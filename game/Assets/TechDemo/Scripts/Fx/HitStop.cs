using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class HitStop : MonoBehaviour
    {
        private const int Slots = 4;

        [SerializeField] private float _freezeScale = 0f;
        [SerializeField] private float _maxFreeze = 0.25f;
        [SerializeField] private float _minSlowScale = 0.05f;
        [SerializeField] private float _maxSlowSeconds = 6f;
        [SerializeField] private float _slowRampOut = 0.2f;
        [SerializeField] private float _rampShare = 0.35f;
        [SerializeField] private bool _scalePhysicsStep = true;

        private readonly float[] _scales = new float[Slots];
        private readonly float[] _ends = new float[Slots];
        private readonly float[] _ramps = new float[Slots];
        private float _baseFixedDeltaTime = 0.02f;
        private float _held = 1f;
        private bool _slowActive;
        private bool _built;

        public void Build(DemoContext context)
        {
            if (_built)
            {
                return;
            }

            TimeControl.Ensure();
            _baseFixedDeltaTime = Time.fixedDeltaTime;
            var arbiter = TimeControl.Arbiter;
            arbiter.BaseScale = 1f;
            arbiter.HitstopScale = Mathf.Clamp01(_freezeScale);
            for (var i = 0; i < Slots; i++)
            {
                _scales[i] = 1f;
                _ends[i] = float.NegativeInfinity;
            }

            _built = true;
        }

        public void Freeze(float seconds)
        {
            if (!_built || seconds <= 0f)
            {
                return;
            }

            TimeControl.Arbiter.RequestHitstop(Time.unscaledTime, Mathf.Min(seconds, _maxFreeze));
        }

        public void SlowMotion(float timeScale, float seconds)
        {
            if (!_built || seconds <= 0f)
            {
                return;
            }

            var now = Time.unscaledTime;
            var scale = Mathf.Clamp(timeScale, _minSlowScale, 1f);
            var duration = Mathf.Min(seconds, _maxSlowSeconds);
            var slot = Slot(scale, now);
            _scales[slot] = scale;
            _ends[slot] = Mathf.Max(_ends[slot] > now ? _ends[slot] : now, now + duration);
            _ramps[slot] = Mathf.Min(_slowRampOut, duration * _rampShare);
            _slowActive = true;
            Apply(now);
        }

        public void Hold(float timeScale)
        {
            if (!_built)
            {
                return;
            }

            _held = Mathf.Clamp(timeScale, _minSlowScale, 1f);
            _slowActive = true;
            Apply(Time.unscaledTime);
        }

        public void Release()
        {
            _held = 1f;
            Restore();
        }

        private void Update()
        {
            if (_slowActive)
            {
                Apply(Time.unscaledTime);
            }
        }

        private int Slot(float scale, float now)
        {
            var free = -1;
            var earliest = 0;
            for (var i = 0; i < Slots; i++)
            {
                var live = _ends[i] > now;
                if (live && Mathf.Abs(_scales[i] - scale) < 0.001f)
                {
                    return i;
                }

                if (!live && free < 0)
                {
                    free = i;
                }

                if (_ends[i] < _ends[earliest])
                {
                    earliest = i;
                }
            }

            return free >= 0 ? free : earliest;
        }

        private void Apply(float now)
        {
            var scale = _held;
            var any = _held < 1f;
            for (var i = 0; i < Slots; i++)
            {
                if (_ends[i] <= now)
                {
                    continue;
                }

                any = true;
                var remaining = _ends[i] - now;
                var ramp = _ramps[i] > 0f ? Mathf.Clamp01(1f - remaining / _ramps[i]) : 0f;
                var eased = ramp * ramp * (3f - 2f * ramp);
                scale = Mathf.Min(scale, Mathf.Lerp(_scales[i], 1f, eased));
            }

            if (!any)
            {
                Restore();
                return;
            }

            TimeControl.Arbiter.BaseScale = scale;
            if (_scalePhysicsStep)
            {
                Time.fixedDeltaTime = _baseFixedDeltaTime * scale;
            }
        }

        private void Restore()
        {
            _slowActive = false;
            for (var i = 0; i < Slots; i++)
            {
                _ends[i] = float.NegativeInfinity;
            }

            if (_built)
            {
                TimeControl.Arbiter.BaseScale = 1f;
                Time.fixedDeltaTime = _baseFixedDeltaTime;
            }
        }

        private void OnDisable()
        {
            if (_slowActive)
            {
                Restore();
            }
        }
    }
}
