#ifndef TECHDEMO_RUST_GROUND_INPUT_INCLUDED
#define TECHDEMO_RUST_GROUND_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "RustGroundNoise.hlsl"
#include "RustGroundVeins.hlsl"
#include "BlightLife.hlsl"

CBUFFER_START(UnityPerMaterial)
float4 _RustMask_TexelSize;
float4 _RustMaskST;
float4 _Valley;
float4 _Camp;
float4 _Pulse;
float4 _Mouth0;
float4 _Mouth1;
float4 _Mouth2;
float4 _Mouth3;
float4 _CleanseRing;
float4 _CleanseRing1;
float4 _CleanseRing2;
float4 _CleanseRing3;
float4 _CleanseStrength;
float4 _CleanseZMin;
float4 _CleanseZMax;
half4 _GrassColor;
half4 _GrassDryColor;
half4 _GrassDarkColor;
half4 _RustColor;
half4 _RustYoungColor;
half4 _RustDarkColor;
half4 _StainColor;
half4 _DeadColor;
half4 _CharColor;
half4 _IronColor;
half4 _BurnColor;
half4 _EmberColor;
half4 _VeinColor;
half4 _CleanseColor;
half4 _BlightColor;
half4 _BlightDarkColor;
half4 _CrustDeadColor;
float _GrassTiling;
float _RustTiling;
float _DirtTiling;
float _CrackScale;
float _TintScale;
float _VeinWidth;
float _VeinReach;
half _GrassBump;
half _RustBump;
half _DirtBump;
half _GrassSmoothness;
half _RustSmoothness;
half _DeadSmoothness;
half _IronSmoothness;
half _IronMetallic;
half _CrackWidth;
half _EmberPulse;
half _EmberFront;
half _CrustGlow;
half _TrailLength;
half _CharAmount;
half _VeinGlow;
half _CleanseCap;
half _MarginStart;
half _MarginRamp;
half _BlightSmoothness;
half _BlightWet;
half _BurnFlash;
half _StrandAmount;
half _StrandBump;
half _PoreGlow;
half _PoreReach;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
CBUFFER_END

TEXTURE2D(_GrassAlbedo);
SAMPLER(sampler_GrassAlbedo);
TEXTURE2D(_GrassHeight);
TEXTURE2D(_RustAlbedo);
SAMPLER(sampler_RustAlbedo);
TEXTURE2D(_RustHeight);
TEXTURE2D(_RustEmbers);
TEXTURE2D(_DirtAlbedo);
TEXTURE2D(_DirtHeight);
TEXTURE2D(_RustMask);

float4 RustGroundRingCoords(float2 xz, float wobble)
{
    float4 x;
    x.x = distance(xz, _CleanseRing.xy) - _CleanseRing.z;
    x.y = distance(xz, _CleanseRing1.xy) - _CleanseRing1.z;
    x.z = distance(xz, _CleanseRing2.xy) - _CleanseRing2.z;
    x.w = distance(xz, _CleanseRing3.xy) - _CleanseRing3.z;
    return x + wobble;
}

void RustGroundRingVisual(float x, float width, half strength, half lick, half cracks, inout half3 albedo, inout half3 glow, inout half smoothness)
{
    if (strength > 0.001h)
    {
        float scale = clamp(width * 0.45, 0.45, 1.3);
        float reach = (x - (lick - 0.35h) * 2.2 * scale) / scale;
        float sharp = reach > 0.0 ? 5.0 : 1.8;
        half band = (half)exp2(-reach * reach * sharp);
        half trail = (half)(smoothstep(-_TrailLength * scale, -0.6 * scale, x) * (1.0 - smoothstep(-0.6 * scale, 0.4 * scale, x)));
        half scorched = saturate(trail + band) * (half)(1.0 - smoothstep(-0.2 * scale, 0.6 * scale, x));
        albedo = lerp(albedo, _BurnColor.rgb * 0.4h, scorched * strength * 0.85h);
        smoothness *= 1.0h - scorched * strength * 0.8h;
        half heat = band * (0.3h + 0.7h * lick);
        half3 flame = lerp(_CleanseColor.rgb * 0.6h, lerp(_CleanseColor.rgb, half3(1.0h, 0.82h, 0.52h), 0.15h) * 1.15h, (half)smoothstep(0.45, 0.9, heat));
        glow += flame * (heat * 0.85h * strength);
        glow += _CleanseColor.rgb * (0.3h * trail * trail * trail * strength * cracks * (0.45h + 0.55h * lick));
    }
}

