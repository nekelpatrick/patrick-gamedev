Shader "TechDemo/ThreatScorch"
{
    Properties
    {
        _EmberColor ("Rim Ember", Color) = (0.8, 0.5, 0.3, 1)
        _CrackColor ("Crack Ember", Color) = (0.74, 0.38, 0.18, 1)
        _SootColor ("Soot", Color) = (0.03, 0.025, 0.02, 1)
        _Scorch ("Scorch Base, Behind, Crack, Rim", Vector) = (0.1, 0.42, 0.25, 0.4)
        _Glow ("Rim, Front, Crack, Flash", Vector) = (0.5, 0.3, 0.5, 0.12)
        _HeatRange ("Day Heat, Night Heat, Peak", Vector) = (0.6, 0.75, 0.7, 0)
        _Widths ("Rim, Front, Soft, Crack", Vector) = (0.06, 0.05, 0.35, 0.045)
        _CrackScale ("Crack Cells Per Metre", Float) = 2
        _Lane ("Lane Rim Floor, Lane Trail", Vector) = (0.75, 0.16, 0, 0)
        [HideInInspector] _Threat ("Fill, Lane, Size, Half Width", Vector) = (0, 0, 1, 0)
        [HideInInspector] _Night ("Night", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-100"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Scorch"
            Tags
            {
                "LightMode" = "SRPDefaultUnlit"
            }

            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ScorchVert
            #pragma fragment ScorchFrag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _EmberColor;
                half4 _CrackColor;
                half4 _SootColor;
                float4 _Scorch;
                float4 _Glow;
                float4 _HeatRange;
                float4 _Widths;
                float _CrackScale;
                float4 _Lane;
                float4 _Threat;
                float _Night;
            CBUFFER_END

            struct ScorchAttributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct ScorchVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            ScorchVaryings ScorchVert(ScorchAttributes input)
            {
                ScorchVaryings output = (ScorchVaryings)0;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.uv = input.uv;
                output.fog = ComputeFogFactor(position.positionCS.z);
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
                float fill = saturate(_Threat.x);
                float size = max(_Threat.z, 0.01);
                float lane = step(0.5, _Threat.y);
                float edge;
                float front;
                if (lane > 0.5)
                {
                    float halfWidth = max(_Threat.w, 0.01);
                    float across = abs(input.uv.x);
                    float along = saturate(input.uv.y);
                    edge = min((1.0 - across) * halfWidth, min(along, 1.0 - along) * size);
                    front = (fill - along) * size;
                }
                else
                {
                    float r = length(input.uv);
                    clip(1.0 - r);
                    edge = (1.0 - r) * size;
                    front = (fill - r) * size;
                }

                float2 ground = input.positionWS.xz;
                float t = _Time.y;
                float mottle = ScorchNoise(ground * 1.1 + 2.7);
                float flicker = ScorchNoise(ground * 3.1 + float2(t * 1.7, -t * 1.2));
                float broken = smoothstep(0.36, 0.7, ScorchNoise(ground * 2.2 + 5.3));
                float rim = 1.0 - smoothstep(_Widths.x * 0.35, _Widths.x, edge);
                float rimFloor = lerp(0.35, _Lane.x, lane);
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
                soot = saturate(soot);

                float heat = lerp(_HeatRange.x, _HeatRange.y, saturate(_Night));
                half3 ember = _EmberColor.rgb * (rimHeat * _Glow.x + frontLine * _Glow.y)
                    + _CrackColor.rgb * (crackHeat * _Glow.z + flash * behind * mottle * _Glow.w)
                    + _CrackColor.rgb * (lane * behind * lerp(0.6, 1.0, mottle) * _Lane.y);
                ember *= heat;
                float peak = max(max(ember.r, ember.g), 0.0001);
                ember *= min(1.0, _HeatRange.z / peak);

                float3 color = _SootColor.rgb * soot + ember;
                color = MixFogColor(color, unity_FogColor.rgb * soot, input.fog);
                return half4(color, soot);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
