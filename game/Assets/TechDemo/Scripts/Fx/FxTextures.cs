using UnityEngine;

namespace TechDemo
{
    public static class FxTextures
    {
        public const int Count = 11;
        private const float Tau = Mathf.PI * 2f;
        private const int FlakeCorners = 7;
        private const int SplatDrops = 6;

        public static string FileName(FxTexture id)
        {
            switch (id)
            {
                case FxTexture.Dot:
                    return "fx_dot";
                case FxTexture.Spark:
                    return "fx_spark";
                case FxTexture.Ember:
                    return "fx_ember";
                case FxTexture.Smoke:
                    return "fx_smoke";
                case FxTexture.Dust:
                    return "fx_dust";
                case FxTexture.Flake:
                    return "fx_flake";
                case FxTexture.Ring:
                    return "fx_ring";
                case FxTexture.Slash:
                    return "fx_slash";
                case FxTexture.Splat:
                    return "fx_splat";
                case FxTexture.Haze:
                    return "fx_haze";
                default:
                    return "fx_noise";
            }
        }

        public static bool Repeats(FxTexture id)
        {
            return id == FxTexture.Noise;
        }

        public static void Size(FxTexture id, out int width, out int height)
        {
            switch (id)
            {
                case FxTexture.Ring:
                    width = 256;
                    height = 256;
                    return;
                case FxTexture.Smoke:
                case FxTexture.Dust:
                case FxTexture.Noise:
                case FxTexture.Haze:
                    width = 128;
                    height = 128;
                    return;
                case FxTexture.Slash:
                    width = 256;
                    height = 64;
                    return;
                default:
                    width = 64;
                    height = 64;
                    return;
            }
        }

        public static Texture2D Create(FxTexture id, bool readable)
        {
            var pixels = Pixels(id, out var width, out var height);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
            texture.name = FileName(id);
            texture.wrapMode = Repeats(id) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.SetPixels32(pixels);
            texture.Apply(true, !readable);
            return texture;
        }

        public static Color32[] Pixels(FxTexture id, out int width, out int height)
        {
            Size(id, out width, out height);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var u = (x + 0.5f) / width;
                    var v = (y + 0.5f) / height;
                    pixels[y * width + x] = Sample(id, u, v);
                }
            }

