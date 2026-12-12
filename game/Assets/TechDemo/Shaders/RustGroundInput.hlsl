#ifndef TECHDEMO_RUST_GROUND_INPUT_INCLUDED
#define TECHDEMO_RUST_GROUND_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "RustGroundNoise.hlsl"

CBUFFER_START(UnityPerMaterial)
float4 _GrassHeight_TexelSize;
float4 _RustHeight_TexelSize;
float4 _RustMask_TexelSize;
float4 _RustMaskST;
float4 _CleanseRing;
float4 _CleanseRing1;
float4 _CleanseRing2;
float4 _CleanseRing3;
float4 _CleanseStrength;
half4 _GrassColor;
half4 _GrassDryColor;
half4 _GrassDarkColor;
half4 _RustColor;
half4 _RustYoungColor;
half4 _RustDarkColor;
half4 _RimColor;
half4 _BurnColor;
half4 _EmberColor;
half4 _CleanseColor;
float _GrassTiling;
float _RustTiling;
float _CrackScale;
float _TintScale;
half _GrassHeightMode;
half _RustHeightMode;
half _GrassBump;
half _RustBump;
half _GrassSmoothness;
half _RustSmoothness;
half _Threshold;
half _EdgeNoise;
half _EdgeHeight;
half _RimWidth;
half _CrackWidth;
half _EmberPulse;
half _EmberFront;
half _TrailLength;
half _MarginRust;
half _MarginStart;
half _MarginRamp;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
CBUFFER_END

TEXTURE2D(_GrassAlbedo);
SAMPLER(sampler_GrassAlbedo);
TEXTURE2D(_GrassHeight);
TEXTURE2D(_RustAlbedo);
SAMPLER(sampler_RustAlbedo);
TEXTURE2D(_RustHeight);
TEXTURE2D(_RustEmbers);
TEXTURE2D(_RustMask);

half3 RustGroundLayerNormal(TEXTURE2D_PARAM(heightMap, heightSampler), float2 uv, float4 texelSize, half mode, half strength, out half height)
{
    float2 uvDx = ddx(uv);
    float2 uvDy = ddy(uv);
    half3 normalTS;
    if (mode > 1.5h)
    {
        half4 packedNormal = SAMPLE_TEXTURE2D_GRAD(heightMap, heightSampler, uv, uvDx, uvDy);
        normalTS = UnpackNormalScale(packedNormal, strength);
        height = 0.5h;
    }
    else
    {
        float2 delta = max(abs(uvDx) + abs(uvDy), texelSize.xy);
        half h0 = SAMPLE_TEXTURE2D_GRAD(heightMap, heightSampler, uv, uvDx, uvDy).r;
        half hx = SAMPLE_TEXTURE2D_GRAD(heightMap, heightSampler, uv + float2(delta.x, 0.0), uvDx, uvDy).r;
        half hz = SAMPLE_TEXTURE2D_GRAD(heightMap, heightSampler, uv + float2(0.0, delta.y), uvDx, uvDy).r;
        if (mode > 0.5h)
        {
            h0 = sqrt(h0);
            hx = sqrt(hx);
            hz = sqrt(hz);
        }
        float2 texels = max(delta * texelSize.zw, 1.0);
        half2 slope = half2(h0 - hx, h0 - hz) / (half2)texels;
        normalTS = normalize(half3(slope * strength * 8.0h, 1.0h));
        height = h0;
    }
    return normalTS;
}

float4 RustGroundRingCoords(float2 xz, float wobble)
{
    float4 x;
    x.x = (distance(xz, _CleanseRing.xy) - _CleanseRing.z) / max(_CleanseRing.w, 0.05);
    x.y = (distance(xz, _CleanseRing1.xy) - _CleanseRing1.z) / max(_CleanseRing1.w, 0.05);
    x.z = (distance(xz, _CleanseRing2.xy) - _CleanseRing2.z) / max(_CleanseRing2.w, 0.05);
    x.w = (distance(xz, _CleanseRing3.xy) - _CleanseRing3.z) / max(_CleanseRing3.w, 0.05);
    return x + wobble;
}