half RustGroundPeak(half3 color)
{
    return max(max(color.r, color.g), color.b);
}

float RustGroundStrands(float2 xz, float2 mouthXZ, float drift, float pixel)
{
    float2 offset = xz - mouthXZ;
    float radius = max(length(offset), 0.75);
    float angle = atan2(offset.y, offset.x) * 0.15915494 + 0.5;
    float ring = 6.2831853 * radius;
    float2 coarseUV = float2(angle * 46.0 + drift * 2.4, radius * 0.085 + drift * 0.9);
    float2 fineUV = float2(angle * 118.0 + drift * 5.5, radius * 0.24 + drift * 1.9);
    float coarseWidth = clamp(max(0.19, pixel * 1.4) * 46.0 / ring, 0.035, 0.42);
    float fineWidth = clamp(max(0.09, pixel * 1.4) * 118.0 / ring, 0.03, 0.36);
    float coarse = smoothstep(1.0 - coarseWidth, 1.0 - coarseWidth * 0.2, RustRidgeWrap(coarseUV, 46.0));
    float fine = smoothstep(1.0 - fineWidth, 1.0 - fineWidth * 0.2, RustRidgeWrap(fineUV, 118.0));
    return max(coarse, fine * 0.7);
}

half RustGroundOpen(half rust)
{
    return saturate(1.0h - (rust - 0.25h) * 2.0h);
}

void RustGroundCreep(float2 maskUV, half4 mask, half youth, half gateIn, out half gate, out float reachDistance, out float2 outward)
{
    gate = 0.0h;
    reachDistance = 1.2;
    outward = float2(0.0, 1.0);
    if (gateIn <= 0.001h)
    {
        return;
    }
    float2 ringUV = _RustMaskST.xy * 1.8;
    half4 east = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + float2(ringUV.x, 0.0), 0.0);
    half4 west = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV - float2(ringUV.x, 0.0), 0.0);
    half4 north = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + float2(0.0, ringUV.y), 0.0);
    half4 south = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV - float2(0.0, ringUV.y), 0.0);
    half young = max(max(youth, max(east.a, west.a)), max(north.a, south.a));
    if (young <= 0.02h)
    {
        return;
    }
    float2 diagonalUV = ringUV * 0.7071;
    half northEast = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + diagonalUV, 0.0).r;
    half northWest = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + float2(-diagonalUV.x, diagonalUV.y), 0.0).r;
    half southEast = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + float2(diagonalUV.x, -diagonalUV.y), 0.0).r;
    half southWest = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV - diagonalUV, 0.0).r;
    float2 toward = float2(east.r - west.r, north.r - south.r) + float2(northEast - southWest + southEast - northWest, northEast - southWest + northWest - southEast) * 0.7071;
    float towardLength = length(toward);
    if (towardLength < 0.04)
    {
        return;
    }
    float2 inward = toward / towardLength;
    outward = -inward;
    float2 stepUV = inward * _RustMaskST.xy * 0.45;
    half4 inwardRust = half4(
        SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + stepUV, 0.0).r,
        SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + stepUV * 2.0, 0.0).r,
        SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + stepUV * 3.0, 0.0).r,
        SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + stepUV * 4.0, 0.0).r);
    half4 open = half4(RustGroundOpen(inwardRust.x), RustGroundOpen(inwardRust.y), RustGroundOpen(inwardRust.z), RustGroundOpen(inwardRust.w));
    reachDistance = 0.45 * (0.5 * RustGroundOpen(mask.r) + open.x + open.y + open.z + 0.5 * open.w);
    gate = gateIn * saturate(young * 2.0h) * (half)saturate(towardLength * 3.0);
}