            return pixels;
        }

        private static Color32 Sample(FxTexture id, float u, float v)
        {
            var px = u * 2f - 1f;
            var py = v * 2f - 1f;
            var r = Mathf.Sqrt(px * px + py * py);
            switch (id)
            {
                case FxTexture.Dot:
                    return Gray(1f, Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f));
                case FxTexture.Spark:
                    return Gray(1f, Mathf.Exp(-r * r * 16f) + 0.3f * Mathf.Pow(Mathf.Clamp01(1f - r), 3f));
                case FxTexture.Ember:
                    return Ember(u, v, r);
                case FxTexture.Smoke:
                    return Smoke(u, v, r);
                case FxTexture.Dust:
                    return Dust(u, v, r);
                case FxTexture.Flake:
                    return Flake(px, py);
                case FxTexture.Ring:
                    return Ring(px, py, r);
                case FxTexture.Slash:
                    return Slash(u, v);
                case FxTexture.Splat:
                    return Splat(px, py, r);
                case FxTexture.Haze:
                    return Haze(u, v, r);
                default:
                    return Gray(1f, (Fbm(u * 8f, v * 3f, 5, 8, 3, 61) - 0.3f) * 2.2f);
            }
        }

        private static Color32 Ember(float u, float v, float r)
        {
            var n = Fbm(u * 5f, v * 5f, 3, 0, 0, 11);
            var core = Mathf.Exp(-r * r * 9f);
            return Gray(1f, core * (0.75f + 0.5f * n) + 0.25f * Mathf.Pow(Mathf.Clamp01(1f - r), 4f));
        }

        private static Color32 Smoke(float u, float v, float r)
        {
            var n = Fbm(u * 4f, v * 4f, 5, 0, 0, 7);
            var detail = Fbm(u * 10f + 3.1f, v * 10f + 1.7f, 3, 0, 0, 13);
            var d = r + (n - 0.5f) * 0.6f;
            var body = 1f - Smooth(0.2f, 0.95f, d);
            var alpha = body * (0.65f + 0.35f * detail) * (1f - Smooth(0.75f, 1f, r));
            return Gray(0.72f + 0.28f * n, alpha);
        }

        private static Color32 Dust(float u, float v, float r)
        {
            var n = Fbm(u * 5f, v * 5f, 4, 0, 0, 21);
            var grain = Fbm(u * 18f, v * 18f, 2, 0, 0, 23);
            var d = r + (n - 0.5f) * 0.5f;
            var alpha = (1f - Smooth(0.1f, 0.9f, d)) * (0.55f + 0.45f * grain) * (1f - Smooth(0.75f, 1f, r));
            return Gray(0.82f + 0.18f * n, alpha);
        }

        private static Color32 Haze(float u, float v, float r)
        {
            var n = Fbm(u * 2.5f, v * 2.5f, 4, 0, 0, 91);
            var wisp = Fbm(u * 6f + 2.3f, v * 6f + 0.9f, 3, 0, 0, 97);
            var d = r + (n - 0.5f) * 0.4f;
            var body = Mathf.Pow(1f - Smooth(0f, 1f, d), 1.4f);
            var alpha = body * (0.62f + 0.38f * wisp) * (1f - Smooth(0.82f, 1f, r));
            return Gray(0.84f + 0.16f * n, alpha);
        }

        private static Color32 Flake(float px, float py)
        {
            var x = px * 1.05f;
            var y = py * 1.55f;
            var r = Mathf.Sqrt(x * x + y * y);
            var angle = Mathf.Atan2(y, x);
            if (angle < 0f)
            {
                angle += Tau;
            }

            var step = Tau / FlakeCorners;
            var index = Mathf.Min(FlakeCorners - 1, Mathf.FloorToInt(angle / step));
            var a0 = index * step;
            var a1 = a0 + step;
            var r0 = FlakeRadius(index);
            var r1 = FlakeRadius((index + 1) % FlakeCorners);
            var v0 = new Vector2(Mathf.Cos(a0) * r0, Mathf.Sin(a0) * r0);
            var v1 = new Vector2(Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1);
            var e = v1 - v0;
            var dx = Mathf.Cos(angle);
            var dy = Mathf.Sin(angle);
            var denominator = dx * e.y - dy * e.x;
            var edge = Mathf.Abs(denominator) > 1e-5f ? (v0.x * e.y - v0.y * e.x) / denominator : r0;
            var alpha = Mathf.Clamp01((edge - r) * 28f);
            var shade = x * 0.6f + y * 0.8f > 0.05f ? 1f : 0.68f;
            return Gray(shade * (0.88f + 0.12f * (1f - r)), alpha);
        }

        private static float FlakeRadius(int index)
        {
            return 0.58f + 0.37f * Hash(index, 3, 57);
        }

        private static Color32 Ring(float px, float py, float r)
        {
            var angle = Mathf.Atan2(py, px);
            var flicker = 0.6f + 0.4f * Fbm(Mathf.Cos(angle) * 3f + 5f, Mathf.Sin(angle) * 3f + 5f, 3, 0, 0, 31);
            var band = Mathf.Exp(-Square((r - 0.8f) / 0.07f));
            var inner = 0.16f * Smooth(0.35f, 0.8f, r) * (1f - Smooth(0.8f, 0.86f, r));
            var alpha = Mathf.Clamp01((band + inner) * flicker) * (1f - Smooth(0.94f, 1f, r));
            return Gray(1f, alpha);
        }

        private static Color32 Slash(float u, float v)
        {
            var along = Mathf.Pow(Smooth(0f, 0.82f, u), 1.4f) * (1f - Smooth(0.9f, 0.995f, u));
            var core = Mathf.Exp(-Square((v - 0.8f) / 0.075f));
            var body = Smooth(0.05f, 0.78f, v) * 0.5f;
            var cut = 1f - Smooth(0.9f, 0.995f, v);
            var streak = 0.7f + 0.3f * Fbm(u * 3f, v * 16f, 3, 0, 0, 41);
            return Gray(0.85f + 0.15f * core, (core + body) * along * streak * cut);
        }

        private static Color32 Splat(float px, float py, float r)
        {
            var angle = Mathf.Atan2(py, px);
            var edge = 0.42f + 0.06f * Mathf.Sin(angle * 3f + 1.1f) + 0.04f * Mathf.Sin(angle * 5f + 2.3f) + 0.025f * Mathf.Sin(angle * 9f + 0.7f);
            var alpha = Mathf.Clamp01((edge - r) * 30f);
            for (var k = 0; k < SplatDrops; k++)
            {
                var dropAngle = Hash(k, 1, 77) * Tau;
                var distance = 0.55f + 0.3f * Hash(k, 2, 77);
                var size = 0.04f + 0.07f * Hash(k, 3, 77);
                var dx = px - Mathf.Cos(dropAngle) * distance;
                var dy = py - Mathf.Sin(dropAngle) * distance;
                alpha = Mathf.Max(alpha, Mathf.Clamp01((size - Mathf.Sqrt(dx * dx + dy * dy)) * 30f));
            }

            return Gray(Mathf.Lerp(1f, 0.72f, Smooth(0.2f, 0.45f, r)), alpha);
        }

        private static Color32 Gray(float shade, float alpha)
        {
            var s = (byte)Mathf.RoundToInt(Mathf.Clamp01(shade) * 255f);
            var a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
            return new Color32(s, s, s, a);
        }

        private static float Smooth(float edge0, float edge1, float x)
        {
            var t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Square(float x)
        {
            return x * x;
        }

        private static float Fbm(float x, float y, int octaves, int periodX, int periodY, int seed)
        {
            var sum = 0f;
            var amplitude = 0.5f;
            var norm = 0f;
            for (var i = 0; i < octaves; i++)
            {
                sum += ValueNoise(x, y, periodX, periodY, seed + i * 31) * amplitude;
                norm += amplitude;
                x *= 2f;
                y *= 2f;
                periodX *= 2;
                periodY *= 2;
                amplitude *= 0.5f;
            }

            return sum / norm;
        }

        private static float ValueNoise(float x, float y, int periodX, int periodY, int seed)
        {
            var x0 = Mathf.FloorToInt(x);
            var y0 = Mathf.FloorToInt(y);
            var fx = x - x0;
            var fy = y - y0;
            var sx = fx * fx * (3f - 2f * fx);
            var sy = fy * fy * (3f - 2f * fy);
            var x1 = x0 + 1;
            var y1 = y0 + 1;
            if (periodX > 0)
            {
                x0 = Wrap(x0, periodX);
                x1 = Wrap(x1, periodX);
            }

            if (periodY > 0)
            {
                y0 = Wrap(y0, periodY);
                y1 = Wrap(y1, periodY);
            }

            var a = Hash(x0, y0, seed);
            var b = Hash(x1, y0, seed);
            var c = Hash(x0, y1, seed);
            var d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static int Wrap(int value, int period)
        {
            var m = value % period;
            return m < 0 ? m + period : m;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 362437);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }
    }
}
