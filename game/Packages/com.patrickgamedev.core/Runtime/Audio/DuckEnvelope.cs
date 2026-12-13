using System;

namespace PatrickGamedev.Core
{
    public sealed class DuckEnvelope
    {
        private readonly float _depth;
        private readonly float _attack;
        private readonly float _release;
        private float _holdUntil = float.NegativeInfinity;
        private float _level = 1f;

        public DuckEnvelope(float depth, float attackSeconds, float releaseSeconds)
        {
            _depth = Math.Max(0f, Math.Min(1f, Finite(depth, nameof(depth))));
            _attack = Math.Max(0f, Finite(attackSeconds, nameof(attackSeconds)));
            _release = Math.Max(0f, Finite(releaseSeconds, nameof(releaseSeconds)));
        }

        public float Level => _level;
        public float Depth => _depth;

        public void Duck(float now, float holdSeconds)
        {
            var until = Deadline(now, holdSeconds);
            if (until > _holdUntil)
            {
                _holdUntil = until;
            }
        }

        public void ReplaceHold(float now, float holdSeconds)
        {
            var until = Deadline(now, holdSeconds);
            if (!float.IsNaN(until))
            {
                _holdUntil = until;
            }
        }

        public void Reset()
        {
            _holdUntil = float.NegativeInfinity;
            _level = 1f;
        }

        public float Step(float now, float deltaTime)
        {
            var elapsed = deltaTime > 0f ? deltaTime : 0f;
            var target = now < _holdUntil ? _depth : 1f;
            if (_level > target)
            {
                _level = _attack <= 0f ? target : Math.Max(target, _level - (1f - _depth) * (elapsed / _attack));
            }
            else if (_level < target)
            {
                var released = now - _holdUntil < elapsed ? now - _holdUntil : elapsed;
                _level = _release <= 0f ? target : Math.Min(target, _level + (1f - _depth) * (released / _release));
            }
            return _level;
        }

        private static float Deadline(float now, float holdSeconds)
        {
            return now + (holdSeconds > 0f ? holdSeconds : 0f);
        }

        private static float Finite(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name);
            }
            return value;
        }
    }
}
