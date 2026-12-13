using UnityEngine;

namespace TechDemo
{
    public static class SpawnRing
    {
        public const int Tries = 8;
        public const float Clearance = 0.45f;
        public const float StepOut = 0.15f;

        public static Vector2 Spot(Vector2 mouth, float radius, Vector2 direction, float roll, int attempt)
        {
            var reach = radius * (Mathf.Lerp(0.85f, 1.2f, Mathf.Clamp01(roll)) + StepOut * Mathf.Max(0, attempt));
            return mouth + direction * reach;
        }
    }
}
