#ifndef TECHDEMO_RUST_GROUND_VEINS_INCLUDED
#define TECHDEMO_RUST_GROUND_VEINS_INCLUDED

struct RustVeinSample
{
    half mask;
    half core;
    half soak;
    half halo;
    half2 slope;
    float id;
};

RustVeinSample RustVeinEmpty()
{
    RustVeinSample result;
    result.mask = 0.0h;
    result.core = 0.0h;
    result.soak = 0.0h;
    result.halo = 0.0h;
    result.slope = half2(0.0h, 0.0h);
    result.id = 0.0;
    return result;
}

void RustVeinProfile(float lateral, float halfWidth, float pixel, float2 across, float id, inout RustVeinSample result)
{
    float width = max(halfWidth, pixel * 0.6);
    float fade = saturate(halfWidth / width);
    float aa = pixel * 0.75;
    float distanceToCenter = abs(lateral);
    half soak = (half)((1.0 - smoothstep(width, width * 3.0 + aa, distanceToCenter)) * fade);
    result.soak = max(result.soak, soak);
    half halo = (half)((1.0 - smoothstep(width, width * 9.0 + aa, distanceToCenter)) * fade);
    result.halo = max(result.halo, halo);
    half mask = (half)((1.0 - smoothstep(width - aa, width + aa, distanceToCenter)) * fade);
    if (mask > result.mask)
    {
        float coreWidth = width * 0.22;
        result.mask = mask;
        result.core = (half)((1.0 - smoothstep(coreWidth - aa, coreWidth + aa, distanceToCenter)) * fade);
        result.slope = (half2)(across * clamp(lateral / width, -1.0, 1.0) * mask);
        result.id = id;
    }
}

RustVeinSample RustGroundVeins(float2 xz, float4 mouth, float pixel, float baseWidth, float reach)
{
    RustVeinSample result = RustVeinEmpty();
    float2 offset = xz - mouth.xy;
    float radius = max(length(offset), 0.001);
    float rim = max(mouth.z, 0.5);
    float rel = radius - rim * 0.85;
    if (rel > 0.0 && rel < reach)
    {
        float2 radial = offset / radius;
        float2 across = float2(-radial.y, radial.x);
        float seed = frac(mouth.x * 0.1271 + mouth.y * 0.3117) * 97.0 + 3.0;
        float bend = 0.3 + 0.7 * smoothstep(0.0, 9.0, rel);
        float meander = ((RustFbm(xz * 0.07 + seed) - 0.5) * 6.5 + (RustValueNoise(xz * 0.29 + seed * 1.3) - 0.5) * 1.8) * bend;
        float angle = atan2(offset.y, offset.x) * 0.15915494 + frac(seed * 0.377);
        float skew = angle + 0.035 * sin(12.566371 * angle + seed) + 0.02 * sin(18.849556 * angle + seed * 1.7);
        float turn = skew + meander / radius * 0.15915494;
        float roots = 4.0 + floor(frac(seed * 0.618) * 2.0);
        float u = frac(turn) * roots;
        float sector = floor(u);
        float s = u - sector;
        float span = 6.2831853 * radius / roots;
        float lo = 0.0;
        float hi = 1.0;
        float center = 0.5 + (RustHash21(float2(sector, seed)) - 0.5) * 0.4;
        float id = sector * 17.0 + seed;
        float halfWidth = baseWidth * lerp(0.65, 1.2, RustHash21(float2(sector + 0.7, seed * 0.5)));
        float start = 0.0;
        float segment = 1.6 + 1.8 * RustHash21(float2(sector + 2.3, seed));
        float next = segment;
        float taper = 1.0;
        [unroll]
        for (int level = 0; level < 5; level++)
        {
            float h = RustHash21(float2(id, seed + level * 7.31));
            float fork = start + segment * (0.7 + 0.6 * h);
            next = fork;
            float death = RustHash21(float2(id * 1.37 + 5.1, seed - level * 3.1));
            if (level > 0 && death < 0.08 + 0.1 * level)
            {
                float end = lerp(start + 1.5, fork, 0.35 + 0.65 * h);
                next = end;
                taper = saturate((end - rel) / max(1.6, (end - start) * 0.45));
                break;
            }
            if (rel < fork)
            {
                break;
            }
            float split = lerp(lo, hi, 0.5 + (h - 0.5) * 0.5);
            float side = s >= split ? 1.0 : 0.0;
            float childLo = lerp(lo, split, side);
            float childHi = lerp(split, hi, side);
            float childCenter = lerp(childLo, childHi, 0.5 + (RustHash21(float2(id + 0.5, seed + level)) - 0.5) * 0.4);
            float spread = smoothstep(fork, fork + segment * 0.9 + 1.0, rel);
            center = lerp(center, childCenter, spread);
            halfWidth = lerp(halfWidth, halfWidth * 0.7, spread);
            lo = childLo;
            hi = childHi;
            id = id * 2.0 + side;
            start = fork;
            segment *= 1.8;
            next = start + segment;
        }
        float envelope = sin(3.1415927 * saturate((rel - start) / max(next - start, 0.5)));
        float wander = (RustValueNoise(float2(rel * 0.45, id * 0.37 + seed)) - 0.5) * (hi - lo) * 0.4 * envelope;
        float knob = 0.75 + 0.5 * RustValueNoise(xz * 1.15 + seed);
        float flare = 1.0 + 0.6 * exp(-rel / 1.2);
        float fadeOut = saturate((reach - rel) / 8.0);
        RustVeinProfile((s - center - wander) * span, halfWidth * taper * knob * flare * fadeOut, pixel, across, id, result);
    }
    return result;
}

#endif
