using UnityEngine;

namespace TechDemo
{
    public static class CardBurn
    {
        public const float SourceCutoff = 0.4f;
        public const float AlphaFloor = 0.06f;
        public const float CutoffStart = 0.03f;
        public const float CutoffEnd = 1.01f;
        public const float EdgeShare = 0.62f;
        public const int NoiseOctaves = 3;

        public static bool Burns(UnitKind kind, bool rust)
        {
            return rust || kind == UnitKind.Faminto;
        }

        public static float Key(float edge, float noise)
        {
            return Mathf.Clamp01(EdgeShare * Mathf.Clamp01(edge) + (1f - EdgeShare) * Mathf.Clamp01(noise));
        }

        public static float Alpha(float sourceAlpha, float key)
        {
            return sourceAlpha < SourceCutoff ? 0f : Mathf.Lerp(AlphaFloor, 1f, Mathf.Clamp01(key));
        }

        public static float Cutoff(float progress)
        {
            return Mathf.Lerp(CutoffStart, CutoffEnd, Mathf.Clamp01(progress));
        }

        public static float BurnedKey(float progress)
        {
            return (Cutoff(progress) - AlphaFloor) / (1f - AlphaFloor);
        }

        public static float Progress(float age, float delay, float seconds)
        {
            if (seconds <= 0f)
            {
                return age >= delay ? 1f : 0f;
            }
            float t = Mathf.Clamp01((age - delay) / seconds);
            return t * t * (3f - 2f * t);
        }

        public static float Heat(float progress)
        {
            float p = Mathf.Clamp01(progress);
            return Mathf.Sin(p * Mathf.PI) * (1f - 0.35f * p);
        }

        public static float Scorch(float progress, float share)
        {
            return share > 0f ? Mathf.Clamp01(progress / share) : 1f;
        }

        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777215f;
            }
        }

        public static float ValueNoise(float x, float y, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);
            float a = Hash(x0, y0, seed);
            float b = Hash(x0 + 1, y0, seed);
            float c = Hash(x0, y0 + 1, seed);
            float d = Hash(x0 + 1, y0 + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        public static float Fbm(float x, float y, int seed)
        {
            float sum = 0f;
            float weight = 0f;
            float amplitude = 0.5f;
            float frequency = 1f;
            for (int i = 0; i < NoiseOctaves; i++)
            {
                sum += amplitude * ValueNoise(x * frequency, y * frequency, seed + i * 31);
                weight += amplitude;
                amplitude *= 0.5f;
                frequency *= 2f;
            }
            return sum / weight;
        }

        public static float EdgeDistance(bool[] solid, int width, int height, float[] distance)
        {
            const float Straight = 1f;
            const float Diagonal = 1.41421f;
            float far = width + height;
            for (int i = 0; i < width * height; i++)
            {
                distance[i] = solid[i] ? far : 0f;
            }
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    if (!solid[i])
                    {
                        continue;
                    }
                    float d = distance[i];
                    d = Mathf.Min(d, At(distance, width, height, x - 1, y) + Straight);
                    d = Mathf.Min(d, At(distance, width, height, x, y - 1) + Straight);
                    d = Mathf.Min(d, At(distance, width, height, x - 1, y - 1) + Diagonal);
                    d = Mathf.Min(d, At(distance, width, height, x + 1, y - 1) + Diagonal);
                    distance[i] = d;
                }
            }
            float max = 0f;
            for (int y = height - 1; y >= 0; y--)
            {
                for (int x = width - 1; x >= 0; x--)
                {
                    int i = y * width + x;
                    if (!solid[i])
                    {
                        continue;
                    }
                    float d = distance[i];
                    d = Mathf.Min(d, At(distance, width, height, x + 1, y) + Straight);
                    d = Mathf.Min(d, At(distance, width, height, x, y + 1) + Straight);
                    d = Mathf.Min(d, At(distance, width, height, x + 1, y + 1) + Diagonal);
                    d = Mathf.Min(d, At(distance, width, height, x - 1, y + 1) + Diagonal);
                    distance[i] = d;
                    if (d > max)
                    {
                        max = d;
                    }
                }
            }
            return max;
        }

        public static void Keys(bool[] solid, int width, int height, float noiseScale, int seed, float[] keys)
        {
            float max = EdgeDistance(solid, width, height, keys);
            float inverse = max > 0f ? 1f / max : 0f;
            float step = noiseScale / Mathf.Max(1, width);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    if (!solid[i])
                    {
                        keys[i] = 0f;
                        continue;
                    }
                    keys[i] = Key(keys[i] * inverse, Fbm(x * step, y * step, seed));
                }
            }
        }

        private static float At(float[] distance, int width, int height, int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
            {
                return 0f;
            }
            return distance[y * width + x];
        }
    }
}
