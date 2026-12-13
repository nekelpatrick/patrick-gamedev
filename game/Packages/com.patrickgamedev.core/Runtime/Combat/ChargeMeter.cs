using System;

namespace PatrickGamedev.Core
{
    public sealed class ChargeMeter
    {
        private readonly int _maxCharges;
        private readonly float _refillSeconds;
        private int _charges;
        private float _nextChargeAt;

        public ChargeMeter(int maxCharges, float refillSeconds)
        {
            if (maxCharges < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCharges), "A charge meter needs at least one charge.");
            }
            if (!(refillSeconds > 0f) || float.IsInfinity(refillSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(refillSeconds), "A charge must take a finite time above zero to refill.");
            }
            _maxCharges = maxCharges;
            _refillSeconds = refillSeconds;
            _charges = maxCharges;
        }

        public int MaxCharges => _maxCharges;

        public int Available(float now)
        {
            Refill(now);
            return _charges;
        }

        public float NextChargeProgress(float now)
        {
            Refill(now);
            if (_charges >= _maxCharges)
            {
                return 1f;
            }
            return 1f - Math.Min(1f, Math.Max(0f, (_nextChargeAt - now) / _refillSeconds));
        }

        public float SecondsToNext(float now)
        {
            Refill(now);
            if (_charges >= _maxCharges)
            {
                return 0f;
            }
            return Math.Max(0f, _nextChargeAt - now);
        }

        public bool TryUse(float now)
        {
            Refill(now);
            if (_charges <= 0)
            {
                return false;
            }
            if (_charges == _maxCharges)
            {
                _nextChargeAt = now + _refillSeconds;
            }
            _charges--;
            return true;
        }

        public void Reset()
        {
            _charges = _maxCharges;
        }

        private void Refill(float now)
        {
            if (float.IsNaN(now) || float.IsInfinity(now))
            {
                throw new ArgumentOutOfRangeException(nameof(now), "The clock must be a finite time.");
            }
            while (_charges < _maxCharges && now >= _nextChargeAt)
            {
                _charges++;
                _nextChargeAt += _refillSeconds;
            }
        }
    }
}
