#ifndef TECHDEMO_BLIGHT_ROOT_INPUT_INCLUDED
#define TECHDEMO_BLIGHT_ROOT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"
#include "BlightLife.hlsl"

#define ROOT_CLEANSE_SLOTS 4

CBUFFER_START(UnityPerMaterial)
half4 _BodyColor;
half4 _TopColor;
half4 _CrustColor;
half4 _BoneColor;
half4 _CharColor;
half4 _CharLightColor;
half4 _AshCrustColor;
half4 _AshColor;
half4 _TarDeepColor;
half4 _TarLightColor;
half4 _TarSkinColor;
half4 _EmberColor;
half _WetSmoothness;
half _TopSmoothness;
half _TarSmoothness;
half _Bump;
half _Breath;
half _BreathWave;
half _HeartSwell;
half _HeatReach;
half _ReachMax;
half _Sway;
half _EmberGlow;
half _Tar;
CBUFFER_END

TEXTURE2D(_BlightRustMask);
float4 _BlightRustMaskST;
float4 _BlightRootCleanse[ROOT_CLEANSE_SLOTS];
float4 _BlightRootTiming;
float4 _BlightRootLayout;

struct BlightLifeState
{
    float heat;
    float flash;
    float recoil;
    float near;
};

bool RootInert(float4 color)
{
    return color.a > 0.985;
}

bool RootWall(float4 color)
{
    return color.a > 0.935 && color.a <= 0.985;
}

float RootFlex(float4 color)
{
    return color.a > 0.905 ? 0.0 : saturate((0.9 - color.a) / 0.75);
}

float RootCrumble(float3 restWS, float4 color, bool always, out float ember, out float settle)
{
    ember = 0.0;
    settle = 0.0;
    if (!always && RootInert(color))
    {
        return 0.0;
    }
    float crumbleSeconds = max(_BlightRootTiming.x, 0.1);
    float crumble = 0.0;
    float depth = max(_BlightRootLayout.y, 1.0);
    int region = clamp((int)floor((restWS.z - _BlightRootLayout.x) / depth), 0, ROOT_CLEANSE_SLOTS - 1);
    float4 cleanse = _BlightRootCleanse[region];
    if (cleanse.z > -100000.0)
    {
        float age = _BlightClock.x - cleanse.z - distance(restWS.xz, cleanse.xy) / max(cleanse.w, 0.1);
        crumble = saturate(age / crumbleSeconds);
        ember = age > 0.0 ? 1.0 - saturate(age / (crumbleSeconds * 1.7)) : 0.0;
        settle = saturate((age - crumbleSeconds - 10.0) / 8.0);
    }
    if ((always || !RootWall(color)) && _BlightRustMaskST.x > 0.0)
    {
        float2 maskUV = restWS.xz * _BlightRustMaskST.xy + _BlightRustMaskST.zw;
        float4 mask = SAMPLE_TEXTURE2D_LOD(_BlightRustMask, sampler_LinearClamp, maskUV, 0.0);
        float dead = 1.0 - smoothstep(0.08, 0.3, mask.r);
        float since = (1.0 - mask.g) * max(_BlightRootTiming.y, 0.5);
        crumble = max(crumble, dead * saturate(since / crumbleSeconds));
        settle = max(settle, dead * saturate((since - crumbleSeconds - 10.0) / 8.0));
        ember = max(ember, dead * saturate(mask.g * 1.4 - 0.3) * (1.0 - saturate(since / (crumbleSeconds * 1.7))));
    }
    return crumble;
}

