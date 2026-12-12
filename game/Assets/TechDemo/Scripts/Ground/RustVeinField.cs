using UnityEngine;

namespace TechDemo
{
    public static class RustVeinField
    {
        public const float BaseWidth = 0.24f;
        public const float Reach = 64f;

        public static bool Sample(float x, float z, float mouthX, float mouthZ, float mouthRadius, out float lateral, out float width, out float branch)
        {
            lateral = 0f;
            width = 0f;
            branch = 0f;
            var ox = x - mouthX;
            var oz = z - mouthZ;
            var radius = Mathf.Max(Mathf.Sqrt(ox * ox + oz * oz), 0.001f);
            var rim = Mathf.Max(mouthRadius, 0.5f);
            var rel = radius - rim * 0.85f;
            if (rel <= 0f || rel >= Reach)
            {
                return false;
            }
            var seed = Frac(mouthX * 0.1271f + mouthZ * 0.3117f) * 97f + 3f;
            var bend = 0.3f + 0.7f * Smooth(0f, 9f, rel);
            var meander = ((Fbm(x * 0.07f + seed, z * 0.07f + seed) - 0.5f) * 6.5f + (Value(x * 0.29f + seed * 1.3f, z * 0.29f + seed * 1.3f) - 0.5f) * 1.8f) * bend;
            var angle = Mathf.Atan2(oz, ox) * 0.15915494f + Frac(seed * 0.377f);
            var skew = angle + 0.035f * Mathf.Sin(12.566371f * angle + seed) + 0.02f * Mathf.Sin(18.849556f * angle + seed * 1.7f);
            var turn = skew + meander / radius * 0.15915494f;
            var roots = 4f + Mathf.Floor(Frac(seed * 0.618f) * 2f);
            var u = Frac(turn) * roots;
            var sector = Mathf.Floor(u);
            var s = u - sector;
            var span = 6.2831853f * radius / roots;
            var lo = 0f;
            var hi = 1f;
            var center = 0.5f + (Hash(sector, seed) - 0.5f) * 0.4f;
            var id = sector * 17f + seed;
            var halfWidth = BaseWidth * Mathf.Lerp(0.65f, 1.2f, Hash(sector + 0.7f, seed * 0.5f));
            var start = 0f;
            var segment = 1.6f + 1.8f * Hash(sector + 2.3f, seed);
            var next = segment;
            var taper = 1f;
            for (var level = 0; level < 5; level++)
            {
                var h = Hash(id, seed + level * 7.31f);
                var fork = start + segment * (0.7f + 0.6f * h);
                next = fork;
                var death = Hash(id * 1.37f + 5.1f, seed - level * 3.1f);
                if (level > 0 && death < 0.08f + 0.1f * level)
                {
                    var end = Mathf.Lerp(start + 1.5f, fork, 0.35f + 0.65f * h);
                    next = end;
                    taper = Mathf.Clamp01((end - rel) / Mathf.Max(1.6f, (end - start) * 0.45f));
                    break;
                }
                if (rel < fork)
                {
                    break;
                }
                var split = Mathf.Lerp(lo, hi, 0.5f + (h - 0.5f) * 0.5f);
                var side = s >= split ? 1f : 0f;
                var childLo = Mathf.Lerp(lo, split, side);
                var childHi = Mathf.Lerp(split, hi, side);
                var childCenter = Mathf.Lerp(childLo, childHi, 0.5f + (Hash(id + 0.5f, seed + level) - 0.5f) * 0.4f);
                var spread = Smooth(fork, fork + segment * 0.9f + 1f, rel);
                center = Mathf.Lerp(center, childCenter, spread);
                halfWidth = Mathf.Lerp(halfWidth, halfWidth * 0.7f, spread);
                lo = childLo;
                hi = childHi;
                id = id * 2f + side;
                start = fork;
                segment *= 1.8f;
                next = start + segment;
            }
            var envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01((rel - start) / Mathf.Max(next - start, 0.5f)));
            var wander = (Value(rel * 0.45f, id * 0.37f + seed) - 0.5f) * (hi - lo) * 0.4f * envelope;
            var knob = 0.75f + 0.5f * Value(x * 1.15f + seed, z * 1.15f + seed);
            var flare = 1f + 0.6f * Mathf.Exp(-rel / 1.2f);
            var fadeOut = Mathf.Clamp01((Reach - rel) / 8f);
            lateral = (s - center - wander) * span;
            width = halfWidth * taper * knob * flare * fadeOut;
            branch = id;
            return true;
        }

        private static float Frac(float value)
        {
            return value - Mathf.Floor(value);
        }

        private static float Smooth(float edge0, float edge1, float x)
        {
            var t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Hash(float x, float y)
        {
            var px = Frac(x * 0.1031f);
            var py = Frac(y * 0.1031f);
            var pz = px;
            var dot = px * (py + 33.33f) + py * (pz + 33.33f) + pz * (px + 33.33f);
            px += dot;
            py += dot;
            pz += dot;
            return Frac((px + py) * pz);
        }

        private static float Value(float x, float y)
        {
            var ix = Mathf.Floor(x);
            var iy = Mathf.Floor(y);
            var fx = x - ix;
            var fy = y - iy;
            var ux = fx * fx * (3f - 2f * fx);
            var uy = fy * fy * (3f - 2f * fy);
            var a = Hash(ix, iy);
            var b = Hash(ix + 1f, iy);
            var c = Hash(ix, iy + 1f);
            var d = Hash(ix + 1f, iy + 1f);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        private static float Fbm(float x, float y)
        {
            return Value(x, y) * 0.62f + Value(x * 2.07f + 17.13f, y * 2.07f + 17.13f) * 0.38f;
        }
    }
}
