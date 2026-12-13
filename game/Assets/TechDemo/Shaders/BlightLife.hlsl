#ifndef TECHDEMO_BLIGHT_LIFE_INCLUDED
#define TECHDEMO_BLIGHT_LIFE_INCLUDED

#define BLIGHT_LIVING_SLOTS 32
#define BLIGHT_FIRE_SLOTS 8
#define BLIGHT_MOUTH_SLOTS 4
#define BLIGHT_FRONT_SLOTS 4

float4 _BlightClock;
float4 _BlightTiming;
float4 _BlightBeat;
float4 _BlightSense;
float4 _BlightLiving[BLIGHT_LIVING_SLOTS];
float4 _BlightFire[BLIGHT_FIRE_SLOTS];
float4 _BlightMouths[BLIGHT_MOUTH_SLOTS];
float4 _BlightFronts[BLIGHT_FRONT_SLOTS];
float4 _BlightHeave;
float4 _BlightGloom;
float4 _BlightGloomTint;
float4 _BlightGloomFlesh;

float BlightHeave(float distance, float lift)
{
    float reach = max(_BlightHeave.y, 0.01);
    float fade = 1.0 - smoothstep(reach, reach * 1.6, distance);
    return min(abs(distance * lift), _BlightHeave.x) * fade * (lift < 0.0 ? -1.0 : 1.0);
}

float BlightGloom(float z)
{
    if (_BlightGloom.w <= 0.001)
    {
        return 0.0;
    }
    float feather = max(_BlightGloom.z, 0.01);
    float enter = smoothstep(_BlightGloom.x - feather, _BlightGloom.x + feather, z);
    float leave = smoothstep(_BlightGloom.y - feather, _BlightGloom.y + feather, z);
    return enter * (1.0 - leave) * _BlightGloom.w;
}

half3 BlightGloomShade(half3 albedo, float z, half darken)
{
    half gloom = (half)BlightGloom(z);
    return lerp(albedo, albedo * (half3)_BlightGloomTint.rgb * darken, gloom);
}

float BlightHeart(float phase)
{
    float lub = (phase - _BlightBeat.x) / max(_BlightBeat.y, 0.001);
    float dub = (phase - _BlightBeat.z) / max(_BlightBeat.w, 0.001);
    return exp(-lub * lub) + _BlightTiming.w * exp(-dub * dub);
}

float BlightWave(float time, float distance)
{
    float phase = time / max(_BlightClock.y, 0.05) - distance / max(_BlightClock.z, 0.05);
    return BlightHeart(frac(phase));
}

float BlightBreath(float3 positionWS, float time)
{
    float phase = (positionWS.x * 0.11 + positionWS.z * 0.07 + sin(positionWS.x * 0.37 + positionWS.z * 0.23) * 0.6) * 0.35;
    return sin(6.2831853 * (time / max(_BlightClock.w, 0.1) + phase));
}

float BlightRecoil(float age)
{
    float snap = max(_BlightTiming.x, 0.001);
    if (age < 0.0)
    {
        return 0.0;
    }
    if (age < snap)
    {
        return age / snap;
    }
    float rest = 1.0 - saturate((age - snap) / max(_BlightTiming.y, 0.001));
    return rest * rest;
}

float BlightFlash(float age)
{
    return age < 0.0 ? 0.0 : exp(-age * _BlightTiming.z);
}

float BlightReach(float distance, float range, float maxReach)
{
    if (distance <= 0.0 || distance >= range || range <= 0.0)
    {
        return 0.0;
    }
    float pull = 1.0 - distance / range;
    pull = pull * pull * (3.0 - 2.0 * pull);
    return min(maxReach * pull, distance * _BlightSense.z);
}

float BlightHash31(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float BlightNoise3(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = BlightHash31(i);
    float b = BlightHash31(i + float3(1.0, 0.0, 0.0));
    float c = BlightHash31(i + float3(0.0, 1.0, 0.0));
    float d = BlightHash31(i + float3(1.0, 1.0, 0.0));
    float e = BlightHash31(i + float3(0.0, 0.0, 1.0));
    float g = BlightHash31(i + float3(1.0, 0.0, 1.0));
    float h = BlightHash31(i + float3(0.0, 1.0, 1.0));
    float k = BlightHash31(i + float3(1.0, 1.0, 1.0));
    float bottom = lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
    float top = lerp(lerp(e, g, f.x), lerp(h, k, f.x), f.y);
    return lerp(bottom, top, f.z);
}

float BlightMouthDistance(float2 xz, out float glow)
{
    float best = 10000.0;
    glow = 0.0;
    for (int m = 0; m < BLIGHT_MOUTH_SLOTS; m++)
    {
        float4 mouth = _BlightMouths[m];
        float d = max(distance(xz, mouth.xy) - mouth.z, 0.0);
        if (mouth.w > 0.001 && d < best)
        {
            best = d;
            glow = mouth.w;
        }
    }
    return best;
}

float BlightFireFlash(float2 xz, float time, float reach)
{
    float flash = 0.0;
    for (int f = 0; f < BLIGHT_FIRE_SLOTS; f++)
    {
        float4 fire = _BlightFire[f];
        if (fire.z <= 0.0)
        {
            continue;
        }
        float age = time - fire.w;
        float influence = saturate(1.0 - (distance(xz, fire.xy) - fire.z) / max(reach, 0.1));
        flash = max(flash, BlightFlash(age) * influence);
    }
    return flash;
}

#endif
