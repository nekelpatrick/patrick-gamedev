using UnityEngine;

namespace TechDemo
{
    public static class StageRing
    {
        public static bool InLine(Vector2 center, Vector2 toCamera, Vector2 point, float depth, float halfWidth)
        {
            if (toCamera.sqrMagnitude < 0.0001f)
            {
                return false;
            }
            var axis = toCamera.normalized;
            var offset = point - center;
            var along = Vector2.Dot(offset, axis);
            if (along <= 0f || along > depth)
            {
                return false;
            }
            var across = offset.x * axis.y - offset.y * axis.x;
            return across > -halfWidth && across < halfWidth;
        }

        public static Vector2 Spot(Vector2 center, Vector2 toCamera, Vector2 from, float radius, float clearDegrees)
        {
            var axis = toCamera.sqrMagnitude > 0.0001f ? toCamera.normalized : Vector2.down;
            var offset = from - center;
            if (offset.sqrMagnitude < 0.0001f)
            {
                offset = new Vector2(axis.y, -axis.x);
            }
            var direction = offset.normalized;
            var angle = Vector2.SignedAngle(axis, direction);
            var limit = Mathf.Clamp(clearDegrees, 0f, 179f);
            if (angle > -limit && angle < limit)
            {
                angle = angle >= 0f ? limit : -limit;
                var radians = angle * Mathf.Deg2Rad;
                var cos = Mathf.Cos(radians);
                var sin = Mathf.Sin(radians);
                direction = new Vector2(axis.x * cos - axis.y * sin, axis.x * sin + axis.y * cos);
            }
            return center + direction * radius;
        }

        public static bool Aside(Vector2 center, Vector2 toCamera, Vector2 from, float depth, float halfWidth, float radius, float clearDegrees, out Vector2 spot)
        {
            if (!InLine(center, toCamera, from, depth, halfWidth))
            {
                spot = from;
                return false;
            }
            spot = Spot(center, toCamera, from, radius, clearDegrees);
            return true;
        }

        public static float ShoveSpeed(float distance, float friction)
        {
            return Mathf.Sqrt(2f * Mathf.Max(0f, friction) * Mathf.Max(0f, distance));
        }

        public static bool Robed(UnitKind kind)
        {
            return kind == UnitKind.Chaplain;
        }

        public static float Radius(UnitKind kind, int index, float radius, float stagger, float robedRadius)
        {
            var ring = radius + (index % 2) * stagger;
            return Robed(kind) ? Mathf.Max(ring, robedRadius) : ring;
        }

        public static Vector2 Watch(Vector2 center, Vector2 position, Vector2 fallback)
        {
            var away = position - center;
            return away.sqrMagnitude > 0.0001f ? away.normalized : fallback;
        }
    }
}