BlightLifeState BlightDeformCore(inout float3 positionWS, float3 normalWS, float4 color, bool lit)
{
    BlightLifeState state = (BlightLifeState)0;
    float ember = 0.0;
    float settle = 0.0;
    bool tar = _Tar > 0.5;
    float crumble = RootCrumble(positionWS, color, tar, ember, settle);
    state.heat = crumble;
    [branch] if (!tar && !RootInert(color))
    {
        float time = _BlightClock.x;
        float drift = BlightNoise3(positionWS * 0.945 + 7.1);
        float live = 1.0 - crumble;

        float glow = 0.0;
        float mouthDistance = BlightMouthDistance(positionWS.xz, glow);
        float near = glow * exp(-mouthDistance / max(_HeatReach, 0.5));
        float heat = BlightWave(time, mouthDistance) * near;
        float breathPhase = time / max(_BlightClock.w, 0.1) - mouthDistance / max(_BreathWave, 0.5);
        float breath = (0.5 + 0.5 * sin(6.2831853 * breathPhase)) * saturate(glow);
        float swell = color.r * (_Breath * breath + _HeartSwell * heat) * live;
        positionWS += normalWS * swell;

        float flex = RootFlex(color);
        [branch] if (flex > 0.01 && live > 0.01)
        {
            float bend = flex * flex * live;
            float phase = positionWS.x * 0.71 + positionWS.z * 0.53;
            float2 sway = float2(sin(time * 0.9 + phase), cos(time * 0.77 + phase * 1.3)) * _Sway;
            float nearest = 10000.0;
            float2 target = float2(0.0, 0.0);
            int count = (int)_BlightSense.x;
            for (int u = 0; u < BLIGHT_LIVING_SLOTS; u++)
            {
                float2 offset = _BlightLiving[u].xy - positionWS.xz;
                float d2 = u < count ? dot(offset, offset) : 10000.0;
                if (d2 < nearest)
                {
                    nearest = d2;
                    target = offset;
                }
            }
            float2 reach = float2(0.0, 0.0);
            float gap = sqrt(nearest);
            if (gap < _BlightSense.y)
            {
                reach = target / max(gap, 0.001) * BlightReach(gap, _BlightSense.y, _ReachMax);
            }
            positionWS.xz += (sway + reach) * bend;
            positionWS.y += length(reach) * bend * 0.35;
        }

        float flatY = normalWS.y > -0.15 ? 0.01 + max(positionWS.y, 0.0) * 0.05 * saturate(normalWS.y + 0.2) : -0.09;
        positionWS.y = lerp(positionWS.y, flatY, crumble);
        positionWS.y = lerp(positionWS.y, -0.12, settle * (1.0 - smoothstep(0.56, 0.64, drift)));
#if defined(BLIGHT_ROOT_SHADOW_PASS)
        positionWS.y -= smoothstep(0.3, 0.9, crumble) * 0.8;
#endif
        state.flash = ember;
        state.near = near;
    }
    return state;
}

BlightLifeState BlightDeform(inout float3 positionWS, float3 normalWS, float4 color)
{
    return BlightDeformCore(positionWS, normalWS, color, true);
}

void BlightDeformShape(inout float3 positionWS, float3 normalWS, float4 color)
{
    BlightDeformCore(positionWS, normalWS, color, false);
}

float BlightFold(float3 positionWS, float3 normalWS)
{
    float3 dpdx = ddx(positionWS);
    float3 dpdy = ddy(positionWS);
    float spread = dot(dpdx, dpdx) + dot(dpdy, dpdy);
    float bend = dot(ddx(normalWS), dpdx) + dot(ddy(normalWS), dpdy);
    return saturate(-bend / max(spread, 1e-8) * 0.1);
}

float3 BlightBumpNormal(float3 positionWS, float3 normalWS, float height, float strength)
{
    float3 dpdx = ddx(positionWS);
    float3 dpdy = ddy(positionWS);
    float dhdx = ddx(height);
    float dhdy = ddy(height);
    float3 r1 = cross(dpdy, normalWS);
    float3 r2 = cross(normalWS, dpdx);
    float det = dot(dpdx, r1);
    float3 gradient = (det < 0.0 ? -1.0 : 1.0) * (dhdx * r1 + dhdy * r2);
    float3 bumped = abs(det) * normalWS - gradient * strength;
    return dot(bumped, bumped) > 1e-12 ? normalize(bumped) : normalWS;
}

float TarBubbles(float2 xz, float time)
{
    float2 scaled = xz / 0.75;
    float2 cell = floor(scaled);
    float height = 0.0;
    for (int j = -1; j <= 1; j++)
    {
        for (int i = -1; i <= 1; i++)
        {
            float2 c = cell + float2(i, j);
            float h0 = BlightHash31(float3(c, 3.1));
            if (h0 > 0.55)
            {
                continue;
            }
            float h1 = BlightHash31(float3(c, 7.7));
            float h2 = BlightHash31(float3(c, 11.3));
            float2 center = (c + 0.25 + 0.5 * float2(h1, h2)) * 0.75;
            float period = 3.0 + 3.0 * h1;
            float age = frac(time / period + h2) * period;
            float grow = period - 1.5;
            float d = distance(xz, center);
            if (age < grow)
            {
                float r = lerp(0.05, 0.15, age / grow);
                height += sqrt(max(r * r - d * d, 0.0)) * 0.6;
            }
            else
            {
                float t = (age - grow) / 1.5;
                float ring = 0.15 + t * 0.4;
                float w = (d - ring) / 0.035;
                height += exp(-w * w) * 0.018 * (1.0 - t);
            }
        }
    }
    return height;
}

