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
half4 _CreaseColor;
half4 _BoneColor;
half4 _SacColor;
half4 _SacVeinColor;
half4 _MudColor;
half4 _MudLightColor;
half4 _DebrisColor;
half4 _BloodColor;
half4 _CharColor;
half4 _EarthColor;
half4 _TarDeepColor;
half4 _TarLightColor;
half4 _TarSkinColor;
half4 _EmberColor;
half _WetSmoothness;
half _TopSmoothness;
half _SacSmoothness;
half _MudSmoothness;
half _TarSmoothness;
half _RibDepth;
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
    state.recoil = settle;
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
    float settle = life.z;
    float3 n = normalize(lerp(normalize(normalWS), float3(0.0, 1.0, 0.0), crumble));
    float3 p = restWS * 2.1;
    float broad = BlightNoise3(p * 0.45 + 7.1);
    float fine = BlightNoise3(p * 7.3 + 1.7);
    float around = frac(uv.y);
    float flag = floor(uv.y * 0.5 + 0.25);
    float bump = _Bump * (1.0 - crumble);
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
        albedo = lerp(albedo, _MudColor.rgb, (half)(smoothstep(0.75, 1.0, color.g) * 0.5));
        smoothness = (half)lerp(_TarSmoothness, _MudSmoothness, color.g * 0.6);
        float crack = smoothstep(0.62, 0.7, BlightNoise3(float3(restWS.xz * 3.1, 1.3)));
        albedo = lerp(albedo, _TarSkinColor.rgb * (half)lerp(1.0, 0.55, crack), (half)skin);
        smoothness = lerp(smoothness, (half)lerp(0.45, 0.2, crack), (half)skin);
        height = bubbles + swirl * 0.004 + skin * crack * 0.01;
        bumpedNormalWS = BlightBumpNormal(positionWS, n, height, 1.0);
        occlusion = 1.0;
    }
    else if (flag > 2.5)
    {
        float rut = BlightNoise3(float3(restWS.xz * 2.6, 4.1));
        float pebble = BlightNoise3(float3(restWS.xz * 11.0, 9.3));
        float puddle = 1.0 - smoothstep(0.32, 0.52, rut);
        albedo = lerp(_MudColor.rgb, _MudLightColor.rgb, (half)saturate(rut * 0.7 + pebble * 0.3 - 0.15));
        albedo *= (half)lerp(1.0, 0.72, puddle);
        smoothness = (half)lerp(_MudSmoothness - 0.08, 0.9, puddle);
        height = rut * 0.5 + pebble * 0.3 - puddle * 0.3;
        bumpedNormalWS = BlightBumpNormal(positionWS, n, height * 0.02, bump * (1.0 - puddle));
        occlusion = 1.0;
    }
    else if (flag > 1.5)
    {
        float3 q = restWS * 6.0;
        float veinLine = 1.0 - abs(BlightNoise3(q) * 2.0 - 1.0);
        float veinFine = 1.0 - abs(BlightNoise3(q * 2.3 + 5.1) * 2.0 - 1.0);
        float vein = max(smoothstep(0.9, 0.97, veinLine), smoothstep(0.93, 0.985, veinFine) * 0.7);
        float mottle = BlightNoise3(q * 0.5 + 2.2);
        albedo = _SacColor.rgb * (half)lerp(0.76, 1.08, mottle) * (half)lerp(0.92, 1.04, fine);
        albedo = lerp(albedo, _SacVeinColor.rgb, (half)(vein * 0.85));
        float foot = 1.0 - smoothstep(0.0, 0.3, positionWS.y);
        albedo = lerp(albedo, _BodyColor.rgb, (half)(foot * 0.6));
        smoothness = (half)lerp(_SacSmoothness, _WetSmoothness, foot);
        height = mottle * 0.3 - vein * 0.5 + fine * 0.15;
        bumpedNormalWS = BlightBumpNormal(positionWS, n, height * 0.012, bump);
        occlusion = lerp(0.55, 1.0, saturate(n.y * 0.5 + 0.5));
    }
    else
    {
        float up = saturate(n.y);
        float spacing = lerp(0.055, 0.14, saturate(color.r));
        float tip = RootFlex(color);
        float ends = color.a > 0.905 ? 1.0 : smoothstep(0.03, 0.11, tip) * (1.0 - smoothstep(0.62, 0.9, tip));
        float calm = smoothstep(0.4, 0.54, BlightNoise3(restWS * 0.38 + 29.1));
        float deep = lerp(0.3, 1.0, smoothstep(0.3, 0.7, BlightNoise3(restWS * 1.1 + 17.3)));
        float ribbed = flag > 0.5 ? saturate(1.6 - fwidth(uv.x / spacing) * 2.5) * ends * calm * deep : 0.0;
        float warp = BlightNoise3(restWS * 1.8 + 5.9) * 3.2;
        float phase = uv.x / spacing + warp + broad * 1.7 + around * 0.35;
        float ring = floor(phase + 0.5);
        float rib = 0.5 + 0.5 * cos(phase * 6.2831853);
        rib = pow(rib, lerp(1.4, 4.0, BlightHash31(float3(ring, 3.1, 7.7)))) * lerp(0.3, 1.0, BlightHash31(float3(ring, 11.9, 2.3)));
        float groove = 1.0 - rib;
        float ribVein = smoothstep(0.86, 0.97, 1.0 - abs(BlightNoise3(float3(uv.x * 9.0, around * 6.0, broad * 4.0)) * 2.0 - 1.0)) * rib;
        float marble = 1.0 - abs(BlightNoise3(p * 1.6 + float3(uv.x * 0.8, 0.0, 3.0)) * 2.0 - 1.0);
        float marbleVein = smoothstep(0.88, 0.98, marble);
        albedo = lerp(_BodyColor.rgb, _TopColor.rgb, (half)(smoothstep(0.35, 0.95, up) * (0.25 + 0.4 * broad)));
        albedo *= (half)lerp(0.9, 1.06, fine);
        albedo = lerp(albedo, _CreaseColor.rgb, (half)(ribbed * groove * _RibDepth * 0.85));
        albedo = lerp(albedo, _TopColor.rgb * 1.25h, (half)(ribbed * ribVein * 0.5 + (1.0 - ribbed) * marbleVein * 0.45));
        float old = saturate(color.g);
        albedo = lerp(albedo, _CreaseColor.rgb, (half)(old * 0.35));
        float bone = saturate(color.b);
        albedo = lerp(albedo, _BoneColor.rgb * (half)lerp(0.78, 1.04, fine), (half)bone);
        float crease = BlightFold(positionWS, n);
        float ground = 1.0 - smoothstep(0.02, 0.4, positionWS.y);
        float lower = 1.0 - smoothstep(-0.15, 0.4, n.y);
        float wet = saturate(max(ground, lower * 0.8) + crease * 0.6 + old * 0.4);
        smoothness = (half)lerp(_TopSmoothness, _WetSmoothness, wet);
        smoothness -= (half)(ribbed * groove * 0.04);
        smoothness = lerp(smoothness, (half)0.5, (half)(bone * 0.6));
        albedo *= (half)lerp(1.0, 0.8, wet * 0.5);
        height = ribbed * rib * _RibDepth + (1.0 - ribbed) * marble * 0.12 + fine * 0.12;
        bumpedNormalWS = BlightBumpNormal(positionWS, n, height * 0.03, bump);
        occlusion = lerp(0.35, 0.65, saturate(n.y * 0.5 + 0.5)) * lerp(0.6, 1.0, smoothstep(-0.02, 0.22, positionWS.y)) * lerp(1.0, 1.6, bone);
        float debris = RootInert(color) && color.g > 0.6 ? 1.0 : 0.0;
        albedo = lerp(albedo, _DebrisColor.rgb * (half)lerp(0.8, 1.1, fine), (half)debris);
        smoothness = lerp(smoothness, (half)0.6, (half)debris);
        float blood = RootInert(color) && color.r > 0.9 ? 1.0 : 0.0;
        albedo = lerp(albedo, _BloodColor.rgb * (half)lerp(0.85, 1.15, broad), (half)blood);
        smoothness = lerp(smoothness, (half)0.88, (half)blood);
    }

    if (_Tar < 0.5 && crumble > 0.001)
    {
        float charred = saturate(crumble * 2.2);
        half3 burnt = lerp(_CharColor.rgb * (half)lerp(0.4, 0.55, fine), _EarthColor.rgb * (half)lerp(0.6, 0.75, broad), (half)settle);
        albedo = lerp(albedo, burnt, (half)charred);
        smoothness = lerp(smoothness, (half)lerp(0.08, 0.2, settle), (half)charred);
        occlusion = lerp(occlusion, 0.55, crumble);
    }

    half3 emission = half3(0.0h, 0.0h, 0.0h);
    if (ember > 0.001)
    {
        emission = _EmberColor.rgb * (half)(ember * ember * ember * (1.0 - crumble) * _EmberGlow * 0.06);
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
