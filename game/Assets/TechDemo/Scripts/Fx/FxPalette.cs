using UnityEngine;

namespace TechDemo
{
    internal static class FxPalette
    {
        public static readonly Color Gold = new Color(1f, 0.76f, 0.34f);
        public static readonly Color GoldPale = new Color(1f, 0.9f, 0.62f);
        public static readonly Color WarmWhite = new Color(1f, 0.95f, 0.84f);
        public static readonly Color SlagHot = new Color(1f, 0.86f, 0.52f);
        public static readonly Color Slag = new Color(1f, 0.56f, 0.16f);
        public static readonly Color Ember = new Color(1f, 0.44f, 0.11f);
        public static readonly Color EmberDeep = new Color(0.72f, 0.14f, 0.04f);
        public static readonly Color Rust = new Color(0.47f, 0.19f, 0.08f);
        public static readonly Color RustDark = new Color(0.2f, 0.08f, 0.05f);
        public static readonly Color Soot = new Color(0.06f, 0.05f, 0.05f);
        public static readonly Color Stone = new Color(0.26f, 0.23f, 0.21f);
        public static readonly Color Blood = new Color(0.33f, 0.02f, 0.02f);
        public static readonly Color BloodDark = new Color(0.16f, 0.01f, 0.01f);
        public static readonly Color Dust = new Color(0.52f, 0.46f, 0.38f);
        public static readonly Color DustDark = new Color(0.36f, 0.31f, 0.26f);
        public static readonly Color Ash = new Color(0.42f, 0.4f, 0.38f);
        public static readonly Color AshDark = new Color(0.24f, 0.23f, 0.22f);
        public static readonly Color Bone = new Color(0.94f, 0.91f, 0.84f);
        public static readonly Color WolfRed = new Color(0.82f, 0.09f, 0.04f);
        public static readonly Color FogDay = new Color(0.66f, 0.56f, 0.46f);
        public static readonly Color FogNight = new Color(0.3f, 0.34f, 0.4f);
        public static readonly Color MoteDay = new Color(1f, 0.8f, 0.52f);
        public static readonly Color MoteNight = new Color(0.62f, 0.68f, 0.78f);
        public static readonly Color Firefly = new Color(1f, 0.72f, 0.3f);
        public static readonly Color LightGold = new Color(1f, 0.8f, 0.48f);
        public static readonly Color LightEmber = new Color(1f, 0.5f, 0.2f);
        public static readonly Color LightWolf = new Color(1f, 0.32f, 0.1f);

        public static Color Alpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }
    }
}
