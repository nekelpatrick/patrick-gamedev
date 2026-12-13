using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class CellGutterImportTests
    {
        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(CellGutterImportProbe.Folder);
        }

        [Test]
        public void ClearMips_InATexturePostprocessor_KeepsThePlainImportFormat()
        {
            var plain = Import("plain.png");
            var gutter = Import(CellGutterImportProbe.GutterName + ".png");
            Assert.AreEqual(plain.graphicsFormat, gutter.graphicsFormat, "clearing the mips changed the imported format");
            Assert.AreEqual(plain.mipmapCount, gutter.mipmapCount);
            Assert.Greater(gutter.mipmapCount, 1);
        }

        private static Texture2D Import(string name)
        {
            if (!AssetDatabase.IsValidFolder(CellGutterImportProbe.Folder))
            {
                AssetDatabase.CreateFolder("Assets", Path.GetFileName(CellGutterImportProbe.Folder));
            }
            var source = new Texture2D(320, 240, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[320 * 240];
                for (var i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color32(180, 120, 60, (byte)(i % 7 == 0 ? 0 : 255));
                }
                source.SetPixels32(pixels);
                var path = CellGutterImportProbe.Folder + "/" + name;
                File.WriteAllBytes(path, source.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.IsNotNull(texture, path + " did not import");
                return texture;
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }
    }
}
