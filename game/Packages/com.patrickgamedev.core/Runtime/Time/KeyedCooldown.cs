using System;

namespace PatrickGamedev.Core
{
    public sealed class KeyedCooldown
    {
        private readonly double[] _lastUsed;
        private readonly float _seconds;

        public KeyedCooldown(int keys, float seconds)
        {
            if (keys < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(keys), "A keyed cooldown needs at least one key.");
            }
            if (float.IsNaN(seconds) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }
            _lastUsed = new double[keys];
            _seconds = Math.Max(0f, seconds);
            Clear();
        }

        public int KeyCount => _lastUsed.Length;
        public float Seconds => _seconds;

        public bool IsReady(int key, double now)
        {
            var last = _lastUsed[Check(key)];
            return now < last || now - last >= _seconds;
        }

        public float Remaining(int key, double now)
        {
            var last = _lastUsed[Check(key)];
            if (now < last)
            {
                return 0f;
            }
            var left = _seconds - (now - last);
            return left > 0.0 ? (float)left : 0f;
        }

        public bool TryUse(int key, double now)
        {
            if (!IsReady(key, now) || !double.IsFinite(now))
            {
                return false;
            }
            _lastUsed[key] = now;
            return true;
        }

        public void Use(int key, double now)
        {
            var index = Check(key);
            if (double.IsFinite(now))
            {
                _lastUsed[index] = now;
            }
        }

        public void Reset(int key)
        {
            _lastUsed[Check(key)] = double.NegativeInfinity;
        }

        public void Clear()
        {
            for (var i = 0; i < _lastUsed.Length; i++)
            {
                _lastUsed[i] = double.NegativeInfinity;
            }
        }

        private int Check(int key)
        {
            if (key < 0 || key >= _lastUsed.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(key));
            }
            return key;
        }
    }
}
