#ifndef TECHDEMO_BLIGHT_FLESH_INPUT_INCLUDED
#define TECHDEMO_BLIGHT_FLESH_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
#include "BlightLife.hlsl"

CBUFFER_START(UnityPerMaterial)
half4 _BaseColor;
half4 _FleshColor;
half4 _DarkColor;
half4 _UmberColor;
half4 _BoneColor;
half4 _AshColor;
half4 _VeinColor;
half4 _SacColor;
half4 _SacDark;
half _Bone;
half _Ash;
half _CellScale;
half _KnotAmount;
half _RibFrequency;
half _RibDepth;
half _Bump;
half _WetSmoothness;
half _DrySmoothness;
half _VeinAmount;
half _VeinWidth;
half _VeinGlow;
half _FlashGlow;
half _HeatReach;
half _SwellSize;
half _Breath;
half _HeartSwell;
half _Flinch;
half _TendrilLength;
half _Sway;
half _ReachMax;
half _RecoilPush;
half _Heave;
half _HeartHeave;
half _CreaseGlow;
half _CreaseDark;
half _FibreScale;
half _FibreDepth;
half _BreathLag;
half _PitDark;
CBUFFER_END

struct BlightLifeState
{
    float heat;
    float flash;
    float recoil;
    float near;
    float pit;
};

float BlightPit(float2 xz)
{
    float pit = 0.0;
    for (int m = 0; m < BLIGHT_MOUTH_SLOTS; m++)
    {
        float4 mouth = _BlightMouths[m];
        if (mouth.z <= 0.001)
        {
            continue;
        }
        float ratio = distance(xz, mouth.xy) / mouth.z;
        pit = max(pit, 1.0 - smoothstep(0.5, 0.68, ratio));
    }
    return pit;
}

