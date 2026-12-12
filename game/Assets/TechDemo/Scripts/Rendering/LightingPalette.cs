using UnityEngine;

namespace TechDemo
{
    public static class LightingPalette
    {
        public const string ShaftMaterial = DemoPaths.Materials + "LightShaft";
        public const string DecalMaterial = DemoPaths.Materials + "Decal";
        public const int CardRenderingLayer = 1;
        public const uint CardRenderingLayerMask = 1u | (1u << CardRenderingLayer);

        public static readonly Color GloomSunColor = new Color(0.66f, 0.63f, 0.6f);
        public static readonly Color DaySunColor = new Color(1f, 0.78f, 0.52f);
        public static readonly Color BloomTint = new Color(1f, 0.9f, 0.76f);
        public static readonly Color MoonColor = new Color(0.5f, 0.68f, 0.85f);
        public static readonly Color GloomFillColor = new Color(0.76f, 0.71f, 0.66f);
        public static readonly Color DayFillColor = new Color(1f, 0.93f, 0.82f);
        public static readonly Color NightFillColor = new Color(0.52f, 0.63f, 0.78f);
        public static readonly Color ShaftColor = new Color(1f, 0.88f, 0.66f);

        public static readonly Color GloomSky = new Color(0.39f, 0.4f, 0.42f);
        public static readonly Color GloomEquator = new Color(0.37f, 0.345f, 0.32f);
        public static readonly Color GloomGround = new Color(0.16f, 0.145f, 0.13f);
        public static readonly Color GloomFog = new Color(0.29f, 0.27f, 0.25f);
        public static readonly Color GloomFilter = new Color(0.97f, 0.96f, 0.945f);

        public static readonly Color DaySky = new Color(0.46f, 0.48f, 0.52f);
        public static readonly Color DayEquator = new Color(0.52f, 0.45f, 0.37f);
        public static readonly Color DayGround = new Color(0.24f, 0.2f, 0.15f);
        public static readonly Color DayFog = new Color(0.64f, 0.6f, 0.52f);
        public static readonly Color DayFilter = new Color(1f, 0.98f, 0.95f);

        public static readonly Color NightTakenSky = new Color(0.17f, 0.2f, 0.24f);
        public static readonly Color NightTakenEquator = new Color(0.13f, 0.145f, 0.165f);
        public static readonly Color NightTakenGround = new Color(0.05f, 0.055f, 0.065f);
        public static readonly Color NightTakenFog = new Color(0.075f, 0.09f, 0.105f);

        public static readonly Color NightSky = new Color(0.15f, 0.22f, 0.29f);
        public static readonly Color NightEquator = new Color(0.11f, 0.165f, 0.22f);
        public static readonly Color NightGround = new Color(0.045f, 0.06f, 0.075f);
        public static readonly Color NightFog = new Color(0.06f, 0.085f, 0.12f);
        public static readonly Color NightFilter = new Color(0.95f, 0.98f, 1f);

        public static readonly Color SplitShadows = new Color(0.4f, 0.46f, 0.5f);
        public static readonly Color SplitHighlights = new Color(0.6f, 0.52f, 0.42f);

        public const FogMode Fog = FogMode.Linear;
        public const float DefaultFocusDistance = 27f;
        public const float GloomFogStart = 0.72f;
        public const float GloomFogEnd = 2.5f;
        public const float DayFogStart = 1.3f;
        public const float DayFogEnd = 5.9f;
        public const float NightTakenFogStart = 0.9f;
        public const float NightTakenFogEnd = 2.3f;
        public const float NightFogStart = 0.85f;
        public const float NightFogEnd = 2.4f;

        public static LightLook Gloom => new LightLook(GloomSky, GloomEquator, GloomGround, GloomFog, GloomFogStart, GloomFogEnd, 0.45f, 10f, -16f, GloomFilter, 0.3f, 0f);

        public static LightLook Day => new LightLook(DaySky, DayEquator, DayGround, DayFog, DayFogStart, DayFogEnd, 0.1f, 12f, -5f, DayFilter, 0.24f, 4f);

        public static LightLook NightTaken => new LightLook(NightTakenSky, NightTakenEquator, NightTakenGround, NightTakenFog, NightTakenFogStart, NightTakenFogEnd, 0.1f, 12f, -26f, NightFilter, 0.4f, -4f);

        public static LightLook Night => new LightLook(NightSky, NightEquator, NightGround, NightFog, NightFogStart, NightFogEnd, -0.25f, 12f, -30f, NightFilter, 0.42f, -4f);
    }
}