void InitializeRustGroundSurfaceData(float3 positionWS, out SurfaceData outSurfaceData)
{
    float2 xz = positionWS.xz;
    float time = _Pulse.x;
    float2 xzDx = ddx(xz);
    float2 xzDy = ddy(xz);
    float pixel = max(max(length(xzDx), length(xzDy)) * 0.85, 0.0001);

    float macro = RustFbm(xz * _TintScale);
    float broad = RustFbm(xz * 0.13 + 17.7);
    float noiseA = RustFbm(xz * 0.9 + 3.3);
    float noiseB = RustValueNoise(xz * 6.3 + 3.1);
    float edgeNoise = noiseA * 0.7 + noiseB * 0.3;

    float wallGap = abs(frac((xz.y - _Valley.x) / max(_Valley.y, 1.0) + 0.5) - 0.5) * _Valley.y;
    float wallNear = 1.0 - smoothstep(0.0, 2.5, wallGap);
    float2 maskXZ = xz;
    if (wallNear > 0.001)
    {
        maskXZ.y += ((RustFbm(float2(xz.x * 0.45, 7.3)) - 0.5) * 3.2 + (noiseB - 0.5) * 0.4) * wallNear;
    }
    float2 maskUV = maskXZ * _RustMaskST.xy + _RustMaskST.zw;
    float2 outsideUV = max(max(-maskUV, maskUV - 1.0), 0.0);
    float outside = length(outsideUV / max(_RustMaskST.xy, 0.00001));
    half4 mask = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV, 0.0);
    float2 blurStep = _RustMask_TexelSize.xy * 1.6;
    half blurSum = SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + float2(blurStep.x, 0.0), 0.0).r;
    blurSum += SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV - float2(blurStep.x, 0.0), 0.0).r;
    blurSum += SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV + float2(0.0, blurStep.y), 0.0).r;
    blurSum += SAMPLE_TEXTURE2D_LOD(_RustMask, sampler_LinearClamp, maskUV - float2(0.0, blurStep.y), 0.0).r;
    half taken = (half)saturate((outside + (macro - 0.5) * 6.0 - _MarginStart) / max(_MarginRamp, 0.01));
    half raw = max(mask.r * 0.5h + blurSum * 0.125h, taken);
    half depth = (half)saturate((raw - 0.55h) / 0.45h);
    half coverage = saturate(raw * 1.8h);
    half burn = mask.g * (1.0h - taken);
    half life = mask.b * (1.0h - taken);
    half youth = mask.a * (1.0h - taken);

    bool rings = any(_CleanseStrength > 0.001);
    float4 ringX = float4(64.0, 64.0, 64.0, 64.0);
    half4 ringOn = half4(0.0h, 0.0h, 0.0h, 0.0h);
    if (rings)
    {
        ringX = RustGroundRingCoords(xz, (edgeNoise - 0.5) * 1.6);
        float4 zInside = step(_CleanseZMin, maskXZ.yyyy) * step(maskXZ.yyyy, _CleanseZMax);
        ringOn = (half4)(saturate(_CleanseStrength * 4.0) * zInside);
        half4 inside = (half4)(1.0 - smoothstep(-2.4, -0.8, ringX)) * ringOn;
        half ringClear = max(max(inside.x, inside.y), max(inside.z, inside.w));
        coverage *= 1.0h - ringClear;
        depth *= 1.0h - ringClear;
    }

    float regionIndex = clamp(floor((maskXZ.y - _Valley.x) / max(_Valley.y, 1.0)), 0.0, max(_Valley.z - 1.0, 0.0));
    float4 mouth = regionIndex < 0.5 ? _Mouth0 : (regionIndex < 1.5 ? _Mouth1 : (regionIndex < 2.5 ? _Mouth2 : _Mouth3));
    float mouthDistance = distance(xz, mouth.xy);
    float rel = max(mouthDistance - mouth.z, 0.0);
    half alive = (half)saturate(mouth.w);
    float heartPhase = frac(time / max(_Pulse.y, 0.1) - mouthDistance / max(_Pulse.z, 0.1));
    half beat = (half)saturate(BlightHeart(heartPhase));
    half near = (half)(1.0 - smoothstep(0.0, 20.0, rel));
    half thick = (half)saturate(0.3 + (macro - 0.5) * 1.1 + (broad - 0.5) * 0.5 + near * near * 0.8 + (depth - 0.6h) * 0.9h);

    half creepGate;
    float creepDistance;
    float2 creepDir;
    RustGroundCreep(maskUV, mask, youth, alive * (1.0h - taken), creepGate, creepDistance, creepDir);
    half creepLump = 0.0h;
    half creepStrand = 0.0h;
    half creepStain = 0.0h;
    if (creepGate > 0.001h)
    {
        float flow = time * 0.4;
        float phaseA = frac(flow);
        float phaseB = frac(flow + 0.5);
        float lumpA = RustValueNoise((xz - creepDir * (phaseA * 1.0)) * 2.2 + 11.0);
        float lumpB = RustValueNoise((xz - creepDir * (phaseB * 1.0)) * 2.2 + 37.0);
        float lump = lerp(lumpB, lumpA, 1.0 - abs(phaseA * 2.0 - 1.0));
        creepLump = creepGate * (half)smoothstep(0.38, 0.72, lump) * (half)(1.0 - smoothstep(0.1, 0.95, creepDistance)) * (0.85h + 0.15h * beat);

        float2 foot = xz - creepDir * creepDistance;
        float laneNoise = RustValueNoise(foot * 1.7 + 5.7);
        float laneRidge = 1.0 - abs(laneNoise * 2.0 - 1.0);
        float laneHash = RustValueNoise(foot * 0.7 + 19.3);
        float reachNow = lerp(0.7, 1.75, laneHash) * (0.55 + 0.45 * sin(time * 1.9 + laneHash * 23.0));
        float along = saturate(creepDistance / max(reachNow, 0.05));
        float laneEdge = lerp(0.62, 0.9, along);
        float laneAA = clamp(pixel * 4.0, 0.004, 0.08);
        creepStrand = creepGate * (half)smoothstep(laneEdge - laneAA, laneEdge + laneAA, laneRidge) * (half)(1.0 - smoothstep(0.85, 1.0, along));
        creepStain = creepGate * (half)(1.0 - smoothstep(0.15, 1.6, creepDistance)) * 0.85h;
    }

    float3 cells = RustVoronoi(xz / max(_CrackScale, 0.05) + float2(noiseA, noiseB) * 0.35);
    float crackAA = fwidth(cells.y);
    half plate = (half)cells.z;
    half crackLine = (half)(1.0 - smoothstep(_CrackWidth * 0.4 - crackAA, _CrackWidth + crackAA, cells.y));

    float2 warp = float2(RustFbm(xz * 0.31 + 1.7), RustFbm(xz * 0.31 + 9.2)) - 0.5;
    float2 wriggle = float2(sin(time * 0.9 + xz.y * 0.7), cos(time * 0.8 + xz.x * 0.6)) * (0.28 * youth);
    half tendril = (half)smoothstep(0.8, 0.96, RustRidge(xz * 0.95 + warp * 2.4 + wriggle));
    half blot = (half)smoothstep(0.32, 0.72, noiseA);
    float threshold = max(0.9 - 0.4 * blot - 0.7 * max(tendril, crackLine * 0.8h), 0.06);
    float edge = coverage + creepLump * 0.95 + (edgeNoise - 0.5) * 0.08 - threshold;
    float edgeAA = max(fwidth(edge) * 0.75, 0.004);
    half rust = (half)smoothstep(-edgeAA, edgeAA, edge);

    float2 grassUV = xz * _GrassTiling;
    half3 grassNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_GrassHeight, sampler_GrassAlbedo, grassUV), _GrassBump);
    half3 grassMean = max(SAMPLE_TEXTURE2D_LOD(_GrassAlbedo, sampler_GrassAlbedo, float2(0.5, 0.5), 16.0).rgb, half3(0.01h, 0.01h, 0.01h));
    half3 grassA = SAMPLE_TEXTURE2D(_GrassAlbedo, sampler_GrassAlbedo, grassUV).rgb;
    float2 grassUV2 = float2(grassUV.x * 0.8 - grassUV.y * 0.6, grassUV.x * 0.6 + grassUV.y * 0.8) * 0.63 + 0.37;
    half3 grassB = SAMPLE_TEXTURE2D(_GrassAlbedo, sampler_GrassAlbedo, grassUV2).rgb;
    half grassSwap = (half)smoothstep(0.3, 0.7, RustValueNoise(xz * 0.19 + 5.3));
    half3 grassDetail = lerp(grassA, grassB, grassSwap) / grassMean;
    half dryness = (half)smoothstep(0.38, 0.78, macro);
    half darkness = (half)smoothstep(0.5, 0.15, RustValueNoise(xz * _TintScale * 2.7 + 11.0));
    half3 grassTint = lerp(_GrassColor.rgb, _GrassDryColor.rgb, dryness);
    grassTint = lerp(grassTint, _GrassDarkColor.rgb, darkness * 0.6h);
    half3 grassAlbedo = grassDetail * grassTint * (0.9h + 0.2h * (half)noiseB);

    float2 rustUV = xz * _RustTiling;
    half3 rustMean = max(SAMPLE_TEXTURE2D_LOD(_RustAlbedo, sampler_RustAlbedo, float2(0.5, 0.5), 16.0).rgb, half3(0.01h, 0.01h, 0.01h));
    half3 rustA = SAMPLE_TEXTURE2D(_RustAlbedo, sampler_RustAlbedo, rustUV).rgb;
    float2 rustUV2 = float2(rustUV.x * 0.6 + rustUV.y * 0.8, rustUV.y * 0.6 - rustUV.x * 0.8) * 0.71 + 0.53;
    half3 rustB = SAMPLE_TEXTURE2D(_RustAlbedo, sampler_RustAlbedo, rustUV2).rgb;
    half rustSwap = (half)smoothstep(0.35, 0.65, RustValueNoise(xz * 0.13 + 9.7));
    half3 rustDetail = lerp(rustA, rustB, rustSwap) / rustMean;
    half3 rustNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_RustHeight, sampler_RustAlbedo, rustUV), _RustBump);
    half crackTex = SAMPLE_TEXTURE2D(_RustEmbers, sampler_RustAlbedo, rustUV).r;
    half rustHeight = saturate(0.5h + (dot(rustDetail, half3(0.5h, 0.35h, 0.15h)) - 1.0h) * 0.6h);

    float2 dirtUV = xz * _DirtTiling + float2(0.37, 0.11);
    half3 dirtMean = max(SAMPLE_TEXTURE2D_LOD(_DirtAlbedo, sampler_RustAlbedo, float2(0.5, 0.5), 16.0).rgb, half3(0.01h, 0.01h, 0.01h));
    half3 dirtDetail = SAMPLE_TEXTURE2D(_DirtAlbedo, sampler_RustAlbedo, dirtUV).rgb / dirtMean;
    half3 dirtNormal = UnpackNormalScale(SAMPLE_TEXTURE2D(_DirtHeight, sampler_RustAlbedo, dirtUV), _DirtBump);
    half mudTex = SAMPLE_TEXTURE2D(_RustEmbers, sampler_RustAlbedo, xz * 0.55 + float2(0.21, 0.67)).r;
    half dirtLuma = dot(dirtDetail, half3(0.33h, 0.34h, 0.33h));

    half3 dead = lerp(dirtDetail, dirtLuma.xxx, 0.45h) * _DeadColor.rgb * lerp(0.82h, 1.12h, (half)macro);
    half mud = saturate(mudTex * 1.5h) * (half)smoothstep(0.3, 0.6, RustValueNoise(xz * 0.4 + 5.5));
    dead *= 1.0h - mud * 0.6h;
    half charPatch = (half)smoothstep(0.58, 0.74, RustFbm(xz * 0.05 + 41.7)) * _CharAmount;
    half3 soot = _CharColor.rgb * lerp(0.6h, 1.4h, saturate(dirtLuma));

    half crackFade = (half)smoothstep(0.28, 0.55, RustValueNoise(xz * 0.65 + 7.7));
    half crackV = crackLine * crackFade * (half)smoothstep(0.15, 0.6, thick);
    half crackT = saturate(crackTex * 1.4h);
    half crack = max(crackV, crackT * (0.35h + 0.65h * thick));
    half3 crust = rustDetail * lerp(_RustYoungColor.rgb, _RustColor.rgb, thick);
    crust *= lerp(0.84h, 1.14h, plate) * lerp(0.85h, 1.15h, (half)macro);
    half age = thick * (half)smoothstep(0.4, 0.78, RustFbm(xz * 0.31 + 3.3));
    half emberNear = alive * (half)(1.0 - smoothstep(2.5, 5.5, rel));
    crust = lerp(crust, _RustDarkColor.rgb, age * 0.45h);
    crust = lerp(crust, lerp(_BlightDarkColor.rgb, _RustDarkColor.rgb, emberNear), saturate(crack * 0.9h));
    half3 stained = dead * _StainColor.rgb * (1.0h - crackLine * 0.45h);
    half flakes = (half)smoothstep(0.25, 0.55, thick + (rustHeight - 0.5h) * 0.5h + (blot - 0.5h) * 0.35h);
    half3 rustAlbedo = lerp(stained, crust, flakes);
    half3 rustN = normalize(lerp(dirtNormal, rustNormal, flakes));

    RustVeinSample vein = RustVeinEmpty();
    half veinCover = (half)smoothstep(0.42, 0.72, coverage) * (0.4h + 0.6h * rust);
    if (veinCover > 0.01h)
    {
        vein = RustGroundVeins(xz, mouth, pixel, _VeinWidth, _VeinReach);
    }
    half veinMask = vein.mask * veinCover;
    half veinSoak = vein.soak * veinCover;
    half veinHalo = vein.halo * veinCover;

    half nearMouth = (half)exp(-rel / 9.0);
    half closeMouth = (half)exp(-rel / 2.4);
    float blightField = RustFbm(xz * 0.075 + 23.1);
    half living = saturate(nearMouth * 1.5h + veinHalo * 0.8h + (half)smoothstep(0.42, 0.7, blightField) * 0.7h + tendril * veinHalo * 0.5h);
    living *= (half)smoothstep(0.15, 0.55, thick + 0.25h);
    float dryField = RustFbm(xz * 0.11 + 51.3);
    half dry = (half)smoothstep(6.0, 24.0, rel) * (half)smoothstep(0.38, 0.66, dryField) * (1.0h - living * 0.75h);

    float drift = (RustFbm(xz * 0.09 + 5.1) - 0.5) * 2.0;
    float strand = RustGroundStrands(xz, mouth.xy, drift, pixel);
    float strandX = RustGroundStrands(xz + float2(0.07, 0.0), mouth.xy, drift, pixel);
    float strandZ = RustGroundStrands(xz + float2(0.0, 0.07), mouth.xy, drift, pixel);
    half strandDensity = saturate(0.3h + nearMouth * 0.9h + veinHalo * 0.6h + living * 0.35h) * _StrandAmount;
    half branch = tendril * veinHalo;
    half strands = saturate(max((half)strand * strandDensity, branch * 0.9h)) * rust;
    float2 strandSlope = float2(strandX - strand, strandZ - strand) / 0.07 * strandDensity;

    half3 skin = _BlightColor.rgb * lerp(0.72h, 1.22h, (half)noiseA) * lerp(0.86h, 1.12h, rustHeight) * lerp(0.9h, 1.1h, plate);
    skin = lerp(skin, _BlightDarkColor.rgb, crackLine * 0.7h);
    half3 deadCrust = _CrustDeadColor.rgb * lerp(0.78h, 1.12h, (half)noiseB) * lerp(0.88h, 1.1h, plate) * lerp(0.9h, 1.08h, (half)macro);
    deadCrust = lerp(deadCrust, _BlightDarkColor.rgb, crackLine * 0.9h);
    rustAlbedo = lerp(rustAlbedo, deadCrust, dry);
    rustAlbedo = lerp(rustAlbedo, skin, living);
    rustAlbedo = lerp(rustAlbedo, soot, charPatch * 0.6h * (1.0h - living * 0.6h));
    dead = lerp(dead, soot * 1.15h, charPatch * 0.7h);

    float campEdge = distance(xz, _Camp.xy) - _Camp.z + (edgeNoise - 0.5) * 1.2;
    half scorch = (half)(smoothstep(-2.0, -0.7, campEdge) * (1.0 - smoothstep(0.5, 1.9, campEdge)));
    rustAlbedo = lerp(rustAlbedo, soot * 0.8h, scorch * 0.55h);
    rustAlbedo = lerp(rustAlbedo, _BlightDarkColor.rgb, veinSoak * 0.6h + strands * 0.85h);

    float ashNoise = RustFbm(xz * 0.9 + 17.0);
    half burnMask = (half)smoothstep(0.06, 0.42, burn + (ashNoise - 0.5) * 0.3);
    half charred = (half)smoothstep(0.45, 0.85, burn + (noiseA - 0.5) * 0.2);
    half3 ash = _BurnColor.rgb * lerp(0.6h, 1.35h, (half)ashNoise);
    half3 burnt = lerp(dead * 0.55h, ash, charred);
    half grassMask = (half)smoothstep(0.25, 0.75, life + (noiseA - 0.5) * 0.45);
    half3 ground = lerp(dead, grassAlbedo, grassMask);
    ground = lerp(ground, soot * 1.1h, scorch * 0.75h * (1.0h - grassMask * 0.6h));
    ground = lerp(ground, burnt, burnMask);
    half3 groundNormal = normalize(lerp(dirtNormal, grassNormal, grassMask));
    half groundSmoothness = lerp(_DeadSmoothness, _GrassSmoothness, grassMask) * (1.0h - burnMask * 0.6h);

    half crustSmooth = lerp(_RustSmoothness * (1.0h - crack * 0.6h), _DeadSmoothness * 0.5h, dry);
    crustSmooth = lerp(crustSmooth, _BlightSmoothness * (1.0h - crackLine * 0.5h), living);
    half3 albedo = lerp(ground, rustAlbedo, rust);
    half3 crustNormal = half3(rustN.xy * (1.0h - living * 0.35h) - (half2)strandSlope * (_StrandBump * rust), rustN.z);
    half3 normalTS = normalize(lerp(groundNormal, crustNormal, rust));
    half smoothness = lerp(groundSmoothness, crustSmooth, rust);
    half metallic = 0.0h;
    half occlusion = (1.0h - crack * rust * flakes * 0.5h) * (1.0h - strands * 0.3h);

    half creepOpen = 1.0h - rust;
    half3 youngSkin = _BlightDarkColor.rgb * lerp(0.55h, 1.15h, (half)noiseB) * lerp(0.85h, 1.1h, plate);
    albedo = lerp(albedo, albedo * 0.32h + _BlightDarkColor.rgb * 0.3h, creepStain * creepOpen);
    albedo = lerp(albedo, _BlightDarkColor.rgb * 0.4h, creepStrand * creepOpen * 0.96h);
    albedo = lerp(albedo, youngSkin, youth * rust * 0.85h);
    smoothness *= 1.0h - (creepStain * 0.5h + creepStrand * 0.7h) * creepOpen;
    occlusion *= 1.0h - creepStrand * creepOpen * 0.35h;

    half3 iron = _IronColor.rgb * lerp(0.8h, 1.25h, (half)noiseB);
    iron = lerp(iron, _BlightDarkColor.rgb, (half)smoothstep(0.55, 0.85, noiseA) * 0.5h);
    albedo = lerp(albedo, iron, veinMask);
    normalTS = normalize(half3(normalTS.xy * (1.0h - veinMask * 0.4h) + vein.slope * veinCover * 0.6h, normalTS.z));
    metallic = _IronMetallic * veinMask;
    smoothness = lerp(smoothness, _IronSmoothness, veinMask);
    occlusion *= 1.0h - veinSoak * 0.25h;

    half breath = (half)(0.78 + 0.22 * BlightBreath(positionWS, time));
    half wetSkin = living * rust * (half)smoothstep(0.35, 0.75, noiseA) * (1.0h - crackLine * 0.6h) * (1.0h - veinMask) * breath;
    smoothness = lerp(smoothness, _BlightWet, wetSkin * 0.5h);
    half growRim = max(youth, creepGate * 0.8h) * rust * (half)saturate(1.0 - edge / 0.5) * (1.0h - veinMask);
    half knobs = growRim * (half)smoothstep(0.45, 0.8, RustValueNoise(xz * 4.2 + 3.7));
    albedo = lerp(albedo, _BlightDarkColor.rgb * 0.5h, saturate(growRim * 0.7h + knobs * 0.5h));
    smoothness = lerp(smoothness, _BlightSmoothness, growRim * 0.6h);
    occlusion *= 1.0h - knobs * 0.35h;
    half gloom = (half)BlightGloom(xz.y);
    albedo = BlightGloomShade(albedo, xz.y, (half)_BlightGloomTint.w);

    half flicker = (half)(0.8 + 0.4 * RustValueNoise(xz * 0.85 + time * 0.35));

    float2 poreGrid = xz * 1.7;
    float2 poreCell = floor(poreGrid);
    float2 poreHash = RustHash22(poreCell + 71.0);
    float poreDistance = length(poreGrid - poreCell - 0.25 - poreHash * 0.5);
    half poreZone = alive * saturate(closeMouth * 1.3h + nearMouth * 0.2h + veinHalo * (half)exp(-rel / _PoreReach) * 0.6h);
    half poreChance = lerp(0.0005h, 0.05h + 0.05h * gloom, poreZone);
    half poreOn = (half)step(1.0 - poreChance, RustHash21(poreCell + 13.0));
    float poreSize = lerp(0.05, 0.1, poreHash.y) * (0.55 + 0.45 * poreZone);
    half poreCore = (half)smoothstep(poreSize, poreSize * 0.15, poreDistance);
    half poreBed = saturate(crackLine * 1.4h + (half)veinSoak * 0.8h + 0.12h);
    half poreBeat = (half)(0.25 + 0.75 * beat);
    half pore = poreCore * poreOn * poreBed * rust * poreBeat * (0.45h + 0.55h * saturate(poreZone * 2.0h));

    half rimGlow = closeMouth * rust * emberNear * (0.2h + 0.8h * beat) * crackLine * (0.35h + 0.65h * crackFade) * 0.2h;
    half front = (half)saturate(1.0 - edge / 0.05) * rust * (1.0h - veinMask) * saturate(youth * 2.0h);
    half youthGlow = youth * rust * (half)saturate(1.0 - edge / 0.15) * alive;

    float2 speckGrid = xz * 2.5;
    float2 speckCell = floor(speckGrid);
    float2 speckHash = RustHash22(speckCell + 19.0);
    float speckDistance = length(speckGrid - speckCell - 0.3 - speckHash * 0.4);
    float speckCluster = RustValueNoise(xz * 0.7 + 31.0);
    half speckOn = (half)step(lerp(0.97, 0.7, speckCluster), RustHash21(speckCell + 7.0));
    float speckSize = lerp(0.06, 0.17, speckHash.y);
    half speckTwinkle = (half)(0.55 + 0.45 * sin(time * (1.3 + 2.2 * speckHash.x) + speckHash.y * 40.0));
    half speckHeat = max((half)smoothstep(0.55, 1.0, burn) * (1.0h - rust), scorch * 0.15h);
    half specks = (half)smoothstep(speckSize, speckSize * 0.25, speckDistance) * speckOn * speckTwinkle * (half)(0.4 + 0.6 * speckHash.x) * speckHeat;

    half3 poreColor = lerp(_EmberColor.rgb, _EmberColor.rgb * half3(1.1h, 1.35h, 1.5h), poreCore * poreCore);
    half3 emission = poreColor * (pore * _PoreGlow * 1.3h * flicker);
    emission += _EmberColor.rgb * ((rimGlow + front * _EmberFront * 0.6h * (0.25h + 0.75h * nearMouth) + youthGlow * 0.06h + specks * 1.1h) * flicker);

    half veinNear = alive * (half)(1.0 - smoothstep(1.5, 4.5, rel));
    half veinHeat = veinNear * (half)exp(-rel / 3.0) * (0.12h + 0.88h * beat);
    half breaks = (half)smoothstep(0.3, 0.62, RustValueNoise(xz * 0.8 + 13.0));
    emission += _VeinColor.rgb * (veinCover * veinHeat * _VeinGlow * vein.core * breaks);
    half bead = beat * beat;
    emission += _VeinColor.rgb * (veinCover * vein.core * veinNear * bead * (half)exp(-rel / 6.0) * 0.3h);
    half fireFlash = (half)BlightFireFlash(xz, time, max(_BlightSense.w, 0.5)) * (0.2h + 0.8h * nearMouth);
    emission += _VeinColor.rgb * ((veinCover * vein.core + crackLine * rust * 0.3h) * fireFlash * _BurnFlash);

    if (rings)
    {
        half lick = (half)RustFbm(xz * 1.9 + float2(time * 2.6, -time * 2.0));
        half bed = max(crackLine, (half)smoothstep(0.62, 0.9, noiseB));
        half3 ringGlow = half3(0.0h, 0.0h, 0.0h);
        RustGroundRingVisual(ringX.x, _CleanseRing.w, ringOn.x, lick, bed, albedo, ringGlow, smoothness);
        RustGroundRingVisual(ringX.y, _CleanseRing1.w, ringOn.y, lick, bed, albedo, ringGlow, smoothness);
        RustGroundRingVisual(ringX.z, _CleanseRing2.w, ringOn.z, lick, bed, albedo, ringGlow, smoothness);
        RustGroundRingVisual(ringX.w, _CleanseRing3.w, ringOn.w, lick, bed, albedo, ringGlow, smoothness);
        half ringPeak = RustGroundPeak(ringGlow);
        ringGlow *= _CleanseCap / max(max(_CleanseCap, ringPeak), 0.0001h);
        emission = emission * (1.0h - saturate(ringPeak / max(_CleanseCap, 0.1h)) * 0.75h) + ringGlow;
    }
    emission *= 2.2h / max(2.2h, RustGroundPeak(emission));

    outSurfaceData.albedo = albedo;
    outSurfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    outSurfaceData.metallic = metallic;
    outSurfaceData.smoothness = smoothness;
    outSurfaceData.normalTS = normalTS;
    outSurfaceData.emission = emission;
    outSurfaceData.occlusion = occlusion;
    outSurfaceData.alpha = 1.0h;
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
