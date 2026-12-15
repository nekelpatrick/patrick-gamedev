using UnityEngine;

namespace TechDemo
{
    internal static class EdgeMarkerMath
    {
        public const float ArrivedMetres = 3f;

        public static bool Arrived(float distance)
        {
            return distance < ArrivedMetres;
        }

        public static bool InView(Vector3 screenPoint, Rect view)
        {
            return screenPoint.z > 0f && view.Contains(new Vector2(screenPoint.x, screenPoint.y));
        }

        public static Vector2 Direction(Vector3 screenPoint, Vector2 origin)
        {
            var direction = new Vector2(screenPoint.x, screenPoint.y) - origin;
            if (screenPoint.z < 0f)
            {
                direction = -direction;
            }
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        }

        public static Vector2 Clamp(Vector2 origin, Vector2 direction, Rect bounds)
        {
            var reach = float.MaxValue;
            if (direction.x > 0.0001f)
            {
                reach = Mathf.Min(reach, (bounds.xMax - origin.x) / direction.x);
            }
            else if (direction.x < -0.0001f)
            {
                reach = Mathf.Min(reach, (bounds.xMin - origin.x) / direction.x);
            }
            if (direction.y > 0.0001f)
            {
                reach = Mathf.Min(reach, (bounds.yMax - origin.y) / direction.y);
            }
            else if (direction.y < -0.0001f)
            {
                reach = Mathf.Min(reach, (bounds.yMin - origin.y) / direction.y);
            }
            if (reach == float.MaxValue)
            {
                return origin;
            }
            return origin + direction * Mathf.Max(0f, reach);
        }

        public static float Angle(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        public static int Metres(float distance)
        {
            return Mathf.Max(0, Mathf.RoundToInt(distance));
        }
    }
}
