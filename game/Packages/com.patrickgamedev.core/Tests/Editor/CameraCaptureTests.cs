using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Tests
{
    public class CameraCaptureTests
    {
        private GameObject _host;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("CameraCaptureTestCamera");
            _camera = _host.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.red;
            _camera.cullingMask = 0;
            _camera.orthographic = true;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void Render_SolidColorCamera_ReadsBackTheClearColorAtTheAskedSize()
        {
            RequireGraphics();
            var image = CameraCapture.Render(_camera, 8, 4);
            try
            {
                Assert.AreEqual(8, image.width);
                Assert.AreEqual(4, image.height);
                var pixel = image.GetPixel(4, 2);
                Assert.AreEqual(1f, pixel.r, 0.02f);
                Assert.AreEqual(0f, pixel.g, 0.02f);
                Assert.AreEqual(0f, pixel.b, 0.02f);
            }
            finally
            {
                Object.DestroyImmediate(image);
            }
        }

        [Test]
        public void Render_ZeroPasses_StillRendersOnce()
        {
            RequireGraphics();
            _camera.backgroundColor = Color.green;
            var image = CameraCapture.Render(_camera, 2, 2, 0);
            try
            {
                var pixel = image.GetPixel(1, 1);
                Assert.AreEqual(0f, pixel.r, 0.02f);
                Assert.AreEqual(1f, pixel.g, 0.02f);
            }
            finally
            {
                Object.DestroyImmediate(image);
            }
        }

        [Test]
        public void Render_CameraTargetAndActiveTexture_AreRestored()
        {
            RequireGraphics();
            var ownTarget = new RenderTexture(4, 4, 24);
            var active = new RenderTexture(4, 4, 0);
            Texture2D image = null;
            try
            {
                _camera.targetTexture = ownTarget;
                RenderTexture.active = active;
                image = CameraCapture.Render(_camera, 4, 4);
                Assert.AreSame(ownTarget, _camera.targetTexture);
                Assert.AreSame(active, RenderTexture.active);
            }
            finally
            {
                RenderTexture.active = null;
                _camera.targetTexture = null;
                if (image != null)
                {
                    Object.DestroyImmediate(image);
                }
                Object.DestroyImmediate(ownTarget);
                Object.DestroyImmediate(active);
            }
        }

        [Test]
        public void Render_NullCamera_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CameraCapture.Render(null, 4, 4));
        }

        [Test]
        public void Render_ZeroOrNegativeSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraCapture.Render(_camera, 0, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraCapture.Render(_camera, -1, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraCapture.Render(_camera, 4, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraCapture.Render(_camera, 4, -1));
            Assert.IsNull(_camera.targetTexture);
        }

        [Test]
        public void RenderPng_SolidColorCamera_EncodesTheRenderAsPng()
        {
            RequireGraphics();
            var bytes = CameraCapture.RenderPng(_camera, 4, 2);
            Assert.Greater(bytes.Length, 8);
            Assert.AreEqual((byte)0x89, bytes[0]);
            Assert.AreEqual((byte)'P', bytes[1]);
            Assert.AreEqual((byte)'N', bytes[2]);
            Assert.AreEqual((byte)'G', bytes[3]);
            var decoded = new Texture2D(1, 1);
            try
            {
                Assert.IsTrue(decoded.LoadImage(bytes));
                Assert.AreEqual(4, decoded.width);
                Assert.AreEqual(2, decoded.height);
                var pixel = decoded.GetPixel(2, 1);
                Assert.AreEqual(1f, pixel.r, 0.02f);
                Assert.AreEqual(0f, pixel.g, 0.02f);
                Assert.AreEqual(0f, pixel.b, 0.02f);
            }
            finally
            {
                Object.DestroyImmediate(decoded);
            }
        }

        [Test]
        public void SavePng_MissingFolder_CreatesItAndWritesTheFile()
        {
            RequireGraphics();
            var folder = Path.Combine(Path.GetTempPath(), "cameracapture-" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(folder, "nested", "shot.png");
            try
            {
                var written = CameraCapture.SavePng(_camera, 4, 4, path);
                Assert.AreEqual(Path.GetFullPath(path), written);
                Assert.IsTrue(File.Exists(written));
                Assert.Greater(new FileInfo(written).Length, 8L);
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        [Test]
        public void SavePng_BlankPath_Throws()
        {
            Assert.Throws<ArgumentException>(() => CameraCapture.SavePng(_camera, 4, 4, " "));
            Assert.Throws<ArgumentException>(() => CameraCapture.SavePng(_camera, 4, 4, null));
        }

        private static void RequireGraphics()
        {
            Assume.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null), "needs a graphics device");
        }
    }
}
