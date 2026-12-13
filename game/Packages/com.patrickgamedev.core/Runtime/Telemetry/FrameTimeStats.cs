using System;

namespace PatrickGamedev.Core
{
    public sealed class FrameTimeStats
    {
        private readonly float[] _samples;
        private readonly float[] _sorted;
        private int _count;
        private int _next;
        private long _total;
        private double _totalSeconds;
        private float _totalMax;

        public FrameTimeStats(int capacity = 4096)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }
            _samples = new float[capacity];
            _sorted = new float[capacity];
        }

        public int Count => _count;
        public int Capacity => _samples.Length;
        public long Total => _total;

        public void Clear()
        {
            _count = 0;
            _next = 0;
            _total = 0;
            _totalSeconds = 0.0;
            _totalMax = 0f;
        }

        public bool Add(float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                return false;
            }
            _samples[_next] = seconds;
            _next = (_next + 1) % _samples.Length;
            if (_count < _samples.Length)
            {
                _count++;
            }
            _total++;
            _totalSeconds += seconds;
            if (seconds > _totalMax)
            {
                _totalMax = seconds;
            }
            return true;
        }

        public float AverageMs()
        {
            if (_count == 0)
            {
                return 0f;
            }
            var sum = 0.0;
            for (var i = 0; i < _count; i++)
            {
                sum += _samples[i];
            }
            return (float)(sum / _count * 1000.0);
        }

        public float TotalAverageMs()
        {
            return _total == 0 ? 0f : (float)(_totalSeconds / _total * 1000.0);
        }

        public float MaxMs()
        {
            var max = 0f;
            for (var i = 0; i < _count; i++)
            {
                max = Math.Max(max, _samples[i]);
            }
            return max * 1000f;
        }

        public float TotalMaxMs()
        {
            return _totalMax * 1000f;
        }

        public int CountOverMs(float budgetMs)
        {
            var limit = budgetMs / 1000f;
            var over = 0;
            for (var i = 0; i < _count; i++)
            {
                if (_samples[i] > limit)
                {
                    over++;
                }
            }
            return over;
        }

        public float PercentileMs(float percentile)
        {
            if (_count == 0)
            {
                return 0f;
            }
            Array.Copy(_samples, _sorted, _count);
            Array.Sort(_sorted, 0, _count);
            var rank = (int)Math.Ceiling(percentile / 100.0 * _count) - 1;
            rank = Math.Max(0, Math.Min(_count - 1, rank));
            return _sorted[rank] * 1000f;
        }
    }
}
