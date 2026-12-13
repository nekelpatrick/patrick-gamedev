using UnityEngine;

namespace TechDemo
{
    public static class AldeiaGloom
    {
        public const int Region = 1;
        public const float Feather = 4f;
        public const float CleansedShare = 0.3f;
        public const float GroundDarken = 0.92f;
        public const float FleshDarken = 0.42f;

        public static readonly Color Cold = new Color(0.6f, 0.71f, 0.86f, 1f);
        public static readonly Color MoonFill = new Color(0.52f, 0.64f, 0.82f, 1f);
        public static readonly Color Fog = new Color(0.32f, 0.37f, 0.44f, 0.07f);

        public static float MinZ => WorldLayout.RegionMinZ(Region);

        public static float MaxZ => WorldLayout.RegionMaxZ(Region);

        public static float Weight(float z)
        {
            var enter = Ramp(MinZ - Feather, MinZ + Feather, z);
            var leave = Ramp(MaxZ - Feather, MaxZ + Feather, z);
            return enter * (1f - leave);
        }

        public static float Strength(float alive01)
        {
            return Mathf.Lerp(CleansedShare, 1f, Mathf.Clamp01(alive01));
        }

        public static Color Shade(float value)
        {
            return new Color(Cold.r * value, Cold.g * value, Cold.b * value, 1f);
        }

        public static Vector4 Band(float strength)
        {
            return new Vector4(MinZ, MaxZ, Feather, Mathf.Clamp01(strength));
        }

        private static float Ramp(float from, float to, float value)
        {
            var t = Mathf.Clamp01((value - from) / Mathf.Max(1e-4f, to - from));
            return t * t * (3f - 2f * t);
        }
    }
}
