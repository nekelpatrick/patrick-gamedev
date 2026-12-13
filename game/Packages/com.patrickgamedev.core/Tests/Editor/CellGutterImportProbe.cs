using System;
using PatrickGamedev.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public sealed class CellGutterImportProbe : AssetPostprocessor
    {
        public const string Folder = "Assets/CoreCellGutterImportProbe";
        public const string GutterName = "gutter";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder + "/", StringComparison.Ordinal))
            {
                return;
            }
            var importer = assetImporter as TextureImporter;
            if (importer == null)
            {
                return;
            }
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipmapFilter = TextureImporterMipFilter.BoxFilter;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.5f;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = false;
        }

        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!assetPath.StartsWith(Folder + "/", StringComparison.Ordinal) || assetPath.IndexOf(GutterName, StringComparison.Ordinal) < 0)
            {
                return;
            }
            CellGutter.ClearMips(texture, 4, 2, 1f);
        }
    }
}
