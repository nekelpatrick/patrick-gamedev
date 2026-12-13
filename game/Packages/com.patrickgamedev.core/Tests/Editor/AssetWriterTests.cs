using System;
using System.IO;
using NUnit.Framework;
using PatrickGamedev.Core.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Tests
{
    public class AssetWriterTests
    {
        private const string DemoPrefix = "DemoSetup: ";
        private const string Root = TempAssetFolder.Root;

        [SetUp]
        public void SetUp()
        {
            TempAssetFolder.Recreate();
            SetupLog.Reset(DemoPrefix);
        }

        [TearDown]
        public void TearDown()
        {
            TempAssetFolder.Delete();
        }

        [Test]
        public void EnsureFolder_NestedMissingPath_CreatesEachLevelOnce()
        {
            LogAssert.Expect(LogType.Log, DemoPrefix + "created folder " + Root + "/A");
            LogAssert.Expect(LogType.Log, DemoPrefix + "created folder " + Root + "/A/B");
            LogAssert.Expect(LogType.Log, DemoPrefix + "created folder " + Root + "/A/B/C");
            Assert.IsTrue(AssetWriter.EnsureFolder(Root + "/A/B/C"));
            Assert.IsFalse(AssetWriter.EnsureFolder(Root + "/A/B/C"));
            Assert.AreEqual(3, SetupLog.Changes);
            Assert.IsTrue(AssetDatabase.IsValidFolder(Root + "/A/B/C"));
        }

        [Test]
        public void EnsureFolder_AFileHasTheName_ThrowsAndMakesNoNumberedFolder()
        {
            File.WriteAllText(Path.GetFullPath(Root + "/Clash"), "x");
            AssetDatabase.ImportAsset(Root + "/Clash", ImportAssetOptions.ForceSynchronousImport);
            Assert.Throws<InvalidOperationException>(() => AssetWriter.EnsureFolder(Root + "/Clash"));
            Assert.IsFalse(AssetDatabase.IsValidFolder(Root + "/Clash 1"));
            Assert.IsFalse(Directory.Exists(Path.GetFullPath(Root + "/Clash 1")));
            Assert.AreEqual(0, SetupLog.Changes);
        }

        [Test]
        public void EnsureFolder_BackslashesAndTrailingSlash_CreatesNormalizedFolder()
        {
            Assert.IsTrue(AssetWriter.EnsureFolder(Root.Replace('/', '\\') + "\\Sub\\"));
            Assert.IsTrue(AssetDatabase.IsValidFolder(Root + "/Sub"));
            Assert.AreEqual(1, SetupLog.Changes);
        }

        [TestCase("")]
        [TestCase("Library/Generated")]
        [TestCase("AssetsExtra/Generated")]
        [TestCase("Assets/../ProjectSettings")]
        [TestCase("C:/Temp/Generated")]
        [TestCase("Packages")]
        public void EnsureFolder_PathOutsideAssetsAndPackages_Throws(string path)
        {
            Assert.Throws<ArgumentException>(() => AssetWriter.EnsureFolder(path));
        }

        [Test]
        public void WriteBytesIfChanged_NewBytes_WritesAndImports()
        {
            var path = Root + "/Gen/swatch.png";
            var bytes = Png(2);
            LogAssert.Expect(LogType.Log, DemoPrefix + "created folder " + Root + "/Gen");
            LogAssert.Expect(LogType.Log, DemoPrefix + "created " + path);
            Assert.IsTrue(AssetWriter.WriteBytesIfChanged(path, bytes));
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(AssetWriter.DiskPath(path)));
            Assert.IsInstanceOf<TextureImporter>(AssetImporter.GetAtPath(path));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        }

        [Test]
        public void WriteBytesIfChanged_SameBytes_ReturnsFalseAndKeepsFile()
        {
            var path = Root + "/swatch.png";
            var bytes = Png(2);
            AssetWriter.WriteBytesIfChanged(path, bytes);
            var disk = AssetWriter.DiskPath(path);
            var stamp = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(disk, stamp);
            SetupLog.Reset(DemoPrefix);
            Assert.IsFalse(AssetWriter.WriteBytesIfChanged(path, (byte[])bytes.Clone()));
            Assert.AreEqual(stamp, File.GetLastWriteTimeUtc(disk));
            Assert.AreEqual(0, SetupLog.Changes);
        }

        [Test]
        public void WriteBytesIfChanged_ChangedBytes_ReimportsNewContent()
        {
            var path = Root + "/swatch.png";
            AssetWriter.WriteBytesIfChanged(path, Png(2));
            LogAssert.Expect(LogType.Log, DemoPrefix + "updated " + path);
            Assert.IsTrue(AssetWriter.WriteBytesIfChanged(path, Png(4)));
            Assert.AreEqual(4, AssetDatabase.LoadAssetAtPath<Texture2D>(path).width);
        }

        [Test]
        public void EnsureMaterial_SecondRunSameConfig_ReportsUnchanged()
        {
            var path = Root + "/Swatch.mat";
            var shader = FindShader("Sprites/Default");
            AssetWriter.EnsureMaterial(path, shader, PaintRed);
            SetupLog.Reset(DemoPrefix);
            LogAssert.Expect(LogType.Log, DemoPrefix + "material " + path + " unchanged");
            var material = AssetWriter.EnsureMaterial(path, shader, PaintRed);
            Assert.AreEqual(0, SetupLog.Changes);
            Assert.AreEqual(Color.red, material.GetColor("_Color"));
        }

        [Test]
        public void EnsureMaterial_ShaderDiffers_SwapsShaderAndReportsChanged()
        {
            var path = Root + "/Swatch.mat";
            var first = FindShader("Sprites/Default");
            var second = FindShader("UI/Default");
            AssetWriter.EnsureMaterial(path, first, null);
            SetupLog.Reset(DemoPrefix);
            var material = AssetWriter.EnsureMaterial(path, second, null);
            Assert.AreSame(second, material.shader);
            Assert.AreEqual(1, SetupLog.Changes);
        }

        [TestCase("/swatch.png.meta")]
        [TestCase("/Gen/swatch.png.META")]
        public void WriteBytesIfChanged_MetaPath_ThrowsBeforeWriting(string name)
        {
            var path = Root + name;
            Assert.Throws<ArgumentException>(() => AssetWriter.WriteBytesIfChanged(path, new byte[] { 1, 2, 3 }));
            Assert.IsFalse(File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, path)));
            Assert.AreEqual(0, SetupLog.Changes);
        }

        [Test]
        public void EnsureMaterial_PathHoldsAnotherFile_ThrowsAndKeepsIt()
        {
            var path = Root + "/Swatch.mat";
            var disk = AssetWriter.DiskPath(path);
            var bytes = new byte[] { 7, 7, 7 };
            File.WriteAllBytes(disk, bytes);
            try
            {
                Assert.Throws<InvalidOperationException>(() => AssetWriter.EnsureMaterial(path, FindShader("Sprites/Default"), null));
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(disk));
            }
            finally
            {
                File.Delete(disk);
            }
        }

        [Test]
        public void EnsureMaterial_PathWithoutMatExtension_Throws()
        {
            var shader = FindShader("Sprites/Default");
            Assert.Throws<ArgumentException>(() => AssetWriter.EnsureMaterial(Root + "/Swatch.asset", shader, null));
        }

        [Test]
        public void ResetToShaderDefaults_ChangedFloat_RestoresShaderDefault()
        {
            var shader = FindShader("UI/Default");
            var index = FirstFloatProperty(shader);
            var name = shader.GetPropertyName(index);
            var expected = shader.GetPropertyDefaultFloatValue(index);
            var material = new Material(shader);
            try
            {
                material.SetFloat(name, expected + 3f);
                AssetWriter.ResetToShaderDefaults(material);
                Assert.AreEqual(expected, material.GetFloat(name));
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void FindAssetIn_NameOnlyInSubfolder_ReturnsNull()
        {
            AssetWriter.WriteBytesIfChanged(Root + "/Sub/tile.png", Png(2));
            Assert.IsNotNull(AssetWriter.FindAssetIn<Texture2D>(Root + "/Sub", "tile"));
            Assert.IsNull(AssetWriter.FindAssetIn<Texture2D>(Root, "tile"));
        }

        [Test]
        public void FindAssetIn_LongerNameInSameFolder_ReturnsExactName()
        {
            AssetWriter.WriteBytesIfChanged(Root + "/tile_height.png", Png(2));
            AssetWriter.WriteBytesIfChanged(Root + "/tile.png", Png(4));
            var found = AssetWriter.FindAssetIn<Texture2D>(Root, "tile");
            Assert.AreEqual(Root + "/tile.png", AssetDatabase.GetAssetPath(found));
        }

        [TestCase("/swatch.png.meta.")]
        [TestCase("/swatch.png.meta ")]
        [TestCase("/swatch.png:meta")]
        [TestCase("/Gen./swatch.png")]
        [TestCase("/NUL.png")]
        [TestCase("/com1.txt")]
        [TestCase("/swatch.tmp")]
        [TestCase("/swatch.png~")]
        [TestCase("/.swatch.png")]
        [TestCase("/Gen~/swatch.png")]
        [TestCase("/cvs/swatch.png")]
        public void WriteBytesIfChanged_NameWindowsRewritesOrUnityIgnores_ThrowsBeforeWriting(string name)
        {
            var path = Root + name;
            Assert.Throws<ArgumentException>(() => AssetWriter.WriteBytesIfChanged(path, new byte[] { 1, 2, 3 }));
            Assert.AreEqual(0, SetupLog.Changes);
        }

        private static void PaintRed(Material material)
        {
            material.SetColor("_Color", Color.red);
        }

        private static Shader FindShader(string name)
        {
            var shader = Shader.Find(name);
            Assert.IsNotNull(shader, name + " not found");
            return shader;
        }

        private static int FirstFloatProperty(Shader shader)
        {
            var count = shader.GetPropertyCount();
            for (var i = 0; i < count; i++)
            {
                var type = shader.GetPropertyType(i);
                if (type == ShaderPropertyType.Float || type == ShaderPropertyType.Range)
                {
                    return i;
                }
            }
            Assert.Fail(shader.name + " has no float property");
            return -1;
        }

        private static byte[] Png(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[size * size];
                for (var i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color32(200, 120, 40, 255);
                }
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                return texture.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
