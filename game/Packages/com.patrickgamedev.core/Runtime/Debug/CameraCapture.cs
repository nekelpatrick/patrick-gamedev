using System;
using System.IO;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class CameraCapture
    {
        public static Texture2D Render(Camera camera, int width, int height, int passes = 1)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }
            if (width < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }
            if (height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            Texture2D image = null;
            try
            {
                camera.targetTexture = target;
                var count = Math.Max(1, passes);
                for (var i = 0; i < count; i++)
                {
                    camera.Render();
                }
                RenderTexture.active = target;
                image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                image.Apply(false);
                var done = image;
                image = null;
                return done;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                if (image != null)
                {
                    Release(image);
                }
            }
        }

        public static byte[] RenderPng(Camera camera, int width, int height, int passes = 1)
        {
            var image = Render(camera, width, height, passes);
            try
            {
                return image.EncodeToPNG();
            }
            finally
            {
                Release(image);
            }
        }

        public static string SavePng(Camera camera, int width, int height, string path, int passes = 1)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A capture needs a file path.", nameof(path));
            }
            var fullPath = Path.GetFullPath(path);
            var bytes = RenderPng(camera, width, height, passes);
            var folder = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }
            File.WriteAllBytes(fullPath, bytes);
            return fullPath;
        }

        private static void Release(UnityEngine.Object asset)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(asset);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }
    }
}
