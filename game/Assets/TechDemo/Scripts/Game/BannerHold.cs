using UnityEngine;

namespace TechDemo
{
    public static class BannerHold
    {
        public static float Time(float time, float length, float fadeIn, float fadeOut, bool held)
        {
            if (!held)
            {
                return time;
            }
            var full = Mathf.Max(Mathf.Max(0f, fadeIn), length - Mathf.Max(0f, fadeOut));
            return time > full ? full : time;
        }

        public static bool Holds(string shown, string held)
        {
            return held != null && shown != null && string.Equals(shown, held, System.StringComparison.Ordinal);
        }
    }
}
