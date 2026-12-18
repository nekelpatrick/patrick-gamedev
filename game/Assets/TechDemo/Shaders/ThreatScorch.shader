Shader "TechDemo/ThreatScorch"
{
    Properties
    {
        _EmberColor ("Rim Ember", Color) = (0.8, 0.5, 0.3, 1)
        _CrackColor ("Crack Ember", Color) = (0.74, 0.38, 0.18, 1)
        _SootColor ("Soot", Color) = (0.03, 0.025, 0.02, 1)
        _AshColor ("Ash", Color) = (0.1, 0.095, 0.09, 1)
        _Scorch ("Scorch Base, Behind, Crack, Rim", Vector) = (0.1, 0.42, 0.25, 0.4)
        _Glow ("Rim, Front, Crack, Flash", Vector) = (0.5, 0.3, 0.5, 0.12)
        _HeatRange ("Day Heat, Night Heat, Day Peak, Night Peak", Vector) = (0.6, 0.75, 0.7, 0.4)
        _NightLook ("Night Soot, Day Ash, Night Ash, Night Rim Break", Vector) = (1.5, 0.3, 0.8, 0.9)
        _Widths ("Rim, Front, Soft, Crack", Vector) = (0.06, 0.05, 0.35, 0.045)
        _CrackScale ("Crack Cells Per Metre", Float) = 2
        _Lane ("Lane Rim Floor, Lane Trail", Vector) = (0.75, 0.16, 0, 0)
        _Height ("Full Rise, Gone Rise, Below", Vector) = (0.8, 1.3, 0.4, 0)
        [HideInInspector] _Threat ("Fill, Lane, Size, Half Width", Vector) = (0, 0, 1, 0)
        [HideInInspector] _Night ("Night", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "AlphaTest+5"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "DisableBatching" = "True"
        }

        Pass
        {
            Name "Scorch"
            Tags
            {
                "LightMode" = "SRPDefaultUnlit"
            }

            ZWrite Off
            ZTest Always
            Cull Front
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScorchVert
            #pragma fragment ScorchFrag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _EmberColor;
                half4 _CrackColor;
                half4 _SootColor;
                half4 _AshColor;
                float4 _Scorch;
                float4 _Glow;
                float4 _HeatRange;
                float4 _NightLook;
                float4 _Widths;
                float _CrackScale;
                float4 _Lane;
                float4 _Height;
                float4 _Threat;
                float _Night;
            CBUFFER_END

            struct ScorchAttributes
            {
                float4 positionOS : POSITION;
            };

            struct ScorchVaryings
            {
                float4 positionCS : SV_POSITION;
            };

            ScorchVaryings ScorchVert(ScorchAttributes input)
            {
                ScorchVaryings output = (ScorchVaryings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            float ScorchHash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ScorchNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = ScorchHash(cell);
                float b = ScorchHash(cell + float2(1.0, 0.0));
                float c = ScorchHash(cell + float2(0.0, 1.0));
                float d = ScorchHash(cell + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float ScorchCracks(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                float nearest = 8.0;
                float second = 8.0;
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y);
                        float n = ScorchHash(cell + g);
                        float2 o = float2(n, ScorchHash(cell + g + n + 17.17));
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        if (d < nearest)
                        {
                            second = nearest;
                            nearest = d;
                        }
                        else if (d < second)
                        {
                            second = d;
                        }
                    }
                }
                return sqrt(second) - sqrt(nearest);
            }

            half4 ScorchFrag(ScorchVaryings input) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(screenUV);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 positionWS = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
                float3 local = TransformWorldToObject(positionWS);
                clip(local.y + _Height.z);
                float surface = 1.0 - smoothstep(_Height.x, _Height.y, local.y);
                float3 normalWS = SampleSceneNormals(screenUV);
                surface *= saturate(normalWS.y * 2.0 - 1.0);
                clip(surface - 0.002);
                float2 uv = local.xz;

                float fill = saturate(_Threat.x);
                float size = max(_Threat.z, 0.01);
                float lane = step(0.5, _Threat.y);
                float edge;
                float front;
                if (lane > 0.5)
                {
                    float halfWidth = max(_Threat.w, 0.01);
                    float across = abs(uv.x);
                    clip(1.0 - across);
                    clip(uv.y);
                    clip(1.0 - uv.y);
                    float along = saturate(uv.y);
                    edge = min((1.0 - across) * halfWidth, min(along, 1.0 - along) * size);
                    front = (fill - along) * size;
                }
                else
                {
                    float r = length(uv);
                    clip(1.0 - r);
                    edge = (1.0 - r) * size;
                    front = (fill - r) * size;
                }

                float2 ground = positionWS.xz;
                float t = _Time.y;
                float mottle = ScorchNoise(ground * 1.1 + 2.7);
                float flicker = ScorchNoise(ground * 3.1 + float2(t * 1.7, -t * 1.2));
                float broken = smoothstep(0.36, 0.7, ScorchNoise(ground * 2.2 + 5.3));
                float rim = 1.0 - smoothstep(_Widths.x * 0.35, _Widths.x, edge);
                float night = saturate(_Night);
                float rimFloor = lerp(0.35, _Lane.x, lane) * (1.0 - night * _NightLook.w);
                float rimHeat = rim * lerp(rimFloor, 1.0, broken) * lerp(0.5, 1.0, flicker) * lerp(0.55, 1.0, fill);

                float behind = saturate(front / max(_Widths.z, 0.01));
                float burning = step(0.02, fill) * step(fill, 0.999);
                float frontLine = burning * exp(-abs(front) / max(_Widths.y, 0.01)) * lerp(0.3, 1.0, broken);
                float2 warp = float2(ScorchNoise(ground * 1.6 + 3.1), ScorchNoise(ground * 1.6 + 7.7)) - 0.5;
                float crackDistance = ScorchCracks(ground * _CrackScale + warp * 2.2);
                float crackShown = smoothstep(0.42, 0.68, ScorchNoise(ground * 1.3 + 11.0));
                float crack = (1.0 - smoothstep(_Widths.w * 0.3, _Widths.w, crackDistance)) * crackShown;
                float nearFront = exp(-max(front, 0.0) / 0.45);
                float flash = smoothstep(0.88, 1.0, fill);
                float crackHeat = crack * behind * (nearFront * 0.8 + flash * 0.6);

                float soot = _Scorch.x * (0.4 + 0.6 * fill) * lerp(0.6, 1.2, mottle)
                    + behind * _Scorch.y * lerp(0.75, 1.15, mottle)
                    + crack * behind * _Scorch.z
                    + rim * _Scorch.w;
                soot = saturate(soot * lerp(1.0, _NightLook.x, night));
                float ashFleck = smoothstep(0.5, 0.8, ScorchNoise(ground * 3.3 + 9.1)) * behind;
                half3 sootColor = lerp(_SootColor.rgb, _AshColor.rgb, ashFleck * lerp(_NightLook.y, _NightLook.z, night));

                float heat = lerp(_HeatRange.x, _HeatRange.y, night);
                half3 rimColor = lerp(_EmberColor.rgb, _CrackColor.rgb, night);
                half3 ember = rimColor * (rimHeat * _Glow.x + frontLine * _Glow.y)
                    + _CrackColor.rgb * (crackHeat * _Glow.z + flash * behind * mottle * _Glow.w * (1.0 - night))
                    + _CrackColor.rgb * (lane * behind * lerp(0.6, 1.0, mottle) * _Lane.y);
                ember *= heat;
                float peak = max(max(ember.r, ember.g), 0.0001);
                ember *= min(1.0, lerp(_HeatRange.z, _HeatRange.w, night) / peak);

                float3 color = sootColor * soot + ember;
                float fog = ComputeFogFactor(TransformWorldToHClip(positionWS).z);
                color = MixFogColor(color, unity_FogColor.rgb * soot, fog);
                return half4(color * surface, soot * surface);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
