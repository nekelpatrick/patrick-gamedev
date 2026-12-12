using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class CircleObstacles2D
    {
        private const int MaxLineSteps = 100000;
        private const int PushPasses = 4;
        private const float Settled = 0.0001f;

        private Vector2[] _centers;
        private float[] _radii;
        private int _count;

        public CircleObstacles2D(int capacity = 64)
        {
            var size = Math.Max(1, capacity);
            _centers = new Vector2[size];
            _radii = new float[size];
        }

        public int Count => _count;

        public bool Add(Vector2 center, float radius)
        {
            if (!(radius > 0f) || float.IsInfinity(radius) || !float.IsFinite(center.x) || !float.IsFinite(center.y))
            {
                return false;
            }
            if (_count == _centers.Length)
            {
                Array.Resize(ref _centers, _count * 2);
                Array.Resize(ref _radii, _count * 2);
            }
            _centers[_count] = center;
            _radii[_count] = radius;
            _count++;
            return true;
        }

        public int AddLine(Vector2 from, Vector2 to, float radius, float spacing)
        {
            if (!(spacing > 0f) || float.IsInfinity(spacing))
            {
                throw new ArgumentOutOfRangeException(nameof(spacing), "Circles along a line need a finite spacing above zero.");
            }
            if (!float.IsFinite(from.x) || !float.IsFinite(from.y) || !float.IsFinite(to.x) || !float.IsFinite(to.y))
            {
                return 0;
            }
            var exact = Math.Ceiling((double)Vector2.Distance(from, to) / spacing);
            if (!(exact <= MaxLineSteps))
            {
                throw new ArgumentOutOfRangeException(nameof(spacing), "A line this long needs a wider spacing.");
            }
            var steps = (int)exact;
            var added = 0;
            for (var i = 0; i <= steps; i++)
            {
                var t = steps > 0 ? (float)i / steps : 0f;
                if (Add(Vector2.Lerp(from, to, t), radius))
                {
                    added++;
                }
            }
            return added;
        }

        public void Get(int index, out Vector2 center, out float radius)
        {
            if (index < 0 || index >= _count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
            center = _centers[index];
            radius = _radii[index];
        }

        public void Clear()
        {
            _count = 0;
        }

        public Vector2 PushOut(Vector2 position, float radius)
        {
            var velocity = Vector2.zero;
            return PushOut(position, radius, ref velocity, 0f);
        }

        public Vector2 PushOut(Vector2 position, float radius, ref Vector2 velocity, float bounce)
        {
            var body = radius > 0f ? radius : 0f;
            var reflect = 1f + (bounce > 0f ? bounce : 0f);
            for (var pass = 0; pass < PushPasses; pass++)
            {
                var moved = false;
                for (var i = 0; i < _count; i++)
                {
                    var away = position - _centers[i];
                    var reach = _radii[i] + body;
                    var sqr = away.sqrMagnitude;
                    if (sqr >= reach * reach)
                    {
                        continue;
                    }
                    var distance = Mathf.Sqrt(sqr);
                    if (reach - distance > Settled)
                    {
                        moved = true;
                    }
                    var normal = distance > 0.0001f ? away / distance : Vector2.right;
                    position = _centers[i] + normal * reach;
                    var into = Vector2.Dot(velocity, normal);
                    if (into < 0f)
                    {
                        velocity -= normal * (into * reflect);
                    }
                }
                if (!moved)
                {
                    break;
                }
            }
            return position;
        }

        public Vector2 Steer(Vector2 from, Vector2 direction, float radius, float margin, float lookAhead, float strength)
        {
            var length = direction.magnitude;
            if (length < 0.0001f)
            {
                return Vector2.zero;
            }
            var heading = direction / length;
            var look = Mathf.Max(0f, lookAhead);
            var result = heading;
            for (var i = 0; i < _count; i++)
            {
                var toCenter = _centers[i] - from;
                var reach = _radii[i] + radius + margin;
                if (reach <= 0f)
                {
                    continue;
                }
                var ahead = Vector2.Dot(toCenter, heading);
                if (ahead <= 0f || ahead > reach + look)
                {
                    continue;
                }
                var lateral = toCenter - heading * ahead;
                var lateralDistance = lateral.magnitude;
                if (lateralDistance >= reach)
                {
                    continue;
                }
                var away = lateralDistance > 0.001f ? -lateral / lateralDistance : new Vector2(-heading.y, heading.x);
                var closeness = 1f - Mathf.Clamp01((ahead - reach * 0.5f) / (reach + look));
                result += away * ((1f - lateralDistance / reach) * closeness * strength);
            }
            return result.sqrMagnitude > 0.0001f ? result.normalized : heading;
        }
    }
}
