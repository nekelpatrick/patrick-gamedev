using UnityEngine;

namespace TechDemo
{
    public sealed class RootLane
    {
        private readonly Vector2[] _points;

        public RootLane(Vector2[] points, float halfWidth, int region, bool main)
        {
            _points = points;
            HalfWidth = halfWidth;
            Region = region;
            Main = main;
            var length = 0f;
            for (var i = 1; i < points.Length; i++)
            {
                length += (points[i] - points[i - 1]).magnitude;
            }
            Length = length;
        }

        public float HalfWidth { get; }

        public int Region { get; }

        public bool Main { get; }

        public float Length { get; }

        public int Count => _points.Length;

        public Vector2 Point(int index)
        {
            return _points[Mathf.Clamp(index, 0, _points.Length - 1)];
        }

        public float Distance(Vector2 point)
        {
            var best = float.MaxValue;
            for (var i = 1; i < _points.Length; i++)
            {
                var a = _points[i - 1];
                var ab = _points[i] - a;
                var sqr = ab.sqrMagnitude;
                var t = sqr > 1e-6f ? Mathf.Clamp01(Vector2.Dot(point - a, ab) / sqr) : 0f;
                var d = (a + ab * t - point).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                }
            }
            return Mathf.Sqrt(best);
        }

        public float Clearance(Vector2 point)
        {
            return Distance(point) - HalfWidth;
        }

        public Vector2 At(float distance, out Vector2 direction)
        {
            var left = Mathf.Max(0f, distance);
            for (var i = 1; i < _points.Length; i++)
            {
                var ab = _points[i] - _points[i - 1];
                var span = ab.magnitude;
                if (left <= span || i == _points.Length - 1)
                {
                    direction = span > 1e-5f ? ab / span : Vector2.up;
                    return _points[i - 1] + direction * Mathf.Min(left, span);
                }
                left -= span;
            }
            direction = Vector2.up;
            return _points[0];
        }
    }
}
