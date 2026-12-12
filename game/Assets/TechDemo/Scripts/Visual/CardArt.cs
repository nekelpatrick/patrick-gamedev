using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public static class CardArt
    {
        private const int ReadbackWidth = 512;
        private const int GridLimit = 128;
        private const int BlobSize = 64;

        public static bool Analyze(Texture2D texture, CardKindAssets assets)
        {
            assets.Analyzed = false;
            if (texture == null || texture.width < 8 || texture.height < 8 || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return false;
            }
            int width = Mathf.Clamp(texture.width / 2, 16, ReadbackWidth);
            int height = Mathf.Clamp(Mathf.RoundToInt(width * (float)texture.height / texture.width), 16, ReadbackWidth * 2);
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Texture2D readback = null;
            try
            {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                readback = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
                readback.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                Measure(readback.GetPixelData<Color32>(0), width, height, assets);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (readback != null)
                {
                    Release(readback);
                }
            }
            return assets.Analyzed;
        }

        public static Texture2D MaskTexture(string textureName, float[] values, int width, int height, float floor)
        {
            return MaskTexture(textureName, values, width, height, floor, 0f);
        }

        public static Texture2D MaskTexture(string textureName, float[] values, int width, int height, float floor, float cut)
        {
            var pixels = new Color32[width * height];
            float top = Mathf.Min(1f, cut + 0.35f);
            for (int i = 0; i < pixels.Length; i++)
            {
                float raw = values[i];
                if (cut > 0f)
                {
                    raw = Smooth(cut, top, raw);
                }
                byte value = (byte)(Mathf.Clamp01(Mathf.Max(raw, floor)) * 255f);
                pixels[i] = new Color32(value, value, value, 255);
            }
            return Upload(textureName, pixels, width, height);
        }

        public static Texture2D CrackTexture(string textureName, Vector2[] seeds, float aspect, float[] ember, int emberWidth, int emberHeight, int width, int height, float floor)
        {
            var pixels = new Color32[width * height];
            int seedCount = seeds.Length;
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    var point = new Vector2(u * aspect, v);
                    int first = 0;
                    int second = -1;
                    float firstDistance = float.MaxValue;
                    float secondDistance = float.MaxValue;
                    for (int s = 0; s < seedCount; s++)
                    {
                        float distance = (seeds[s] - point).sqrMagnitude;
                        if (distance < firstDistance)
                        {
                            second = first;
                            secondDistance = firstDistance;
                            first = s;
                            firstDistance = distance;
                        }
                        else if (distance < secondDistance)
                        {
                            second = s;
                            secondDistance = distance;
                        }
                    }
                    float glow = 0f;
                    if (second >= 0 && second != first)
                    {
                        float gap = Mathf.Max(0.0001f, Vector2.Distance(seeds[first], seeds[second]));
                        float edge = (secondDistance - firstDistance) / (2f * gap);
                        glow = Mathf.Max(1f - Smooth(0f, 0.02f, edge), 0.4f * (1f - Smooth(0f, 0.07f, edge)));
                    }
                    float painted = 0f;
                    if (ember != null && emberWidth > 0 && emberHeight > 0)
                    {
                        int ex = Mathf.Min(emberWidth - 1, (int)(u * emberWidth));
                        int ey = Mathf.Min(emberHeight - 1, (int)(v * emberHeight));
                        painted = ember[ey * emberWidth + ex] * 0.7f;
                    }
                    byte value = (byte)(Mathf.Clamp01(Mathf.Max(Mathf.Max(glow, painted), floor)) * 255f);
                    pixels[y * width + x] = new Color32(value, value, value, 255);
                }
            }
            return Upload(textureName, pixels, width, height);
        }

        public static Texture2D BlobTexture()
        {
            var pixels = new Color32[BlobSize * BlobSize];
            for (int y = 0; y < BlobSize; y++)
            {
                float dy = (y + 0.5f) / BlobSize * 2f - 1f;
                for (int x = 0; x < BlobSize; x++)
                {
                    float dx = (x + 0.5f) / BlobSize * 2f - 1f;
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = 1f - Smooth(0.12f, 1f, radius);
                    pixels[y * BlobSize + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));
                }
            }
            return Upload("Card Blob", pixels, BlobSize, BlobSize);
        }

        public static void Release(Object asset)
        {
            if (asset == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Object.Destroy(asset);
            }
            else
            {
                Object.DestroyImmediate(asset);
            }
        }

        public static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        private static Texture2D Upload(string textureName, Color32[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, true);
            texture.name = textureName;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static void Measure(NativeArray<Color32> pixels, int width, int height, CardKindAssets assets)
        {
            int minX = width;
            int maxX = -1;
            int opaque = 0;
            int feetRows = Mathf.Max(1, Mathf.RoundToInt(height * 0.06f));
            int feetMin = width;
            int feetMax = -1;
            long feetSum = 0;
            int feetCount = 0;
            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    if (pixels[row + x].a <= 127)
                    {
                        continue;
                    }
                    opaque++;
                    if (x < minX)
                    {
                        minX = x;
                    }
                    if (x > maxX)
                    {
                        maxX = x;
                    }
                    if (y < feetRows)
                    {
                        feetSum += x;
                        feetCount++;
                        if (x < feetMin)
                        {
                            feetMin = x;
                        }
                        if (x > feetMax)
                        {
                            feetMax = x;
                        }
                    }
                }
            }
            if (opaque < 64 || maxX <= minX)
            {
                return;
            }
            float invWidth = 1f / width;
            assets.MinU = Mathf.Max(0f, minX * invWidth - 0.015f);
            assets.MaxU = Mathf.Min(1f, (maxX + 1) * invWidth + 0.015f);
            if (feetCount > 0)
            {
                float mean = (float)feetSum / feetCount + 0.5f;
                float middle = (feetMin + feetMax + 1) * 0.5f;
                assets.PivotU = (mean + middle) * 0.5f * invWidth;
                assets.FeetMinU = feetMin * invWidth;
                assets.FeetMaxU = (feetMax + 1) * invWidth;
            }
            else
            {
                assets.PivotU = (minX + maxX + 1) * 0.5f * invWidth;
                assets.FeetMinU = Mathf.Max(assets.MinU, assets.PivotU - 0.12f);
                assets.FeetMaxU = Mathf.Min(assets.MaxU, assets.PivotU + 0.12f);
            }
            assets.PivotU = Mathf.Clamp(assets.PivotU, assets.MinU + 0.01f, assets.MaxU - 0.01f);
            BuildGrid(pixels, width, height, assets);
            BuildEmber(pixels, width, height, assets, opaque);
            assets.Analyzed = true;
        }

        private static void BuildGrid(NativeArray<Color32> pixels, int width, int height, CardKindAssets assets)
        {
            int gridWidth = Mathf.Min(GridLimit, width);
            int gridHeight = Mathf.Max(1, Mathf.RoundToInt(gridWidth * (float)height / width));
            var grid = new bool[gridWidth * gridHeight];
            for (int gy = 0; gy < gridHeight; gy++)
            {
                int py = Mathf.Min(height - 1, (int)((gy + 0.5f) * height / gridHeight));
                for (int gx = 0; gx < gridWidth; gx++)
                {
                    int px = Mathf.Min(width - 1, (int)((gx + 0.5f) * width / gridWidth));
                    grid[gy * gridWidth + gx] = pixels[py * width + px].a > 127;
                }
            }
            assets.Opaque = grid;
            assets.GridWidth = gridWidth;
            assets.GridHeight = gridHeight;
        }

        private static void BuildEmber(NativeArray<Color32> pixels, int width, int height, CardKindAssets assets, int opaque)
        {
            int maskWidth = Mathf.Max(1, width / 2);
            int maskHeight = Mathf.Max(1, height / 2);
            var ember = new float[maskWidth * maskHeight];
            float total = 0f;
            for (int my = 0; my < maskHeight; my++)
            {
                for (int mx = 0; mx < maskWidth; mx++)
                {
                    float best = 0f;
                    for (int oy = 0; oy < 2; oy++)
                    {
                        int py = Mathf.Min(height - 1, my * 2 + oy);
                        for (int ox = 0; ox < 2; ox++)
                        {
                            int px = Mathf.Min(width - 1, mx * 2 + ox);
                            float value = EmberValue(pixels[py * width + px]);
                            if (value > best)
                            {
                                best = value;
                            }
                        }
                    }
                    ember[my * maskWidth + mx] = best;
                    total += best;
                }
            }
            assets.Ember = ember;
            assets.EmberWidth = maskWidth;
            assets.EmberHeight = maskHeight;
            assets.EmberCoverage = total / Mathf.Max(1f, opaque * 0.25f);
        }

        private static float EmberValue(Color32 color)
        {
            if (color.a < 100)
            {
                return 0f;
            }
            int r = color.r;
            int g = color.g;
            int b = color.b;
            if (r < g || r < b || r < 140)
            {
                return 0f;
            }
            int low = g < b ? g : b;
            int range = r - low;
            if (range <= 0)
            {
                return 0f;
            }
            float saturation = range / (float)r;
            if (saturation < 0.5f)
            {
                return 0f;
            }
            float hue = 60f * (g - b) / range;
            if (hue < 0f)
            {
                return 0f;
            }
            float hueWeight = Smooth(2f, 10f, hue) * (1f - Smooth(48f, 60f, hue));
            return Smooth(0.55f, 0.85f, r / 255f) * Smooth(0.5f, 0.8f, saturation) * hueWeight;
        }
    }
}
