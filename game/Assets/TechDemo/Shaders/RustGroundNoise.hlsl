#ifndef TECHDEMO_RUST_GROUND_NOISE_INCLUDED
#define TECHDEMO_RUST_GROUND_NOISE_INCLUDED

float RustHash21(float2 p)
{
    float3 p3 = frac(p.xyx * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float2 RustHash22(float2 p)
{
    float3 p3 = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}

float RustValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = RustHash21(i);
    float b = RustHash21(i + float2(1.0, 0.0));
    float c = RustHash21(i + float2(0.0, 1.0));
    float d = RustHash21(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float RustFbm(float2 p)
{
    return RustValueNoise(p) * 0.62 + RustValueNoise(p * 2.07 + 17.13) * 0.38;
}

float RustRidge(float2 p)
{
    return 1.0 - abs(RustValueNoise(p) * 2.0 - 1.0);
}

float RustValueNoiseWrap(float2 p, float period)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float x0 = i.x - period * floor(i.x / period);
    float x1 = x0 + 1.0;
    x1 = x1 >= period ? x1 - period : x1;
    float a = RustHash21(float2(x0, i.y));
    float b = RustHash21(float2(x1, i.y));
    float c = RustHash21(float2(x0, i.y + 1.0));
    float d = RustHash21(float2(x1, i.y + 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float RustRidgeWrap(float2 p, float period)
{
    return 1.0 - abs(RustValueNoiseWrap(p, period) * 2.0 - 1.0);
}

float3 RustVoronoi(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    float f1 = 8.0;
    float f2 = 8.0;
    float id = 0.0;
    [unroll]
    for (int y = -1; y <= 1; y++)
    {
        [unroll]
        for (int x = -1; x <= 1; x++)
        {
            float2 g = float2(x, y);
            float2 r = g + RustHash22(cell + g) * 0.85 + 0.075 - f;
            float dd = dot(r, r);
            if (dd < f1)
            {
                f2 = f1;
                f1 = dd;
                id = RustHash21(cell + g + 3.7);
            }
            else if (dd < f2)
            {
                f2 = dd;
            }
        }
    }
    float d1 = sqrt(f1);
    return float3(d1, sqrt(f2) - d1, id);
}

#endif
