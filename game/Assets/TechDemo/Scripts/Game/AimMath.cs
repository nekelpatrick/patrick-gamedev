using UnityEngine;

namespace TechDemo
{
    public static class AimMath
    {
        public const float AnglePenalty = 1.5f;

        public static float Score(Vector2 offset, Vector2 forward, float radius, float cosHalf)
        {
            var sqr = offset.sqrMagnitude;
            if (sqr > radius * radius)
            {
                return -1f;
            }
            if (sqr < 0.000001f)
            {
                return 0f;
            }
            var distance = Mathf.Sqrt(sqr);
            var dot = Vector2.Dot(offset / distance, forward);
            if (dot < cosHalf)
            {
                return -1f;
            }
            return distance * (1f + (1f - dot) * AnglePenalty);
        }

        public static bool Buffered(float pressedAt, float now, float window)
        {
            return now >= pressedAt && now - pressedAt <= window;
        }

        public static float CancelAt(float hitAt, float duration, float afterHit, float share)
        {
            return Mathf.Min(duration, Mathf.Max(hitAt + afterHit, duration * share));
        }

        public static Vector2 Lead(Vector2 from, Vector2 target, Vector2 targetMove, float seconds, Vector2 fallback)
        {
            var aim = target + targetMove * seconds - from;
            return aim.sqrMagnitude > 0.0001f ? aim.normalized : fallback;
        }

        public static int StepIndex(int chainIndex, int chainLength, int steps)
        {
            if (steps <= 1)
            {
                return 0;
            }
            if (chainIndex >= chainLength - 1)
            {
                return steps - 1;
            }
            return Mathf.Clamp(chainIndex, 0, steps - 2);
        }
    }
}
