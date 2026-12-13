using System;
using UnityEditor;
using UnityEngine;

namespace TechDemo.Editor
{
    public sealed class CardAnimImport : AssetPostprocessor
    {
        public const string Folder = "Assets/TechDemo/Resources/" + DemoPaths.Anim;
        public const int MaxSize = 4096;
        private const uint ImportVersion = 3;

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
            importer.mipmapEnabled = false;
            importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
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
    }
}
