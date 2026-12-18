using UnityEngine;

namespace TechDemo
{
    internal readonly struct ThreatArea
    {
        private ThreatArea(bool lane, Vector2 origin, Vector2 direction, float size, float halfWidth)
        {
            IsLane = lane;
            Origin = origin;
            Direction = direction;
            Size = size;
            HalfWidth = halfWidth;
        }

        public bool IsLane { get; }

        public Vector2 Origin { get; }

        public Vector2 Direction { get; }

        public float Size { get; }

        public float HalfWidth { get; }

        public static ThreatArea Disc(Vector2 center, float radius)
        {
            return new ThreatArea(false, center, Vector2.up, Mathf.Max(0f, radius), 0f);
        }

        public static ThreatArea Lane(Vector2 from, Vector2 direction, float length, float halfWidth)
        {
            var heading = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector2.up;
            return new ThreatArea(true, from, heading, Mathf.Max(0f, length), Mathf.Max(0f, halfWidth));
        }

        public static float Fill(float elapsed, float duration)
        {
            return duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
        }

        public bool Covers(Vector2 point, float pad)
        {
            var offset = point - Origin;
            if (!IsLane)
            {
                var reach = Size + pad;
                return offset.sqrMagnitude <= reach * reach;
            }
            var along = Vector2.Dot(offset, Direction);
            if (along < -pad || along > Size + pad)
            {
                return false;
            }
            var across = Mathf.Abs(offset.x * Direction.y - offset.y * Direction.x);
            return across <= HalfWidth + pad;
        }

        public Vector2 Away(Vector2 point)
        {
            var offset = point - Origin;
            if (IsLane)
            {
                var side = offset.x * Direction.y - offset.y * Direction.x >= 0f ? 1f : -1f;
                return new Vector2(Direction.y, -Direction.x) * side;
            }
            return offset.sqrMagnitude > 1e-6f ? offset.normalized : Vector2.right;
        }
    }
}
