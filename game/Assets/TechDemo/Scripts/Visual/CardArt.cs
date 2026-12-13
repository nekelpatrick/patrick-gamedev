using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public static class CardArt
    {
        private const int ReadbackWidth = 512;
        private const int ClipReadbackWidth = 1024;
        private const int GridLimit = 128;
        private const int BlobSize = 64;
        private const int CharWidth = 192;
        private const int BurnMapWidth = 48;
        private const float CharNoise = 6f;
        private const float CropMargin = 0.015f;

        public static bool Analyze(Texture2D texture, CardKindAssets assets)
        {
            assets.Analyzed = false;
            if (!CanRead(texture))
            {
                return false;
            }
            int width = Mathf.Clamp(texture.width / 2, 16, ReadbackWidth);
            int height = Mathf.Clamp(Mathf.RoundToInt(width * (float)texture.height / texture.width), 16, ReadbackWidth * 2);
            var readback = ReadBack(texture, width, height);
            try
            {
                Measure(readback.GetPixelData<Color32>(0), width, height, assets);
            }
            finally
            {
                Release(readback);
            }
            return assets.Analyzed;
        }

        public static bool MeasureClip(CardClip clip, bool withEmber, out float minU, out float maxU, out float maxV, out float[] ember, out int emberWidth, out int emberHeight)
        {
            minU = 0f;
            maxU = 1f;
            maxV = 1f;
            ember = null;
            emberWidth = 0;
            emberHeight = 0;
            var atlas = clip != null ? clip.Atlas : null;
            if (!CanRead(atlas))
            {
                return false;
            }
            int width = Mathf.Min(atlas.width, ClipReadbackWidth);
            int height = Mathf.Max(1, Mathf.RoundToInt(width * (float)atlas.height / atlas.width));
            var readback = ReadBack(atlas, width, height);
            try
            {
                var pixels = readback.GetPixelData<Color32>(0);
                Span(pixels, width, height, clip, out minU, out maxU, out maxV);
                if (withEmber && maxU > minU)
                {
                    ember = EmberMap(pixels, width, height, out emberWidth, out emberHeight, out _);
                }
            }
            finally
            {
                Release(readback);
            }
            return true;
        }

        public static Texture2D MaskTexture(string textureName, float[] values, int width, int height, float floor)
        {
            return MaskTexture(textureName, values, width, height, floor, 0f);
        }

        public static Texture2D MaskTexture(string textureName, float[] values, int width, int height, float floor, float cut)
        {
            return MaskTexture(textureName, values, width, height, floor, cut, true);
        }

        public static Texture2D MaskTexture(string textureName, float[] values, int width, int height, float floor, float cut, bool mips)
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
            return Upload(textureName, pixels, width, height, mips);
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

        public static Texture2D CharTexture(Texture2D texture, int seed, out CardBurnMap map)
        {
            map = null;
            if (!CanRead(texture))
            {
                return null;
            }
            int width = Mathf.Min(CharWidth, texture.width);
            int height = Mathf.Clamp(Mathf.RoundToInt(width * (float)texture.height / texture.width), 16, CharWidth * 3);
            var readback = ReadBack(texture, width, height);
            try
            {
                var pixels = readback.GetPixelData<Color32>(0);
                int count = width * height;
                var solid = new bool[count];
                var keys = new float[count];
                for (int i = 0; i < count; i++)
                {
                    solid[i] = pixels[i].a >= CardBurn.SourceCutoff * 255f;
                }
                CardBurn.Keys(solid, width, height, CharNoise, seed, keys);
                var output = new Color32[count];
                for (int i = 0; i < count; i++)
                {
                    var source = pixels[i];
                    float alpha = solid[i] ? CardBurn.Alpha(1f, keys[i]) : 0f;
                    output[i] = new Color32(source.r, source.g, source.b, (byte)Mathf.RoundToInt(alpha * 255f));
                }
                map = BurnMap(solid, keys, width, height);
                var result = new Texture2D(width, height, TextureFormat.RGBA32, true, false);
                result.name = "Card Char " + texture.name;
                result.wrapMode = TextureWrapMode.Clamp;
                result.filterMode = FilterMode.Bilinear;
                result.SetPixels32(output);
                result.Apply(true, true);
                return result;
            }
            finally
            {
                Release(readback);
            }
        }

        public static Texture2D AshTexture()
        {
            var pixels = new Color32[BlobSize * BlobSize];
            for (int y = 0; y < BlobSize; y++)
            {
                float v = (y + 0.5f) / BlobSize;
                float dy = v * 2f - 1f;
                for (int x = 0; x < BlobSize; x++)
                {
                    float u = (x + 0.5f) / BlobSize;
                    float dx = u * 2f - 1f;
                    float radius = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.25f);
                    float shape = CardBurn.Fbm(u * 4f, v * 4f, 71);
                    float grain = CardBurn.Fbm(u * 14f, v * 14f, 73);
                    float body = 1f - Smooth(0.15f, 0.95f, radius + (shape - 0.5f) * 0.55f);
                    float alpha = body * (0.55f + 0.45f * grain);
                    byte shade = (byte)Mathf.RoundToInt(Mathf.Lerp(0.7f, 1f, grain) * 255f);
                    pixels[y * BlobSize + x] = new Color32(shade, shade, shade, (byte)(Mathf.Clamp01(alpha) * 255f));
                }
            }
            return Upload("Card Ash", pixels, BlobSize, BlobSize);
        }

        private static CardBurnMap BurnMap(bool[] solid, float[] keys, int width, int height)
        {
            int step = Mathf.Max(1, width / BurnMapWidth);
            int mapWidth = Mathf.Max(1, width / step);
            int mapHeight = Mathf.Max(1, height / step);
            var mapSolid = new bool[mapWidth * mapHeight];
            var mapKeys = new float[mapWidth * mapHeight];
            for (int y = 0; y < mapHeight; y++)
            {
                int sy = Mathf.Min(height - 1, y * step + step / 2);
                for (int x = 0; x < mapWidth; x++)
                {
                    int sx = Mathf.Min(width - 1, x * step + step / 2);
                    int source = sy * width + sx;
                    mapSolid[y * mapWidth + x] = solid[source];
                    mapKeys[y * mapWidth + x] = keys[source];
                }
            }
            return new CardBurnMap(mapKeys, mapSolid, mapWidth, mapHeight);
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

        private static bool CanRead(Texture2D texture)
        {
            return texture != null && texture.width >= 8 && texture.height >= 8 && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
        }

        private static Texture2D ReadBack(Texture2D texture, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            var readback = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            try
            {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                return readback;
            }
            catch
            {
                Release(readback);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void Span(NativeArray<Color32> pixels, int width, int height, CardClip clip, out float minU, out float maxU, out float maxV)
        {
            int cols = clip.Cols;
            int rows = clip.Rows;
            float cellWidth = (float)width / cols;
            float cellHeight = (float)height / rows;
            float low = 1f;
            float high = 0f;
            float top = 0f;
            for (int y = 0; y < height; y++)
            {
                int band = Mathf.Min(rows - 1, (int)(y / cellHeight));
                int row = rows - 1 - band;
                float rise = (y + 1 - band * cellHeight) / cellHeight;
                int start = y * width;
                for (int x = 0; x < width; x++)
                {
                    if (pixels[start + x].a <= 127)
                    {
                        continue;
                    }
                    int col = Mathf.Min(cols - 1, (int)(x / cellWidth));
                    if (row * cols + col >= clip.Frames)
                    {
                        continue;
                    }
                    float left = (x - col * cellWidth) / cellWidth;
                    if (left < low)
                    {
                        low = left;
                    }
                    float right = (x + 1 - col * cellWidth) / cellWidth;
                    if (right > high)
                    {
                        high = right;
                    }
                    if (rise > top)
                    {
                        top = rise;
                    }
                }
            }
            if (high <= low)
            {
                minU = 1f;
                maxU = 0f;
                maxV = 0f;
                return;
            }
            minU = Mathf.Max(0f, low - CropMargin);
            maxU = Mathf.Min(1f, high + CropMargin);
            maxV = Mathf.Min(1f, top + CropMargin);
        }

        private static Texture2D Upload(string textureName, Color32[] pixels, int width, int height)
        {
            return Upload(textureName, pixels, width, height, true);
        }

        private static Texture2D Upload(string textureName, Color32[] pixels, int width, int height, bool mips)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, mips, true);
            texture.name = textureName;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(pixels);
            texture.Apply(mips, true);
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
            assets.MinU = Mathf.Max(0f, minX * invWidth - CropMargin);
            assets.MaxU = Mathf.Min(1f, (maxX + 1) * invWidth + CropMargin);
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
            assets.Ember = EmberMap(pixels, width, height, out int maskWidth, out int maskHeight, out float total);
            assets.EmberWidth = maskWidth;
            assets.EmberHeight = maskHeight;
            assets.EmberCoverage = total / Mathf.Max(1f, opaque * 0.25f);
        }

        private static float[] EmberMap(NativeArray<Color32> pixels, int width, int height, out int maskWidth, out int maskHeight, out float total)
        {
            maskWidth = Mathf.Max(1, width / 2);
            maskHeight = Mathf.Max(1, height / 2);
            var ember = new float[maskWidth * maskHeight];
            total = 0f;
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
            return ember;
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
