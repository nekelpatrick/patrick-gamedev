using UnityEngine;

namespace TechDemo
{
    public static class RootPalette
    {
        public const float MaxSaturation = 0.35f;

        public static readonly Color Body = Hex(0x1c, 0x17, 0x14);
        public static readonly Color Top = Hex(0x2e, 0x24, 0x1e);
        public static readonly Color Crust = Hex(0x6d, 0x66, 0x63);
        public static readonly Color Bone = Hex(0xb8, 0xab, 0x94);
        public static readonly Color Char = Hex(0x20, 0x1c, 0x1b);
        public static readonly Color CharLight = Hex(0x37, 0x32, 0x31);
        public static readonly Color AshCrust = Hex(0xa1, 0x9a, 0x95);
        public static readonly Color Ash = Hex(0xbc, 0xb7, 0xb2);
        public static readonly Color TarDeep = Hex(0x14, 0x12, 0x10);
        public static readonly Color TarLight = Hex(0x22, 0x1d, 0x19);
        public static readonly Color TarRim = Hex(0x3a, 0x33, 0x2e);

        public static readonly Color[] All = { Body, Top, Crust, Bone, Char, CharLight, AshCrust, Ash, TarDeep, TarLight, TarRim };

        public static bool Safe(Color color)
        {
            if (color.r + 0.0005f < color.g || color.g + 0.0005f < color.b)
            {
                return false;
            }
            return Saturation(color) <= MaxSaturation + 0.0005f;
        }

        public static float Saturation(Color color)
        {
            var max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            var min = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
            return max <= 0.0001f ? 0f : (max - min) / max;
        }

        private static Color Hex(int r, int g, int b)
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }
    }
}
