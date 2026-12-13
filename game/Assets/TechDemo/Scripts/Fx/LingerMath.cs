using UnityEngine;

namespace TechDemo
{
    public static class LingerMath
    {
        public static bool Breaks(Vector3 commander, Vector3 from, float breakDistance)
        {
            var away = commander - from;
            away.y = 0f;
            return away.sqrMagnitude > breakDistance * breakDistance;
        }

        public static float CutSeconds(float elapsed, float seconds, float fadeIn, float fadeOut)
        {
            var rising = fadeIn > 0f && elapsed < fadeIn ? Mathf.Max(0f, elapsed) / fadeIn : 1f;
            var end = elapsed + Mathf.Max(0f, fadeOut) * rising;
            return end < seconds ? end : seconds;
        }

        public static Vector3 Toward(Vector3 goal, Vector3 point, float pull, float weight)
        {
            var shift = point - goal;
            shift.y = 0f;
            return goal + shift * (Mathf.Clamp01(pull) * Mathf.Clamp01(weight));
        }
    }
}
