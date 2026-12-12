namespace TechDemo
{
    internal static class GroundNoise
    {
        public static float Hash01(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)z * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }

        public static float Value(float x, float z, int seed)
        {
            int ix = (int)x;
            if (x < ix)
            {
                ix--;
            }
            int iz = (int)z;
            if (z < iz)
            {
                iz--;
            }
            float fx = x - ix;
            float fz = z - iz;
            float ux = fx * fx * (3f - 2f * fx);
            float uz = fz * fz * (3f - 2f * fz);
            float a = Hash01(ix, iz, seed);
            float b = Hash01(ix + 1, iz, seed);
            float c = Hash01(ix, iz + 1, seed);
            float d = Hash01(ix + 1, iz + 1, seed);
            float bottom = a + (b - a) * ux;
            float top = c + (d - c) * ux;
            return bottom + (top - bottom) * uz;
        }

        public static float Fbm(float x, float z, int seed)
        {
            return Value(x, z, seed) * 0.62f + Value(x * 2.07f + 17.13f, z * 2.07f + 17.13f, seed + 1) * 0.38f;
        }

        public static float Smooth(float edge0, float edge1, float x)
        {
            float t = (x - edge0) / (edge1 - edge0);
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t * t * (3f - 2f * t);
        }
    }
}
