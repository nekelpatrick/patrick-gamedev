namespace TechDemo
{
    public static class FxMaterialSpecs
    {
        public const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";
        public const string FallbackShader = "Sprites/Default";
        public const int Count = (int)FxMaterialKind.Haze + 1;

        public static string AssetName(FxMaterialKind kind)
        {
            switch (kind)
            {
                case FxMaterialKind.Additive:
                    return "FxAdditive";
                case FxMaterialKind.Alpha:
                    return "FxAlpha";
                case FxMaterialKind.Spark:
                    return "FxSpark";
                case FxMaterialKind.Ember:
                    return "FxEmber";
                case FxMaterialKind.Smoke:
                    return "FxSmoke";
                case FxMaterialKind.Fire:
                    return "FxFire";
                case FxMaterialKind.Dust:
                    return "FxDust";
                case FxMaterialKind.Flake:
                    return "FxFlake";
                case FxMaterialKind.Ring:
                    return "FxRing";
                case FxMaterialKind.Splat:
                    return "FxSplat";
                case FxMaterialKind.Slash:
                    return "FxSlash";
                case FxMaterialKind.Glow:
                    return "FxGlow";
                case FxMaterialKind.Haze:
                    return "FxHaze";
                default:
                    return "FxColumn";
            }
        }

        public static FxTexture Texture(FxMaterialKind kind)
        {
            switch (kind)
            {
                case FxMaterialKind.Spark:
                    return FxTexture.Spark;
                case FxMaterialKind.Ember:
                    return FxTexture.Ember;
                case FxMaterialKind.Smoke:
                case FxMaterialKind.Fire:
                    return FxTexture.Smoke;
                case FxMaterialKind.Dust:
                    return FxTexture.Dust;
                case FxMaterialKind.Flake:
                    return FxTexture.Flake;
                case FxMaterialKind.Ring:
                    return FxTexture.Ring;
                case FxMaterialKind.Splat:
                    return FxTexture.Splat;
                case FxMaterialKind.Slash:
                    return FxTexture.Slash;
                case FxMaterialKind.Column:
                    return FxTexture.Noise;
                case FxMaterialKind.Haze:
                    return FxTexture.Haze;
                default:
                    return FxTexture.Dot;
            }
        }

        public static bool Additive(FxMaterialKind kind)
        {
            switch (kind)
            {
                case FxMaterialKind.Alpha:
                case FxMaterialKind.Smoke:
                case FxMaterialKind.Dust:
                case FxMaterialKind.Flake:
                case FxMaterialKind.Splat:
                case FxMaterialKind.Haze:
                    return false;
                default:
                    return true;
            }
        }

        public static float SoftFadeDistance(FxMaterialKind kind)
        {
            switch (kind)
            {
                case FxMaterialKind.Additive:
                case FxMaterialKind.Alpha:
                case FxMaterialKind.Fire:
                    return 0.6f;
                case FxMaterialKind.Spark:
                case FxMaterialKind.Ember:
                    return 0.12f;
                case FxMaterialKind.Smoke:
                    return 1f;
                case FxMaterialKind.Dust:
                    return 0.8f;
                case FxMaterialKind.Column:
                    return 1.2f;
                case FxMaterialKind.Haze:
                    return 1.5f;
                default:
                    return 0f;
            }
        }
    }
}
