using UnityEngine;

namespace Prototype
{
    public sealed class SparkField
    {
        private const float BurstSpeed = 7f;
        private const float HoldSeconds = 0.22f;
        private const float FadeSeconds = 0.5f;
        private const float Drag = 7f;
        private const float HomingSpeed = 26f;
        private const float Steering = 9f;
        private const float CollectRadius = 0.6f;

        private readonly SpriteRenderer[] _renderers;
        private readonly Transform[] _transforms;
        private readonly Vector2[] _positions;
        private readonly Vector2[] _velocities;
        private readonly float[] _ages;
        private readonly int[] _values;
        private readonly bool[] _homing;
        private readonly float _magnetSqr;
        private int _count;

        public SparkField(SpriteRenderer[] renderers, float magnetRadius)
        {
            _renderers = renderers;
            var capacity = renderers.Length;
            _transforms = new Transform[capacity];
            _positions = new Vector2[capacity];
            _velocities = new Vector2[capacity];
            _ages = new float[capacity];
            _values = new int[capacity];
            _homing = new bool[capacity];
            _magnetSqr = magnetRadius * magnetRadius;
            for (var i = 0; i < capacity; i++)
            {
                _transforms[i] = renderers[i].transform;
                renderers[i].enabled = false;
            }
        }

        public int Count => _count;

        public int Burst(Vector2 origin, int value, int pieces)
        {
            if (_count == _renderers.Length || pieces < 1)
            {
                return value;
            }
            var placed = Mathf.Min(pieces, _renderers.Length - _count);
            for (var p = 0; p < placed; p++)
            {
                var i = _count++;
                var angle = Random.Range(0f, Mathf.PI * 2f);
                _positions[i] = origin;
                _velocities[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (BurstSpeed * Random.Range(0.4f, 1f));
                _ages[i] = 0f;
                _values[i] = value / placed + (p < value % placed ? 1 : 0);
                _homing[i] = false;
                _renderers[i].enabled = true;
                _transforms[i].position = origin;
            }
            return 0;
        }

        public int Step(float deltaTime, Vector2 target)
        {
            var collected = 0;
            for (var i = _count - 1; i >= 0; i--)
            {
                _ages[i] += deltaTime;
                if (_values[i] == 0 && _ages[i] > FadeSeconds)
                {
                    Remove(i);
                    continue;
                }
                var toTarget = target - _positions[i];
                var distanceSqr = toTarget.sqrMagnitude;
                if (!_homing[i] && _values[i] > 0 && _ages[i] >= HoldSeconds && distanceSqr <= _magnetSqr)
                {
                    _homing[i] = true;
                }
                if (_homing[i])
                {
                    if (distanceSqr < CollectRadius * CollectRadius)
                    {
                        collected += _values[i];
                        Remove(i);
                        continue;
                    }
                    var desired = toTarget * (HomingSpeed / Mathf.Sqrt(distanceSqr));
                    _velocities[i] = Vector2.Lerp(_velocities[i], desired, 1f - Mathf.Exp(-Steering * deltaTime));
                }
                else
                {
                    _velocities[i] *= Mathf.Exp(-Drag * deltaTime);
                }
                _positions[i] += _velocities[i] * deltaTime;
                _transforms[i].position = _positions[i];
            }
            return collected;
        }

        public int Clear()
        {
            var pending = 0;
            for (var i = 0; i < _count; i++)
            {
                pending += _values[i];
                _renderers[i].enabled = false;
            }
            _count = 0;
            return pending;
        }

        private void Remove(int index)
        {
            var last = --_count;
            _positions[index] = _positions[last];
            _velocities[index] = _velocities[last];
            _ages[index] = _ages[last];
            _values[index] = _values[last];
            _homing[index] = _homing[last];
            var removed = _renderers[index];
            var removedTransform = _transforms[index];
            _renderers[index] = _renderers[last];
            _transforms[index] = _transforms[last];
            _renderers[last] = removed;
            _transforms[last] = removedTransform;
            removed.enabled = false;
        }
    }
}
