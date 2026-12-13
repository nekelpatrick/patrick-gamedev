#ifndef TECHDEMO_PROP_FADE_INCLUDED
#define TECHDEMO_PROP_FADE_INCLUDED
#define UNIVERSAL_PIPELINE_LODCROSSFADE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4 _TD_PropFadeFocus;
float4 _TD_PropFadeShape;

half TechDemoPropFadeAmount(float3 positionWS)
{
    float3 toFocus = _TD_PropFadeFocus.xyz - _WorldSpaceCameraPos;
    float focusDistance = length(toFocus);
    if (_TD_PropFadeShape.x <= 0.001 || focusDistance < 0.5)
    {
        return 0.0h;
    }
    float3 axis = toFocus / focusDistance;
    float3 offset = positionWS - _WorldSpaceCameraPos;
    float along = dot(offset, axis);
    float aside = length(offset - axis * along);
    float radius = _TD_PropFadeFocus.w * saturate(along / focusDistance);
    float inside = 1.0 - smoothstep(radius * _TD_PropFadeShape.z, radius, aside);
    float front = 1.0 - smoothstep(focusDistance - _TD_PropFadeShape.w * 2.0, focusDistance - _TD_PropFadeShape.w, along);
    return (half)(inside * front * step(0.0, along) * _TD_PropFadeShape.x);
}

void LODFadeCrossFade(float4 positionCS)
{
    if (_TD_PropFadeShape.x <= 0.001)
    {
        return;
    }
    float2 screenUV = positionCS.xy / _ScaledScreenParams.xy;
    float3 positionWS = ComputeWorldSpacePosition(screenUV, positionCS.z, UNITY_MATRIX_I_VP);
    half fade = TechDemoPropFadeAmount(positionWS) * (half)_TD_PropFadeShape.y;
    float noise = frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))));
    clip(noise - fade);
}

#endif
