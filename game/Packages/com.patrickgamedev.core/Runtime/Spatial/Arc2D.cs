using UnityEngine;

namespace PatrickGamedev.Core
{
    public readonly struct Arc2D
    {
        private readonly Vector2 _origin;
        private readonly Vector2 _facing;
        private readonly float _reachSqr;
        private readonly float _cosHalf;
        private readonly float _innerSqr;

        public Arc2D(Vector2 origin, Vector2 facing, float reach, float arcDegrees, float innerRadius)
        {
            _origin = origin;
            _facing = facing.sqrMagnitude > 0.000001f ? facing.normalized : Vector2.right;
            _reachSqr = reach * reach;
            _cosHalf = Mathf.Cos(Mathf.Clamp(arcDegrees, 0f, 360f) * 0.5f * Mathf.Deg2Rad);
            _innerSqr = innerRadius * innerRadius;
        }

        public Vector2 Origin => _origin;
        public Vector2 Facing => _facing;

        public bool Contains(Vector2 point)
        {
            return Contains(point, out _);
        }

        public bool Contains(Vector2 point, out float distanceSqr)
        {
            var offset = point - _origin;
            distanceSqr = offset.sqrMagnitude;
            if (distanceSqr > _reachSqr)
            {
                return false;
            }
            if (distanceSqr <= _innerSqr)
            {
                return true;
            }
            return Vector2.Dot(offset, _facing) >= _cosHalf * Mathf.Sqrt(distanceSqr);
        }
    }
}
