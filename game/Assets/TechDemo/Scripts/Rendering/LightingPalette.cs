using UnityEngine;

namespace TechDemo
{
    public static class LightingPalette
    {
        public static readonly Color SunColor = new Color(1f, 0.62f, 0.35f);
        public static readonly Color SunsetColor = new Color(1f, 0.45f, 0.22f);
        public static readonly Color MoonColor = new Color(0.5f, 0.68f, 0.85f);

        public static readonly Color DuskSky = new Color(0.4f, 0.47f, 0.56f);
        public static readonly Color DuskEquator = new Color(0.5f, 0.4f, 0.34f);
        public static readonly Color DuskGround = new Color(0.22f, 0.17f, 0.13f);
        public static readonly Color NightSky = new Color(0.15f, 0.22f, 0.29f);
        public static readonly Color NightEquator = new Color(0.11f, 0.165f, 0.22f);
        public static readonly Color NightGround = new Color(0.045f, 0.06f, 0.075f);

        public static readonly Color DuskFog = new Color(0.32f, 0.24f, 0.22f);
        public static readonly Color NightFog = new Color(0.06f, 0.085f, 0.12f);

        public static readonly Color SplitShadows = new Color(0.4f, 0.48f, 0.56f);
        public static readonly Color SplitHighlights = new Color(0.6f, 0.52f, 0.42f);

        public const FogMode Fog = FogMode.Linear;
        public const float DefaultFocusDistance = 34f;
        public const float DuskFogStart = 0.9f;
        public const float DuskFogEnd = 2.8f;
        public const float NightFogStart = 0.85f;
        public const float NightFogEnd = 2.4f;
    }
}
