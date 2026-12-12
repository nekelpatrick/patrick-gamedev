using UnityEngine;

namespace TechDemo
{
    public static class LightNoise
    {
        public static float Value(float x, float y, int seed)
        {
            var x0 = Mathf.FloorToInt(x);
            var y0 = Mathf.FloorToInt(y);
            var fx = x - x0;
            var fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            var a = Hash(x0, y0, seed);
            var b = Hash(x0 + 1, y0, seed);
            var c = Hash(x0, y0 + 1, seed);
            var d = Hash(x0 + 1, y0 + 1, seed);
            var bottom = a + (b - a) * fx;
            var top = c + (d - c) * fx;
            return bottom + (top - bottom) * fy;
        }

        public static float Fbm(float x, float y, int seed, int octaves)
        {
            var sum = 0f;
            var weight = 0.5f;
            var total = 0f;
            for (var i = 0; i < octaves; i++)
            {
                sum += Value(x, y, seed + i * 7919) * weight;
                total += weight;
                x = x * 2.03f + 17.1f;
                y = y * 2.03f - 9.7f;
                weight *= 0.5f;
            }

            return total > 0f ? sum / total : 0.5f;
        }

        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) * (1f / 16777216f);
            }
        }
    }
}
