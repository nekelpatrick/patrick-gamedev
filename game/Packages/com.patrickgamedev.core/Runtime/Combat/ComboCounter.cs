using System;

namespace PatrickGamedev.Core
{
    public sealed class ComboCounter
    {
        private readonly float _windowSeconds;
        private int _count;
        private int _best;
        private float _lastHitAt = float.NegativeInfinity;

        public ComboCounter(float windowSeconds)
        {
            if (windowSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(windowSeconds), "A combo needs a window longer than zero.");
            }
            _windowSeconds = windowSeconds;
        }

        public int Best => _best;

        public int Count(float now)
        {
            return now - _lastHitAt <= _windowSeconds ? _count : 0;
        }

        public float WindowLeft(float now)
        {
            return Math.Max(0f, _windowSeconds - (now - _lastHitAt)) / _windowSeconds;
        }

        public int Hit(float now)
        {
            if (now - _lastHitAt > _windowSeconds)
            {
                _count = 0;
            }
            _count++;
            _lastHitAt = now;
            if (_count > _best)
            {
                _best = _count;
            }
            return _count;
        }

        public void Break()
        {
            _count = 0;
            _lastHitAt = float.NegativeInfinity;
        }

        public void Reset()
        {
            _count = 0;
            _best = 0;
            _lastHitAt = float.NegativeInfinity;
        }
    }
}