void RustGroundRingVisual(float x, half strength, half lick, inout half3 albedo, inout half3 emission, inout half smoothness)
{
    if (strength > 0.001h)
    {
        half band = (half)exp2(-x * x * 3.0);
        half core = (half)exp2(-x * x * 14.0);
        half trail = (half)(smoothstep(-_TrailLength, -0.4, x) * (1.0 - smoothstep(-0.4, 0.5, x)));
        half tongues = saturate(lick * 1.6h - 0.3h);
        albedo = lerp(albedo, _BurnColor.rgb * 0.5h, trail * strength * 0.85h);
        smoothness *= 1.0h - trail * strength * 0.8h;
        emission += _CleanseColor.rgb * ((band * (0.3h + 0.9h * tongues) + core * 0.6h) * strength);
        emission += _EmberColor.rgb * (trail * trail * strength * (0.2h + 0.6h * lick));
    }
}

void InitializeRustGroundSurfaceData(float3 positionWS, out SurfaceData outSurfaceData)
{
    float2 xz = positionWS.xz;
    float time = _Time.y;

    float macro = RustFbm(xz * _TintScale);
    float noiseA = RustFbm(xz * 2.3);
    float noiseB = RustValueNoise(xz * 6.3 + 3.1);
    float edgeNoise = noiseA * 0.7 + noiseB * 0.3;

    float2 maskUV = xz * _RustMaskST.xy + _RustMaskST.zw;
    float2 outsideUV = max(max(-maskUV, maskUV - 1.0), 0.0);
    float outside = length(outsideUV / max(_RustMaskST.xy, 1e-5));
    half2 maskSample = SAMPLE_TEXTURE2D(_RustMask, sampler_LinearClamp, maskUV).rg;
    float2 blurStep = _RustMask_TexelSize.xy * 1.75;
    half blurSum = SAMPLE_TEXTURE2D(_RustMask, sampler_LinearClamp, maskUV + float2(blurStep.x, 0.0)).r;
    blurSum += SAMPLE_TEXTURE2D(_RustMask, sampler_LinearClamp, maskUV - float2(blurStep.x, 0.0)).r;
    blurSum += SAMPLE_TEXTURE2D(_RustMask, sampler_LinearClamp, maskUV + float2(0.0, blurStep.y)).r;
    blurSum += SAMPLE_TEXTURE2D(_RustMask, sampler_LinearClamp, maskUV - float2(0.0, blurStep.y)).r;

    half insideFade = (half)saturate(1.0 - outside * 0.5);
    half maskRust = maskSample.r * insideFade;
    half maskBlur = blurSum * 0.25h * insideFade;
    half burn = maskSample.g * insideFade;

    bool rings = any(_CleanseStrength > 0.001);
    float4 ringX = float4(64.0, 64.0, 64.0, 64.0);
    if (rings)
    {
        ringX = RustGroundRingCoords(xz, (edgeNoise - 0.5) * 0.7);
        half4 inside = (half4)((1.0 - smoothstep(-1.4, -0.45, ringX)) * saturate(_CleanseStrength * 4.0));
        half ringClear = max(max(inside.x, inside.y), max(inside.z, inside.w));
        maskRust *= 1.0h - ringClear;
        maskBlur *= 1.0h - ringClear;
    }

    half margin = (half)(saturate((outside + (macro - 0.5) * 7.0 - _MarginStart) / max(_MarginRamp, 0.01)) * _MarginRust);
    half rustField = max(maskRust, margin);
    half blurField = max(maskBlur, margin);

    float2 grassUV = xz * _GrassTiling;
    half grassHeight;
    half3 grassNormal = RustGroundLayerNormal(TEXTURE2D_ARGS(_GrassHeight, sampler_GrassAlbedo), grassUV, _GrassHeight_TexelSize, _GrassHeightMode, _GrassBump, grassHeight);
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
    half3 grassAlbedo = grassDetail * grassTint * ((0.9h + 0.2h * (half)noiseB) * lerp(0.85h, 1.08h, grassHeight));

    float2 rustUV = xz * _RustTiling;
    half rustHeight;
    half3 rustNormal = RustGroundLayerNormal(TEXTURE2D_ARGS(_RustHeight, sampler_RustAlbedo), rustUV, _RustHeight_TexelSize, _RustHeightMode, _RustBump, rustHeight);
    half3 rustMean = max(SAMPLE_TEXTURE2D_LOD(_RustAlbedo, sampler_RustAlbedo, float2(0.5, 0.5), 16.0).rgb, half3(0.01h, 0.01h, 0.01h));
    half3 rustA = SAMPLE_TEXTURE2D(_RustAlbedo, sampler_RustAlbedo, rustUV).rgb;
    float2 rustUV2 = float2(rustUV.x * 0.6 + rustUV.y * 0.8, rustUV.y * 0.6 - rustUV.x * 0.8) * 0.71 + 0.53;
    half3 rustB = SAMPLE_TEXTURE2D(_RustAlbedo, sampler_RustAlbedo, rustUV2).rgb;
    half rustSwap = (half)smoothstep(0.35, 0.65, RustValueNoise(xz * 0.13 + 9.7));
    half3 rustDetail = lerp(rustA, rustB, rustSwap) / rustMean;
    half crackTex = SAMPLE_TEXTURE2D(_RustEmbers, sampler_RustAlbedo, rustUV).r;
    half detailLuma = dot(rustDetail, half3(0.5h, 0.35h, 0.15h));
    rustHeight = _RustHeightMode > 1.5h ? saturate(0.5h + (detailLuma - 1.0h) * 0.6h) : rustHeight;

    float edge = rustField + (rustHeight - 0.5) * _EdgeHeight + (edgeNoise - 0.5) * _EdgeNoise - _Threshold;
    float edgeAA = max(fwidth(edge) * 0.75, 0.004);
    half rust = (half)smoothstep(-edgeAA, edgeAA, edge);
    half thick = (half)saturate((rustField - 0.5) * 2.0);
    half rim = (half)saturate((blurField + (edgeNoise - 0.5) * 0.12 - 0.03) / max(_RimWidth, 0.01)) * (1.0h - rust);

    float3 cells = RustVoronoi(xz / max(_CrackScale, 0.05) + float2(noiseA, noiseB) * 0.35);
    float crackAA = fwidth(cells.y);
    half plate = (half)cells.z;
    half crackLine = 1.0h - (half)smoothstep(_CrackWidth * 0.4 - crackAA, _CrackWidth + crackAA, cells.y);
    half crackFade = (half)smoothstep(0.28, 0.55, RustValueNoise(xz * 0.65 + 7.7));
    half crackV = crackLine * crackFade * (half)smoothstep(0.05, 0.55, thick);
    half crackT = (half)saturate(crackTex * 1.4h);
    half crack = max(crackV, crackT * (0.35h + 0.65h * thick));

    half3 rustAlbedo = rustDetail * lerp(_RustYoungColor.rgb, _RustColor.rgb, thick);
    rustAlbedo *= lerp(0.84h, 1.14h, plate) * lerp(0.85h, 1.15h, (half)macro);
    half age = thick * (half)smoothstep(0.4, 0.78, RustFbm(xz * 0.31 + 3.3));
    half blackening = saturate(crack * 0.9h + age * 0.7h);
    rustAlbedo = lerp(rustAlbedo, _RustDarkColor.rgb, blackening);
    half edgeBand = (half)saturate(1.0 - edge / 0.12) * rust;
    rustAlbedo = lerp(rustAlbedo, _RimColor.rgb, edgeBand * 0.5h);

    float ashNoise = RustFbm(xz * 0.9 + 17.0);
    half3 scorched = _RimColor.rgb * lerp(0.75h, 1.25h, (half)noiseA);
    grassAlbedo = lerp(grassAlbedo, scorched, rim * 0.9h);
    half burnMask = (half)smoothstep(0.06, 0.42, burn + (ashNoise - 0.5) * 0.3);
    half charred = (half)smoothstep(0.45, 0.85, burn + (noiseA - 0.5) * 0.2);
    half3 ash = _BurnColor.rgb * lerp(0.6h, 1.35h, (half)ashNoise);
    half3 singed = grassAlbedo * half3(0.45h, 0.36h, 0.3h);
    grassAlbedo = lerp(grassAlbedo, lerp(singed, ash, charred), burnMask);

    half3 albedo = lerp(grassAlbedo, rustAlbedo, rust);
    half3 normalTS = normalize(lerp(grassNormal, rustNormal, rust));
    half smoothness = lerp(_GrassSmoothness, _RustSmoothness * (1.0h - crack * 0.6h), rust) * (1.0h - burnMask * 0.6h);
    half occlusion = 1.0h - crack * rust * 0.5h - rim * 0.2h;

    half heat = (half)smoothstep(0.32, 0.72, RustFbm(xz * 0.085 + float2(time * 0.011, -time * 0.008)));
    half breathe = (half)(0.5 + 0.5 * sin(time * _EmberPulse + macro * 11.0 + noiseA * 3.0));
    half flicker = (half)(0.8 + 0.4 * RustValueNoise(xz * 0.85 + time * 0.35));
    half glowLines = max(crackV * 0.85h, crackT * crackT * 0.75h);
    half embers = glowLines * thick * rust * (0.2h + 0.8h * heat) * (0.35h + 0.65h * breathe);
    half front = (half)saturate(1.0 - edge / 0.06) * rust * (1.0h - thick);
    float2 speckGrid = xz * 2.5;
    float2 speckCell = floor(speckGrid);
    float2 speckHash = RustHash22(speckCell + 19.0);
    float speckDistance = length(speckGrid - speckCell - 0.3 - speckHash * 0.4);
    float speckCluster = RustValueNoise(xz * 0.7 + 31.0);
    half speckOn = (half)step(lerp(0.97, 0.7, speckCluster), RustHash21(speckCell + 7.0));
    float speckSize = lerp(0.06, 0.17, speckHash.y);
    half speckTwinkle = (half)(0.55 + 0.45 * sin(time * (1.3 + 2.2 * speckHash.x) + speckHash.y * 40.0));
    half specks = (half)smoothstep(speckSize, speckSize * 0.25, speckDistance) * speckOn * speckTwinkle * (half)(0.4 + 0.6 * speckHash.x) * (half)smoothstep(0.55, 1.0, burn) * (1.0h - rust);
    half3 emission = _EmberColor.rgb * ((embers + front * _EmberFront + specks * 1.1h) * flicker);

    if (rings)
    {
        half lick = (half)RustFbm(xz * 1.9 + float2(time * 2.6, -time * 2.0));
        RustGroundRingVisual(ringX.x, (half)_CleanseStrength.x, lick, albedo, emission, smoothness);
        RustGroundRingVisual(ringX.y, (half)_CleanseStrength.y, lick, albedo, emission, smoothness);
        RustGroundRingVisual(ringX.z, (half)_CleanseStrength.z, lick, albedo, emission, smoothness);
        RustGroundRingVisual(ringX.w, (half)_CleanseStrength.w, lick, albedo, emission, smoothness);
    }

    outSurfaceData.albedo = albedo;
    outSurfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    outSurfaceData.metallic = 0.0h;
    outSurfaceData.smoothness = smoothness;
    outSurfaceData.normalTS = normalTS;
    outSurfaceData.emission = emission;
    outSurfaceData.occlusion = occlusion;
    outSurfaceData.alpha = 1.0h;
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
