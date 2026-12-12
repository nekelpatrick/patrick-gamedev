using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class ScreenEdge
    {
        private const float MinAxis = 0.001f;

        public static bool TryPin(Vector2 center, Vector2 halfExtents, Vector2 target, out Vector2 position, out float degrees)
        {
            var delta = target - center;
            var absX = Mathf.Abs(delta.x);
            var absY = Mathf.Abs(delta.y);
            if (absX <= halfExtents.x && absY <= halfExtents.y)
            {
                position = target;
                degrees = 0f;
                return false;
            }
            var scale = Mathf.Min(halfExtents.x / Mathf.Max(MinAxis, absX), halfExtents.y / Mathf.Max(MinAxis, absY));
            position = center + delta * scale;
            degrees = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            return true;
        }
    }
}
