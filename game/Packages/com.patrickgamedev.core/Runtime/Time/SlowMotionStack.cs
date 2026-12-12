using System;

namespace PatrickGamedev.Core
{
    public sealed class SlowMotionStack
    {
        private const float SameScale = 0.001f;

        private readonly float[] _scales;
        private readonly double[] _starts;
        private readonly double[] _ends;
        private readonly float[] _ramps;

        public SlowMotionStack(int capacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "A slow motion stack needs at least one slot.");
            }
            _scales = new float[capacity];
            _starts = new double[capacity];
            _ends = new double[capacity];
            _ramps = new float[capacity];
            Clear();
        }

        public int Capacity => _scales.Length;

        public bool IsActive(double now)
        {
            for (var i = 0; i < _scales.Length; i++)
            {
                if (Live(i, now))
                {
                    return true;
                }
            }
            return false;
        }

        public int ActiveCount(double now)
        {
            var count = 0;
            for (var i = 0; i < _scales.Length; i++)
            {
                if (Live(i, now))
                {
                    count++;
                }
            }
            return count;
        }

        public bool Request(float scale, float seconds, float rampOutSeconds, double now)
        {
            if (!(seconds > 0f) || !(scale < 1f) || !double.IsFinite(now))
            {
                return false;
            }
            var clamped = scale > 0f ? scale : 0f;
            var end = now + seconds;
            var ramp = rampOutSeconds > 0f ? Math.Min(rampOutSeconds, seconds) : 0f;
            var slot = Slot(clamped, now);
            if (Live(slot, now) && Math.Abs(_scales[slot] - clamped) < SameScale)
            {
                if (end > _ends[slot])
                {
                    _ends[slot] = end;
                    _ramps[slot] = ramp;
                }
                return true;
            }
            _scales[slot] = clamped;
            _starts[slot] = now;
            _ends[slot] = end;
            _ramps[slot] = ramp;
            return true;
        }

        public float Evaluate(double now)
        {
            var result = 1f;
            for (var i = 0; i < _scales.Length; i++)
            {
                if (!Live(i, now))
                {
                    continue;
                }
                var scale = _scales[i];
                if (_ramps[i] > 0f)
                {
                    var t = 1f - (float)((_ends[i] - now) / _ramps[i]);
                    if (t > 0f)
                    {
                        var eased = t * t * (3f - 2f * t);
                        scale += (1f - scale) * eased;
                    }
                }
                if (scale < result)
                {
                    result = scale;
                }
            }
            return result;
        }

        public void Clear()
        {
            for (var i = 0; i < _scales.Length; i++)
            {
                _scales[i] = 1f;
                _starts[i] = double.NegativeInfinity;
                _ends[i] = double.NegativeInfinity;
                _ramps[i] = 0f;
            }
        }

        private bool Live(int slot, double now)
        {
            return now >= _starts[slot] && now < _ends[slot];
        }

        private int Slot(float scale, double now)
        {
            var free = -1;
            var soonest = -1;
            for (var i = 0; i < _scales.Length; i++)
            {
                if (!Live(i, now))
                {
                    if (free < 0)
                    {
                        free = i;
                    }
                    continue;
                }
                if (Math.Abs(_scales[i] - scale) < SameScale)
                {
                    return i;
                }
                if (soonest < 0 || _ends[i] < _ends[soonest])
                {
                    soonest = i;
                }
            }
            return free >= 0 ? free : soonest;
        }
    }
}
