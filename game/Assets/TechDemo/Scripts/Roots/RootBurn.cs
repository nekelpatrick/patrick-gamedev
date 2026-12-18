using UnityEngine;

namespace TechDemo
{
    public static class RootBurn
    {
        public static float Age(float now, float start, float distance, float speed)
        {
            return now - start - distance / Mathf.Max(0.1f, speed);
        }

        public static float Crumble(float now, float start, float distance, float speed, float seconds)
        {
            return Mathf.Clamp01(Age(now, start, distance, speed) / Mathf.Max(0.1f, seconds));
        }

        public static float Ember(float now, float start, float distance, float speed, float seconds)
        {
            var age = Age(now, start, distance, speed);
            return age > 0f ? 1f - Mathf.Clamp01(age / (Mathf.Max(0.1f, seconds) * 1.7f)) : 0f;
        }

        public static float Flatten(float height, float crumble)
        {
            var flat = Mathf.Min(height, 0f) * 0.08f + Mathf.Max(height, 0f) * 0.04f + 0.014f;
            return Mathf.Lerp(height, flat, Mathf.Clamp01(crumble));
        }
    }
}
