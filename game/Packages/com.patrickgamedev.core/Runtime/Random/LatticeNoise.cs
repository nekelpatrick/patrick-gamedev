using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class LatticeNoise
    {
        private const uint PrimeX = 374761393u;
        private const uint PrimeY = 668265263u;
        private const uint PrimeSeed = 362437u;
        private const uint PrimeMix = 1274126177u;
        private const uint LowBits = 0xFFFFFFu;
        private const float HalfOpenDivisor = 16777216f;
        private const int OctaveSeedStep = 31;
        private const float SeedOffsetRange = 256f;

        public const int MaxOctaves = 16;

        public static float Hash(int x, int seed)
        {
            unchecked
            {
                return Mix((uint)x * PrimeX + (uint)seed * PrimeY) / HalfOpenDivisor;
            }
        }

        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                return Mix((uint)x * PrimeX + (uint)y * PrimeY + (uint)seed * PrimeSeed) / HalfOpenDivisor;
            }
        }

        public static float Value(float x, int seed)
        {
            var i = Mathf.FloorToInt(x);
            var f = x - i;
            f = f * f * (3f - 2f * f);
            return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), f);
        }

        public static float Value(float x, float y, int periodX, int periodY, int seed)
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

        public static float Fbm(float x, float y, int octaves, int periodX, int periodY, int seed)
        {
            if (octaves < 1)
            {
                return 0f;
            }
            octaves = Mathf.Min(octaves, MaxOctaves);
            var sum = 0f;
            var amplitude = 0.5f;
            var norm = 0f;
            for (var i = 0; i < octaves; i++)
            {
                sum += Value(x, y, periodX, periodY, seed + i * OctaveSeedStep) * amplitude;
                norm += amplitude;
                x *= 2f;
                y *= 2f;
                periodX = DoublePeriod(periodX);
                periodY = DoublePeriod(periodY);
                amplitude *= 0.5f;
            }
            return sum / norm;
        }

        public static int DoublePeriod(int period)
        {
            return period > 0 && period <= int.MaxValue / 2 ? period * 2 : 0;
        }

        public static float Field(Vector3 point, int seed)
        {
            var a = Mathf.PerlinNoise(point.x * 1.3f + SeedOffset(seed, 0) + 31.7f, point.y * 1.3f + SeedOffset(seed, 1) + 17.3f);
            var b = Mathf.PerlinNoise(point.y * 1.1f + SeedOffset(seed, 2) + 7.1f, point.z * 1.1f + SeedOffset(seed, 3) + 53.9f);
            var c = Mathf.PerlinNoise(point.z * 1.7f + SeedOffset(seed, 4) + 91.3f, point.x * 1.7f + SeedOffset(seed, 5) + 3.3f);
            return (a + b + c) / 3f;
        }

        private static float SeedOffset(int seed, int axis)
        {
            return Hash(seed, axis) * SeedOffsetRange;
        }

        private static uint Mix(uint h)
        {
            unchecked
            {
                h = (h ^ (h >> 13)) * PrimeMix;
                h ^= h >> 16;
                return h & LowBits;
            }
        }

        private static int Wrap(int value, int period)
        {
            var m = value % period;
            return m < 0 ? m + period : m;
        }
    }
}
