using UnityEngine;

namespace TechDemo
{
    public static class WorldNoise
    {
        public static float Hash(int x, int seed)
        {
            unchecked
            {
                var h = (uint)x * 374761393u + (uint)seed * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }

        public static float Smooth(float x, int seed)
        {
            var i = Mathf.FloorToInt(x);
            var f = x - i;
            f = f * f * (3f - 2f * f);
            return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), f);
        }

        public static float Field(Vector3 p, int seed)
        {
            var s = (seed % 997) * 0.6180339f;
            var a = Mathf.PerlinNoise(p.x * 1.3f + s + 31.7f, p.y * 1.3f + 17.3f);
            var b = Mathf.PerlinNoise(p.y * 1.1f + 7.1f, p.z * 1.1f + s + 53.9f);
            var c = Mathf.PerlinNoise(p.z * 1.7f + s + 91.3f, p.x * 1.7f + 3.3f);
            return (a + b + c) / 3f;
        }

        public static float Smoothstep(float edge0, float edge1, float x)
        {
            var t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