void InitializeBlightSurface(float3 restWS, float3 positionWS, float3 normalWS, float2 uv, half4 color, float4 life, out SurfaceData surface, out float3 bumpedNormalWS)
{
    float crumble = life.x;
    float ember = life.y;
    float3 n = normalize(normalWS);
    float3 p = restWS * 2.1;
    float broad = BlightNoise3(p * 0.45 + 7.1);
    float fine = BlightNoise3(p * 7.3 + 1.7);
    half3 albedo;
    half smoothness;
    float height;
    float occlusion;

    if (_Tar > 0.5)
    {
        float swirl = BlightNoise3(float3(restWS.xz * 1.1, _BlightClock.x * 0.05));
        float skin = saturate(crumble * 1.5);
        float bubbles = TarBubbles(restWS.xz, _BlightClock.x) * (1.0 - skin);
        albedo = lerp(_TarDeepColor.rgb, _TarLightColor.rgb, (half)saturate(swirl * 0.8 + color.g * 0.5));
        smoothness = (half)lerp(_TarSmoothness, 0.62, color.g * 0.6);
        float crack = smoothstep(0.62, 0.7, BlightNoise3(float3(restWS.xz * 3.1, 1.3)));
        albedo = lerp(albedo, lerp(_TarSkinColor.rgb, _CharColor.rgb, (half)crack), (half)skin);
        smoothness = lerp(smoothness, (half)0.12, (half)skin);
        height = bubbles + swirl * 0.004 + skin * crack * 0.01;
        bumpedNormalWS = BlightBumpNormal(positionWS, n, height, 1.0);
        occlusion = 1.0;
    }
    else
    {
        float up = saturate(n.y);
        float fibre = lerp(BlightNoise3(float3(uv.x * 2.3, frac(uv.y) * 8.0, broad * 3.0 + 4.0)), 0.5, crumble);
        albedo = lerp(_BodyColor.rgb, _TopColor.rgb, (half)(smoothstep(0.35, 0.95, up) * (0.3 + 0.45 * broad)));
        albedo *= (half)(lerp(0.72, 1.1, fibre) * lerp(0.9, 1.06, fine));
        float crustMask = smoothstep(0.64, 0.8, broad * 0.75 + fine * 0.25) * smoothstep(0.3, 0.8, up) * color.g;
        albedo = lerp(albedo, _CrustColor.rgb * (half)lerp(0.55, 0.85, fine), (half)(crustMask * 0.8));
        float bone = saturate(color.b);
        albedo = lerp(albedo, _BoneColor.rgb * (half)lerp(0.78, 1.04, fine), (half)bone);
        float lower = 1.0 - smoothstep(-0.15, 0.4, n.y);
        float streak = smoothstep(0.58, 0.8, BlightNoise3(float3(uv.x * 0.85, frac(uv.y) * 4.0, 3.3)));
        float crease = BlightFold(positionWS, n);
        float wet = saturate(max(lower, streak * 0.85) + crease) * (1.0 - crustMask) * (1.0 - bone * 0.75);
        smoothness = (half)lerp(_TopSmoothness, _WetSmoothness, wet);
        albedo *= (half)lerp(1.0, 0.75, wet * 0.6);
        height = fibre * 0.6 + fine * 0.22 + crustMask * 0.45;
        float3 flatNormal = normalize(lerp(n, float3(0.0, 1.0, 0.0), crumble));
        bumpedNormalWS = BlightBumpNormal(positionWS, flatNormal, height * 0.022, _Bump * (1.0 - crumble));
        occlusion = lerp(0.32, 0.6, saturate(n.y * 0.5 + 0.5)) * lerp(0.6, 1.0, smoothstep(-0.02, 0.22, positionWS.y)) * lerp(1.0, 1.6, bone);
        if (crumble > 0.001)
        {
            float charred = saturate(crumble * 2.2);
            albedo = lerp(albedo, lerp(_CharColor.rgb, _CharLightColor.rgb, (half)(fine * 0.8)), (half)charred);
            float drift = smoothstep(0.58, 0.72, broad * 0.8 + fine * 0.2);
            half3 ash = lerp(_AshCrustColor.rgb * 0.34h, _AshColor.rgb * 0.46h, (half)drift);
            albedo = lerp(albedo, ash, (half)(smoothstep(0.6, 1.0, crumble) * drift));
            smoothness = lerp(smoothness, (half)0.04, (half)charred);
            occlusion = lerp(occlusion, 1.0, crumble);
        }
    }

    half3 emission = half3(0.0h, 0.0h, 0.0h);
    if (ember > 0.001)
    {
        float cracks = smoothstep(0.66, 0.84, broad * 0.75 + fine * 0.25);
        emission = _EmberColor.rgb * (half)(ember * cracks * _EmberGlow);
    }

    albedo = BlightGloomShade(albedo, restWS.z, (half)_BlightGloomFlesh.x);

    surface = (SurfaceData)0;
    surface.albedo = albedo;
    surface.specular = half3(0.0h, 0.0h, 0.0h);
    surface.metallic = 0.0h;
    surface.smoothness = smoothness;
    surface.normalTS = half3(0.0h, 0.0h, 1.0h);
    surface.emission = emission;
    surface.occlusion = (half)occlusion;
    surface.alpha = 1.0h;
    surface.clearCoatMask = 0.0h;
    surface.clearCoatSmoothness = 0.0h;
}

#endif
