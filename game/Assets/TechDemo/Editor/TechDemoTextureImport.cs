using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TechDemo.Editor
{
    public sealed class TechDemoTextureImport : AssetPostprocessor
    {
        public const string Root = "Assets/TechDemo/Resources/TechDemo/";
        public const float AlphaCutoff = 0.4f;
        public const float DecalCutoff = 0.5f;
        public const int DecalMaxSize = 1024;
        private const uint ImportVersion = 3;
        private const string CharactersFolder = "Characters/";
        private const string TexturesFolder = "Textures/";
        private const string FxFolder = "Fx/";
        private const string DecalsFolder = "Decals/";
        private const string HeightSuffix = "_height";
        private const string AlbedoSuffix = "_albedo";
        private const string BannerName = "banner";
        private const string EmbersName = "rust_embers";
        private const float DefaultBumpiness = 0.1f;

        public override uint GetVersion()
        {
            return ImportVersion;
        }

        private void OnPreprocessTexture()
        {
            var importer = assetImporter as TextureImporter;
            if (importer != null)
            {
                Apply(importer, assetPath);
            }
        }

        public static bool Handles(string path)
        {
            return path != null && path.StartsWith(Root, StringComparison.Ordinal);
        }

        public static bool Apply(TextureImporter importer, string path)
        {
            if (importer == null || !Handles(path))
            {
                return false;
            }

            var relative = path.Substring(Root.Length);
            var name = Path.GetFileNameWithoutExtension(path);
            var changed = false;
            if (relative.StartsWith(CharactersFolder, StringComparison.Ordinal))
            {
                ApplyCutout(importer, ref changed, 4);
                Set(ref changed, importer.mipmapFilter, TextureImporterMipFilter.KaiserFilter, v => importer.mipmapFilter = v);
            }
            else if (relative.StartsWith(TexturesFolder, StringComparison.Ordinal))
            {
                if (name.EndsWith(HeightSuffix, StringComparison.Ordinal))
                {
                    ApplyHeight(importer, ref changed, Bumpiness(name));
                }
                else if (name == BannerName)
                {
                    ApplyCutout(importer, ref changed, 4);
                }
                else if (name == EmbersName)
                {
                    ApplyMask(importer, ref changed);
                }
                else
                {
                    ApplyAlbedo(importer, ref changed);
                }
            }
            else if (relative.StartsWith(FxFolder, StringComparison.Ordinal))
            {
                ApplyFx(importer, ref changed);
            }
            else if (relative.StartsWith(DecalsFolder, StringComparison.Ordinal))
            {
                ApplyDecal(importer, ref changed);
            }

            return changed;
        }

        private static float Bumpiness(string name)
        {
            if (name.StartsWith("cobble", StringComparison.Ordinal))
            {
                return 0.14f;
            }

            if (name.StartsWith("stone", StringComparison.Ordinal) || name.StartsWith("rust", StringComparison.Ordinal))
            {
                return 0.12f;
            }

            if (name.StartsWith("grass", StringComparison.Ordinal))
            {
                return 0.07f;
            }

            if (name.StartsWith("wood", StringComparison.Ordinal) || name.StartsWith("dirt", StringComparison.Ordinal) || name.StartsWith("iron", StringComparison.Ordinal))
            {
                return 0.09f;
            }

            return DefaultBumpiness;
        }

        private static void ApplyCutout(TextureImporter importer, ref bool changed, int aniso)
        {
            Set(ref changed, importer.textureType, TextureImporterType.Default, v => importer.textureType = v);
            Set(ref changed, importer.textureShape, TextureImporterShape.Texture2D, v => importer.textureShape = v);
            Set(ref changed, importer.sRGBTexture, true, v => importer.sRGBTexture = v);
            Set(ref changed, importer.alphaSource, TextureImporterAlphaSource.FromInput, v => importer.alphaSource = v);
            Set(ref changed, importer.alphaIsTransparency, true, v => importer.alphaIsTransparency = v);
            Set(ref changed, importer.mipmapEnabled, true, v => importer.mipmapEnabled = v);
            Set(ref changed, importer.mipMapsPreserveCoverage, true, v => importer.mipMapsPreserveCoverage = v);
            Set(ref changed, importer.alphaTestReferenceValue, AlphaCutoff, v => importer.alphaTestReferenceValue = v);
            Set(ref changed, importer.npotScale, TextureImporterNPOTScale.None, v => importer.npotScale = v);
            Set(ref changed, importer.wrapMode, TextureWrapMode.Clamp, v => importer.wrapMode = v);
            Set(ref changed, importer.filterMode, FilterMode.Trilinear, v => importer.filterMode = v);
            Set(ref changed, importer.anisoLevel, aniso, v => importer.anisoLevel = v);
            ApplyStorage(importer, ref changed, 2048);
        }

        private static void ApplyHeight(TextureImporter importer, ref bool changed, float bumpiness)
        {
            Set(ref changed, importer.textureType, TextureImporterType.NormalMap, v => importer.textureType = v);
            Set(ref changed, importer.textureShape, TextureImporterShape.Texture2D, v => importer.textureShape = v);
            Set(ref changed, importer.convertToNormalmap, true, v => importer.convertToNormalmap = v);
            Set(ref changed, importer.heightmapScale, bumpiness, v => importer.heightmapScale = v);
            Set(ref changed, importer.normalmapFilter, TextureImporterNormalFilter.Sobel, v => importer.normalmapFilter = v);
            Set(ref changed, importer.mipmapEnabled, true, v => importer.mipmapEnabled = v);
            Set(ref changed, importer.wrapMode, TextureWrapMode.Repeat, v => importer.wrapMode = v);
            Set(ref changed, importer.filterMode, FilterMode.Trilinear, v => importer.filterMode = v);
            Set(ref changed, importer.anisoLevel, 8, v => importer.anisoLevel = v);
            ApplyStorage(importer, ref changed, 2048);
        }

        private static void ApplyAlbedo(TextureImporter importer, ref bool changed)
        {
            Set(ref changed, importer.textureType, TextureImporterType.Default, v => importer.textureType = v);
            Set(ref changed, importer.textureShape, TextureImporterShape.Texture2D, v => importer.textureShape = v);
            Set(ref changed, importer.sRGBTexture, true, v => importer.sRGBTexture = v);
            Set(ref changed, importer.mipmapEnabled, true, v => importer.mipmapEnabled = v);
            Set(ref changed, importer.wrapMode, TextureWrapMode.Repeat, v => importer.wrapMode = v);
            Set(ref changed, importer.filterMode, FilterMode.Trilinear, v => importer.filterMode = v);
            Set(ref changed, importer.anisoLevel, 8, v => importer.anisoLevel = v);
            ApplyStorage(importer, ref changed, 2048);
        }

        private static void ApplyMask(TextureImporter importer, ref bool changed)
        {
            Set(ref changed, importer.textureType, TextureImporterType.SingleChannel, v => importer.textureType = v);
            Set(ref changed, importer.textureShape, TextureImporterShape.Texture2D, v => importer.textureShape = v);
            Set(ref changed, importer.sRGBTexture, false, v => importer.sRGBTexture = v);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.singleChannelComponent != TextureImporterSingleChannelComponent.Red)
            {
                settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
                importer.SetTextureSettings(settings);
                changed = true;
            }

            Set(ref changed, importer.mipmapEnabled, true, v => importer.mipmapEnabled = v);
            Set(ref changed, importer.wrapMode, TextureWrapMode.Repeat, v => importer.wrapMode = v);
            Set(ref changed, importer.filterMode, FilterMode.Trilinear, v => importer.filterMode = v);
            Set(ref changed, importer.anisoLevel, 4, v => importer.anisoLevel = v);
            ApplyStorage(importer, ref changed, 2048);
        }

        private static void ApplyFx(TextureImporter importer, ref bool changed)
        {
            Set(ref changed, importer.textureType, TextureImporterType.Default, v => importer.textureType = v);
            Set(ref changed, importer.textureShape, TextureImporterShape.Texture2D, v => importer.textureShape = v);
            Set(ref changed, importer.sRGBTexture, true, v => importer.sRGBTexture = v);
            Set(ref changed, importer.alphaSource, TextureImporterAlphaSource.FromInput, v => importer.alphaSource = v);
            Set(ref changed, importer.alphaIsTransparency, true, v => importer.alphaIsTransparency = v);
            Set(ref changed, importer.mipmapEnabled, true, v => importer.mipmapEnabled = v);
            Set(ref changed, importer.wrapMode, TextureWrapMode.Clamp, v => importer.wrapMode = v);
            Set(ref changed, importer.filterMode, FilterMode.Trilinear, v => importer.filterMode = v);
            ApplyStorage(importer, ref changed, 1024);
        }

        private static void ApplyDecal(TextureImporter importer, ref bool changed)
        {
            Set(ref changed, importer.textureType, TextureImporterType.Default, v => importer.textureType = v);
            Set(ref changed, importer.textureShape, TextureImporterShape.Texture2D, v => importer.textureShape = v);
            Set(ref changed, importer.sRGBTexture, true, v => importer.sRGBTexture = v);
            Set(ref changed, importer.alphaSource, TextureImporterAlphaSource.FromInput, v => importer.alphaSource = v);
            Set(ref changed, importer.alphaIsTransparency, true, v => importer.alphaIsTransparency = v);
            Set(ref changed, importer.mipmapEnabled, true, v => importer.mipmapEnabled = v);
            Set(ref changed, importer.mipmapFilter, TextureImporterMipFilter.KaiserFilter, v => importer.mipmapFilter = v);
            Set(ref changed, importer.mipMapsPreserveCoverage, true, v => importer.mipMapsPreserveCoverage = v);
            Set(ref changed, importer.alphaTestReferenceValue, DecalCutoff, v => importer.alphaTestReferenceValue = v);
            Set(ref changed, importer.npotScale, TextureImporterNPOTScale.None, v => importer.npotScale = v);
            Set(ref changed, importer.wrapMode, TextureWrapMode.Clamp, v => importer.wrapMode = v);
            Set(ref changed, importer.filterMode, FilterMode.Trilinear, v => importer.filterMode = v);
            Set(ref changed, importer.anisoLevel, 4, v => importer.anisoLevel = v);
            ApplyStorage(importer, ref changed, DecalMaxSize);
        }

        private static void ApplyStorage(TextureImporter importer, ref bool changed, int maxSize)
        {
            Set(ref changed, importer.maxTextureSize, maxSize, v => importer.maxTextureSize = v);
            Set(ref changed, importer.textureCompression, TextureImporterCompression.CompressedHQ, v => importer.textureCompression = v);
            Set(ref changed, importer.crunchedCompression, false, v => importer.crunchedCompression = v);
        }

        private static void Set<T>(ref bool changed, T current, T desired, Action<T> assign)
        {
            if (EqualityComparer<T>.Default.Equals(current, desired))
            {
                return;
            }

            assign(desired);
            changed = true;
        }
    }
}
