using UnityEngine;

namespace TechDemo
{
    public static class FootingMath
    {
        public const byte Open = 0;
        public const byte Mat = 1;
        public const byte Thicket = 2;
        public const byte Tar = 3;
        public const int States = 4;

        public static float Factor(byte state, float mat, float thicket, float tar)
        {
            switch (state)
            {
                case Mat:
                    return Mathf.Clamp01(mat);
                case Thicket:
                    return Mathf.Clamp01(thicket);
                case Tar:
                    return Mathf.Clamp01(tar);
                default:
                    return 1f;
            }
        }

        public static float Living(float factor, float rust01)
        {
            return 1f - (1f - Mathf.Clamp01(factor)) * Mathf.Clamp01(rust01);
        }

        public static float Share(float footing, float share)
        {
            return 1f - (1f - Mathf.Clamp01(footing)) * Mathf.Clamp01(share);
        }

        public static float CrossSeconds(float width, float speed, float footing)
        {
            var pace = speed * Mathf.Clamp01(footing);
            return pace > 0.0001f ? width / pace : float.PositiveInfinity;
        }

        public static byte Stronger(byte a, byte b)
        {
            return a >= b ? a : b;
        }
    }
}
