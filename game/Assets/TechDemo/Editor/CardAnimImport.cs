using System;
using System.IO;
using PatrickGamedev.Core.Animation;
using UnityEditor;
using UnityEngine;

namespace TechDemo.Editor
{
    public sealed class CardAnimImport : AssetPostprocessor
    {
        public const string Folder = "Assets/TechDemo/Resources/" + DemoPaths.Anim;
        public const int MaxSize = 4096;
        public const float GutterTexels = 1f;
        private const uint ImportVersion = 4;

        public override uint GetVersion()
        {
            return ImportVersion;
        }

        public static bool Handles(string path)
        {
            return path != null
                && path.StartsWith(Folder, StringComparison.Ordinal)
                && path.IndexOf('/', Folder.Length) < 0
                && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
        }

        public static void Apply(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipmapFilter = TextureImporterMipFilter.BoxFilter;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = TechDemoTextureImport.AlphaCutoff;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = MaxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = false;
        }

        private void OnPreprocessTexture()
        {
            if (!Handles(assetPath))
            {
                return;
            }
            var importer = assetImporter as TextureImporter;
            if (importer != null)
            {
                Apply(importer);
            }
        }

        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!Handles(assetPath))
            {
                return;
            }
            var jsonPath = Path.ChangeExtension(assetPath, ".json");
            context.DependsOnSourceAsset(jsonPath);
            if (!File.Exists(jsonPath) || !AtlasClip.TryParse(File.ReadAllText(jsonPath), out var clip))
            {
                Debug.LogWarning("CardAnimImport: no clip grid beside " + assetPath + ", its mips keep cell bleed");
                return;
            }
            for (var level = 1; level < texture.mipmapCount; level++)
            {
                var width = Mathf.Max(1, texture.width >> level);
                var height = Mathf.Max(1, texture.height >> level);
                var pixels = texture.GetPixels32(level);
                CellGutter.Clear(pixels, width, height, clip.Cols, clip.Rows, GutterTexels);
                texture.SetPixels32(pixels, level);
            }
        }
    }
}
