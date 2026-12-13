#ifndef PATRICKGAMEDEV_OCCLUDER_FADE_INCLUDED
#define PATRICKGAMEDEV_OCCLUDER_FADE_INCLUDED
#define UNIVERSAL_PIPELINE_LODCROSSFADE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4 _OccluderFadeFocus;
float4 _OccluderFadeShape;

float OccluderFadeStep(float edge0, float edge1, float x)
{
    if (edge1 - edge0 <= 0.0001)
    {
        return step(edge1, x);
    }
    return smoothstep(edge0, edge1, x);
}

half OccluderFadeAmount(float3 positionWS)
{
    if (_OccluderFadeShape.x <= 0.001)
    {
        return 0.0h;
    }
    float3 toFocus = _OccluderFadeFocus.xyz - _WorldSpaceCameraPos;
    float focusDistance = length(toFocus);
    if (focusDistance < 0.5)
    {
        return 0.0h;
    }
    float3 axis = toFocus / focusDistance;
    float3 offset = positionWS - _WorldSpaceCameraPos;
    float along = dot(offset, axis);
    if (along < 0.0)
    {
        return 0.0h;
    }
    float aside = length(offset - axis * along);
    float radius = _OccluderFadeFocus.w * saturate(along / focusDistance);
    float inside = 1.0 - OccluderFadeStep(radius * _OccluderFadeShape.z, radius, aside);
    float front = 1.0 - OccluderFadeStep(focusDistance - _OccluderFadeShape.w * 2.0, focusDistance - _OccluderFadeShape.w, along);
    return (half)(inside * front * _OccluderFadeShape.x);
}

void OccluderFadeClip(float4 positionCS)
{
    if (_OccluderFadeShape.x <= 0.001)
    {
        return;
    }
    float2 screenUV = positionCS.xy / _ScaledScreenParams.xy;
    float deviceDepth = positionCS.z;
#if !UNITY_REVERSED_Z
    deviceDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, deviceDepth);
#endif
    float3 positionWS = ComputeWorldSpacePosition(screenUV, deviceDepth, UNITY_MATRIX_I_VP);
    half fade = OccluderFadeAmount(positionWS) * (half)_OccluderFadeShape.y;
    float noise = frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))));
    clip(noise - fade);
}

void LODFadeCrossFade(float4 positionCS)
{
    OccluderFadeClip(positionCS);
}

#endif
