using UnityEngine;

namespace TechDemo
{
    public static class RootPalette
    {
        public const float MaxSaturation = 0.35f;

        public static readonly Color Body = Hex(0x1c, 0x17, 0x14);
        public static readonly Color Top = Hex(0x2e, 0x24, 0x1e);
        public static readonly Color Crease = Hex(0x0f, 0x0c, 0x0a);
        public static readonly Color Bone = Hex(0xb8, 0xab, 0x94);
        public static readonly Color Sac = Hex(0x7a, 0x6e, 0x5e);
        public static readonly Color SacVein = Hex(0x3a, 0x2e, 0x26);
        public static readonly Color Mud = Hex(0x2a, 0x22, 0x1c);
        public static readonly Color MudLight = Hex(0x3d, 0x30, 0x28);
        public static readonly Color Debris = Hex(0x2b, 0x24, 0x1f);
        public static readonly Color Char = Hex(0x20, 0x1c, 0x1b);
        public static readonly Color Earth = Hex(0x2c, 0x24, 0x1e);
        public static readonly Color TarDeep = Hex(0x14, 0x12, 0x10);
        public static readonly Color TarLight = Hex(0x22, 0x1d, 0x19);
        public static readonly Color TarSkin = Hex(0x19, 0x15, 0x12);

        public static readonly Color Lump = Hex(0x24, 0x1d, 0x18);
        public static readonly Color Old = Hex(0x17, 0x13, 0x0f);

        public static readonly Color[] All = { Body, Top, Crease, Bone, Sac, SacVein, Mud, MudLight, Debris, Char, Earth, TarDeep, TarLight, TarSkin, Lump, Old };

        public static readonly Color Blood = Hex(0x0f, 0x09, 0x08);
        public static readonly Color CystRest = Hex(0x1c, 0x10, 0x0e);
        public static readonly Color CystVein = Hex(0x4a, 0x1c, 0x1a);
        public const float CystSmoothness = 0.85f;

        public const float TopSmoothness = 0.62f;
        public const float WetSmoothness = 0.76f;
        public const float SacSmoothness = 0.72f;
        public const float MudSmoothness = 0.8f;
        public const float TarSmoothness = 0.9f;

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

        public static float Luma(Color color)
        {
            return 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
        }

        private static Color Hex(int r, int g, int b)
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }
    }
}
