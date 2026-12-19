using UnityEngine;

namespace TechDemo
{
    public static class LightingPalette
    {
        public const string ShaftMaterial = DemoPaths.Materials + "LightShaft";
        public const string DecalMaterial = DemoPaths.Materials + "Decal";
        public const int CardRenderingLayer = 1;
        public const uint CardRenderingLayerMask = 1u | (1u << CardRenderingLayer);

        public static readonly Color GloomSunColor = new Color(0.82f, 0.8f, 0.76f);
        public static readonly Color DaySunColor = new Color(1f, 0.78f, 0.52f);
        public static readonly Color BloomTint = new Color(1f, 0.9f, 0.76f);
        public static readonly Color MoonColor = new Color(0.68f, 0.67f, 0.66f);
        public static readonly Color GloomFillColor = new Color(0.86f, 0.83f, 0.78f);
        public static readonly Color DayFillColor = new Color(1f, 0.93f, 0.82f);
        public static readonly Color NightFillColor = new Color(0.72f, 0.68f, 0.62f);
        public static readonly Color ShaftColor = new Color(1f, 0.88f, 0.66f);

        public static readonly Color GloomSky = new Color(1.156f, 1.148f, 1.14f);
        public static readonly Color GloomEquator = new Color(0.805f, 0.795f, 0.784f);
        public static readonly Color GloomGround = new Color(0.291f, 0.285f, 0.279f);
        public static readonly Color GloomFog = new Color(0.18f, 0.149f, 0.125f);
        public static readonly Color GloomFilter = new Color(0.97f, 0.96f, 0.945f);

        public static readonly Color ColdSunColor = new Color(0.86f, 0.84f, 0.8f);
        public static readonly Color ColdFillColor = new Color(0.8f, 0.8f, 0.8f);
        public static readonly Color ColdHighlights = new Color(0.58f, 0.56f, 0.53f);
        public static readonly Color ColdSky = new Color(1.12f, 1.12f, 1.122f);
        public static readonly Color ColdEquator = new Color(0.671f, 0.669f, 0.667f);
        public static readonly Color ColdGround = new Color(0.221f, 0.217f, 0.214f);
        public static readonly Color ColdFog = new Color(0.118f, 0.098f, 0.082f);
        public static readonly Color ColdFilter = new Color(0.96f, 0.955f, 0.95f);

        public static readonly Color DaySky = new Color(0.46f, 0.48f, 0.52f);
        public static readonly Color DayEquator = new Color(0.52f, 0.45f, 0.37f);
        public static readonly Color DayGround = new Color(0.24f, 0.2f, 0.15f);
        public static readonly Color DayFog = new Color(0.64f, 0.6f, 0.52f);
        public static readonly Color DayFilter = new Color(1f, 0.98f, 0.95f);

        public static readonly Color NightTakenSky = new Color(0.21f, 0.21f, 0.215f);
        public static readonly Color NightTakenEquator = new Color(0.2f, 0.2f, 0.2f);
        public static readonly Color NightTakenGround = new Color(0.1f, 0.097f, 0.094f);
        public static readonly Color NightTakenFog = new Color(0.036f, 0.031f, 0.027f);

        public static readonly Color NightSky = new Color(0.21f, 0.21f, 0.215f);
        public static readonly Color NightEquator = new Color(0.19f, 0.19f, 0.19f);
        public static readonly Color NightGround = new Color(0.095f, 0.093f, 0.09f);
        public static readonly Color NightFog = new Color(0.09f, 0.09f, 0.092f);
        public static readonly Color NightFilter = new Color(0.98f, 0.98f, 0.99f);

        public static readonly Color SplitShadows = new Color(0.5f, 0.485f, 0.47f);
        public static readonly Color SplitHighlights = new Color(0.55f, 0.54f, 0.53f);

        public const FogMode Fog = FogMode.Linear;
        public const float DefaultFocusDistance = 27f;
        public const float MinFogStart = 1.15f;
        public const float GloomFogStart = 1.25f;
        public const float GloomFogEnd = 3.2f;
        public const float GloomSunIntensity = 0.95f;
        public const float GloomShadowStrength = 0.45f;
        public const float GloomFillIntensity = 0.95f;
        public const float ColdFogStart = 1.15f;
        public const float ColdFogEnd = 2.7f;
        public const float ColdSunIntensity = 1.1f;
        public const float ColdShadowStrength = 0.9f;
        public const float ColdFillIntensity = 0.7f;
        public const float DayFogStart = 1.3f;
        public const float DayFogEnd = 5.9f;
        public const float NightTakenFogStart = 1.2f;
        public const float NightTakenFogEnd = 2.8f;
        public const float NightFogStart = 1.2f;
        public const float NightFogEnd = 2.9f;

        public static LightLook Gloom => new LightLook(GloomSky, GloomEquator, GloomGround, GloomFog, GloomFogStart, GloomFogEnd, 0.98f, 12f, -16f, GloomFilter, 0.2f, 2f);

        public static LightLook Cold => new LightLook(ColdSky, ColdEquator, ColdGround, ColdFog, ColdFogStart, ColdFogEnd, 1.27f, 15f, -22f, ColdFilter, 0.28f, -3f);

        public static RegionMood Campos => new RegionMood(Gloom, GloomSunColor, GloomSunIntensity, GloomShadowStrength, GloomFillColor, GloomFillIntensity, SplitHighlights, 1f);

        public static RegionMood Aldeia => new RegionMood(Cold, ColdSunColor, ColdSunIntensity, ColdShadowStrength, ColdFillColor, ColdFillIntensity, ColdHighlights, 0f);

        public static RegionMood Abadia => Campos;

        public static RegionMood[] TakenMoods()
        {
            return new[] { Campos, Aldeia, Abadia };
        }

        public static LightLook Day => new LightLook(DaySky, DayEquator, DayGround, DayFog, DayFogStart, DayFogEnd, 0.1f, 12f, -5f, DayFilter, 0.24f, 4f);

        public static LightLook NightTaken => new LightLook(NightTakenSky, NightTakenEquator, NightTakenGround, NightTakenFog, NightTakenFogStart, NightTakenFogEnd, 0.27f, 4f, -20f, NightFilter, 0.3f, -2f);

        public static LightLook Night => new LightLook(NightSky, NightEquator, NightGround, NightFog, NightFogStart, NightFogEnd, 0.25f, 4f, -22f, NightFilter, 0.3f, -2f);
    }
}
