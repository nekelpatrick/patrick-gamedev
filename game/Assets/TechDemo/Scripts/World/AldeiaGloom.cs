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

        public static readonly Color Cold = new Color(0.7f, 0.69f, 0.67f, 1f);
        public static readonly Color MoonFill = new Color(0.46f, 0.46f, 0.47f, 1f);
        public static readonly Color Fog = new Color(0.16f, 0.135f, 0.115f, 0.07f);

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