BlightLifeState BlightDeform(inout float3 positionWS, float3 normalWS, float4 color)
{
    BlightLifeState state;
    float time = _BlightClock.x;
    float swell = color.r;
    float flex = saturate(1.0 - color.a);

    float glow;
    float mouthDistance = BlightMouthDistance(positionWS.xz, glow);
    state.near = glow * exp(-mouthDistance / max(_HeatReach, 0.5));
    state.heat = BlightWave(time, mouthDistance) * state.near;
    state.pit = BlightPit(positionWS.xz);

    float recoil = 0.0;
    float flash = 0.0;
    float2 away = float2(0.0, 0.0);
    float flinchReach = max(_BlightSense.w, 0.1);
    for (int f = 0; f < BLIGHT_FIRE_SLOTS; f++)
    {
        float4 fire = _BlightFire[f];
        if (fire.z <= 0.0)
        {
            continue;
        }
        float age = time - fire.w;
        float2 offset = positionWS.xz - fire.xy;
        float d = length(offset);
        float influence = saturate(1.0 - (d - fire.z) / flinchReach);
        float r = BlightRecoil(age) * influence;
        recoil = max(recoil, r);
        flash = max(flash, BlightFlash(age) * influence);
        away += offset / max(d, 0.001) * r;
    }
    for (int c = 0; c < BLIGHT_FRONT_SLOTS; c++)
    {
        float4 front = _BlightFronts[c];
        if (front.w <= 0.001)
        {
            continue;
        }
        float2 offset = positionWS.xz - front.xy;
        float d = length(offset);
        float ahead = d - front.z;
        float influence = front.w * saturate(1.0 - ahead / 5.0) * smoothstep(-2.0, -1.0, ahead);
        recoil = max(recoil, influence * 0.8);
        away += offset / max(d, 0.001) * influence;
    }
    float awayLength = length(away);
    away *= awayLength > 1.0 ? 1.0 / awayLength : 1.0;
    state.recoil = recoil;
    state.flash = flash;

    float breath = (0.5 + 0.5 * BlightBreath(positionWS, time - _BreathLag * _BlightClock.w)) * _Breath;
    float inflate = swell * _SwellSize * (breath + state.heat * _HeartSwell - recoil * _Flinch);
    float4x4 objectToWorld = GetObjectToWorldMatrix();
    float3 pivot = float3(objectToWorld._m03, objectToWorld._m13, objectToWorld._m23);
    float3 fromPivot = positionWS - pivot;
    float pivotDistance = length(fromPivot);
    float lung = 0.5 + 0.5 * BlightBreath(pivot, time);
    float lift = _Heave * (lung - recoil) + state.heat * _HeartHeave;
    positionWS += fromPivot / max(pivotDistance, 0.001) * BlightHeave(pivotDistance, lift);
    positionWS += normalWS * inflate;

    if (flex > 0.001)
    {
        float scale = length(objectToWorld._m00_m10_m20);
        float span = color.b * _TendrilLength * scale;
        float bend = flex * flex;
        float phase = positionWS.x * 0.83 + positionWS.z * 0.61 + color.b * 7.0;
        float2 sway = float2(sin(time * 1.31 + phase), cos(time * 1.07 + phase * 1.27)) * (_Sway * span);
        sway *= 1.0 + state.heat * 0.8;

        float nearest = 10000.0;
        float2 target = float2(0.0, 0.0);
        int count = (int)_BlightSense.x;
        for (int u = 0; u < BLIGHT_LIVING_SLOTS; u++)
        {
            if (u >= count)
            {
                break;
            }
            float2 offset = _BlightLiving[u].xy - positionWS.xz;
            float d2 = dot(offset, offset);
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
            reach = target / max(gap, 0.001) * BlightReach(gap, _BlightSense.y, _ReachMax * span);
        }
        float2 shove = away * (_RecoilPush * span);
        float2 push = (sway + reach * (1.0 - saturate(recoil * 1.5))) + shove;
        positionWS.xz += push * bend;
        positionWS.y -= (span * 0.18 * saturate(dot(push, push) / max(span * span, 0.01)) + recoil * span * 0.12) * bend;
    }
    return state;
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

void InitializeBlightSurface(float3 restWS, float3 positionWS, float3 normalWS, float2 uv, half4 color, float4 life, out SurfaceData surface, out float3 bumpedNormalWS)
{
    float3 p = restWS * _CellScale;
    float broad = BlightNoise3(p * 0.45 + 11.3);
    float cellA = BlightNoise3(p);
    float cellB = BlightNoise3(p * 2.3 + 5.1);
    float fine = BlightNoise3(p * 6.1 + 2.7);
    float lumps = saturate(cellA * 0.65 + cellB * 0.35);
    float crease = 1.0 - smoothstep(0.18, 0.5, lumps);

    float flex = saturate(1.0 - color.a);
    float ribPatch = smoothstep(0.4, 0.78, cellB * 0.7 + broad * 0.5);
    float ribbed = saturate(flex * 3.0) * _RibDepth * ribPatch;
    float rib = 0.5 + 0.5 * cos((uv.y * _RibFrequency + cellA * 0.45 + broad * 1.3) * 6.2831853);
    rib = rib * rib;

    float knot = smoothstep(0.8, 0.92, BlightNoise3(p * 1.7 + 31.0)) * _KnotAmount * (1.0 - flex * 0.7);
    float bone = saturate(_Bone + knot * _Bone);
    float sac = saturate(1.0 - color.g) * (1.0 - bone);
    float pit = saturate(life.z);

    float veinLine = 1.0 - abs(BlightNoise3(p * (1.25 + flex * 2.0) + 17.0) * 2.0 - 1.0);
    float veinCore = smoothstep(1.0 - _VeinWidth, 1.0, veinLine);
    float veinPatch = smoothstep(0.42, 0.72, BlightNoise3(p * 0.33 + 3.7));
    float vein = veinCore * veinPatch * _VeinAmount * (1.0 - bone) * (1.0 - flex * 0.4);
    float rigid = 1.0 - flex;
    float fold = BlightFold(positionWS, normalize(normalWS)) * rigid * saturate(color.r * 4.0 + 0.25);

    float3 q = restWS * _FibreScale;
    float warp = BlightNoise3(q * 0.21 + 7.0) * 2.2 + BlightNoise3(q * 0.6 + 19.0) * 0.6;
    float strandA = 1.0 - abs(frac(q.y * 0.9 + q.x * 0.31 - q.z * 0.17 + warp) * 2.0 - 1.0);
    float strandB = 1.0 - abs(frac(q.x * 0.52 + q.z * 0.83 + warp * 1.3 + 0.37) * 2.0 - 1.0);
    float fibreSharp = 1.0 - smoothstep(0.12, 0.35, length(fwidth(q)));
    float strand = lerp(0.5, lerp(strandA, strandB, smoothstep(0.35, 0.65, BlightNoise3(q * 0.12 + 41.0))), fibreSharp);
    float fibre = smoothstep(0.2, 0.85, strand) * _FibreDepth * (1.0 - sac) * fibreSharp;

    float3 k = restWS * (_CellScale * 1.9);
    float knob = saturate(BlightNoise3(k + 23.0) * 0.7 + BlightNoise3(k * 2.1 + 61.0) * 0.3);
    float seam = 1.0 - smoothstep(0.24, 0.5, knob);

    float near = saturate(life.w * 1.6);
    float swollen = saturate(color.r * 1.6 + (lumps - 0.45) * 1.4);
    float cyst = smoothstep(0.978, 0.993, BlightNoise3(restWS * 2.6 + 57.0)) * (1.0 - bone) * (1.0 - sac) * rigid * smoothstep(0.5, 0.85, near) * (1.0 - pit);
    half3 flesh = lerp(_DarkColor.rgb, _FleshColor.rgb, (half)saturate(broad * 1.25 - 0.2 + swollen * 0.35));
    flesh = lerp(flesh, _UmberColor.rgb, (half)(smoothstep(0.45, 0.85, cellB) * 0.55));
    flesh *= (half)lerp(0.55, 1.08, saturate(lumps * 1.3));
    flesh *= (half)lerp(1.0, lerp(0.5, 1.12, rib), ribbed);
    flesh *= (half)lerp(1.0, lerp(0.42, 1.18, strand), _FibreDepth);
    flesh *= (half)(0.9 + 0.2 * fine);
    flesh = lerp(flesh, _DarkColor.rgb, (half)(near * 0.75));
    flesh = lerp(flesh, _DarkColor.rgb * 0.7h, (half)(vein * 0.6 + crease * 0.35));
    flesh = lerp(flesh, _VeinColor.rgb * 0.22h, (half)(cyst * 0.85));

    half3 sacAlbedo = lerp(_SacColor.rgb, _BoneColor.rgb, (half)smoothstep(0.3, 0.8, broad));
    sacAlbedo *= (half)lerp(0.74, 1.08, smoothstep(0.35, 0.85, knob));
    sacAlbedo *= (half)(0.92 + 0.16 * fine);
    sacAlbedo = lerp(sacAlbedo, _SacDark.rgb, (half)(seam * 0.85));

    half3 boneAlbedo = _BoneColor.rgb * (half)lerp(0.72, 1.08, fine) * (half)lerp(0.8, 1.05, lumps);
    half3 pale = lerp(sacAlbedo, boneAlbedo, (half)saturate(bone / max(bone + sac, 0.001)));
    pale = lerp(pale, _SacDark.rgb * 0.55h, (half)saturate(pit * _PitDark + near * 0.2));
    half3 albedo = lerp(flesh, pale, (half)saturate(sac + bone));
    albedo *= (half)(1.0 - fold * _CreaseDark * (1.0 - bone));
    albedo *= _BaseColor.rgb;

    float wet = saturate(swollen * 0.8 + crease * 0.5 + flex * 0.45 + 0.15) * (1.0 - bone * 0.85) * (1.0 - sac * 0.8);
    half smoothness = (half)lerp(_DrySmoothness, _WetSmoothness, wet);

    float height = lumps * 0.6 * (1.0 - sac) + knot * 0.5 + fine * 0.12 - vein * 0.25 + rib * ribbed * 0.4 + cyst * 0.35 + fibre * 0.25 + (knob * 0.9 - seam * 0.35) * sac;
    bumpedNormalWS = BlightBumpNormal(positionWS, normalize(normalWS), height * 0.035, _Bump);

    float heat = life.x;
    float flash = life.y;
    half3 emission = _VeinColor.rgb * (half)(vein * rigid * (_VeinGlow * (0.03 + 0.4 * near) + flash * _FlashGlow));
    emission += _VeinColor.rgb * (half)(cyst * (_VeinGlow * (0.3 + 0.6 * near) + 2.4 * heat + flash * _FlashGlow));
    emission += _VeinColor.rgb * (half)(crease * rigid * (1.0 - bone) * (1.0 - sac) * flash * _FlashGlow * 0.12);

    albedo = lerp(BlightGloomShade(albedo, restWS.z, (half)_BlightGloomFlesh.x), albedo, (half)(sac * 0.45));
    half ash = saturate(_Ash);
    albedo = lerp(albedo, _AshColor.rgb * (half)lerp(0.7, 1.2, fine), ash);
    smoothness = lerp(smoothness, 0.04h, ash);
    emission *= 1.0h - ash;

    surface = (SurfaceData)0;
    surface.albedo = albedo;
    surface.specular = half3(0.0h, 0.0h, 0.0h);
    surface.metallic = 0.0h;
    surface.smoothness = smoothness;
    surface.normalTS = half3(0.0h, 0.0h, 1.0h);
    surface.emission = emission;
    surface.occlusion = (half)(lerp(0.55, 1.0, saturate(lumps * 1.4 + bone * 0.4)) * (1.0 - fold * _CreaseDark * 0.4));
    surface.alpha = 1.0h;
    surface.clearCoatMask = 0.0h;
    surface.clearCoatSmoothness = 0.0h;
}

#endif
