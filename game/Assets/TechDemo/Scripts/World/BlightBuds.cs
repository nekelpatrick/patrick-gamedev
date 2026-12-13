using UnityEngine;

namespace TechDemo
{
    public static class BlightBuds
    {
        public const int MinBuds = 10;
        public const int MaxBuds = 20;
        public const float MinRatio = 0.2f;
        public const float MaxRatio = 0.4f;
        public const float SmallLobe = 0.12f;
        public const float LargeLobe = 0.6f;
        private const float Golden = 2.39996323f;

        public static int Count(float lobeRadius, float roll)
        {
            var bySize = Mathf.InverseLerp(SmallLobe, LargeLobe, lobeRadius);
            var mix = Mathf.Clamp01(bySize * 0.6f + Mathf.Clamp01(roll) * 0.4f);
            return Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(MinBuds, MaxBuds, mix)), MinBuds, MaxBuds);
        }

        public static float Ratio(int index, int count, float roll)
        {
            var t = count > 1 ? Mathf.Clamp01((float)index / (count - 1)) : 0f;
            var mix = Mathf.Clamp01(0.6f * (1f - t) + 0.4f * Mathf.Clamp01(roll));
            return Mathf.Lerp(MinRatio, MaxRatio, mix);
        }

        public static Vector3 Direction(int index, int count, float lowest, float spin, float drop)
        {
            lowest = Mathf.Clamp(lowest, -0.9f, 0.9f);
            var t = (index + 0.5f) / Mathf.Max(1, count);
            var y = Mathf.Clamp(1f - t * (1f - lowest) + drop, lowest, 0.98f);
            var ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            var azimuth = index * Golden + spin;
            return new Vector3(Mathf.Cos(azimuth) * ring, y, Mathf.Sin(azimuth) * ring);
        }

        public static float Sink(float ratio)
        {
            return 1f - Mathf.Clamp(ratio, MinRatio, MaxRatio) * 0.35f;
        }

        public static float Climb(float height01, float roll)
        {
            var h = Mathf.Clamp01(height01);
            var keep = 1f - h * h * (3f - 2f * h);
            return Mathf.Clamp01(keep * (0.75f + 0.5f * Mathf.Clamp01(roll)));
        }
    }
}
