using System;

namespace PatrickGamedev.Core.Animation
{
    public sealed class ClipCrossfade
    {
        public const int NoSlot = -1;

        private readonly float[] _weights;
        private readonly float[] _from;
        private int _target = NoSlot;
        private float _seconds;
        private float _elapsed;
        private bool _fading;

        public ClipCrossfade(int slots)
        {
            if (slots < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(slots), "a crossfade needs at least one slot");
            }
            _weights = new float[slots];
            _from = new float[slots];
        }

        public int Count => _weights.Length;

        public int Target => _target;

        public bool Fading => _fading;

        public float Progress => _fading ? Smooth(_elapsed / _seconds) : 1f;

        public float Weight(int slot)
        {
            return slot >= 0 && slot < _weights.Length ? _weights[slot] : 0f;
        }

        public void Snap(int slot)
        {
            Check(slot);
            for (int i = 0; i < _weights.Length; i++)
            {
                _weights[i] = i == slot ? 1f : 0f;
            }
            _target = slot;
            _fading = false;
            _elapsed = 0f;
            _seconds = 0f;
        }

        public bool FadeTo(int slot, float seconds)
        {
            Check(slot);
            if (slot == _target)
            {
                return false;
            }
            if (_target == NoSlot || seconds <= 0f)
            {
                Snap(slot);
                return true;
            }
            for (int i = 0; i < _weights.Length; i++)
            {
                _from[i] = _weights[i];
            }
            _target = slot;
            _seconds = seconds;
            _elapsed = 0f;
            _fading = true;
            return true;
        }

        public bool Step(float deltaTime)
        {
            if (!_fading)
            {
                return false;
            }
            _elapsed += deltaTime > 0f ? deltaTime : 0f;
            float k = _elapsed >= _seconds ? 1f : Smooth(_elapsed / _seconds);
            for (int i = 0; i < _weights.Length; i++)
            {
                _weights[i] = i == _target ? _from[i] + (1f - _from[i]) * k : _from[i] * (1f - k);
            }
            if (k >= 1f)
            {
                Snap(_target);
            }
            return true;
        }

        public static float Smooth(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t * t * (3f - 2f * t);
        }

        private void Check(int slot)
        {
            if (slot < 0 || slot >= _weights.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), "slot " + slot + " is outside 0 to " + (_weights.Length - 1));
            }
        }
    }
}
