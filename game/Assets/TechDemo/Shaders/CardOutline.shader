Shader "TechDemo/CardOutline"
{
    Properties
    {
        [MainTexture] _BaseMap ("Card", 2D) = "white" {}
        _OutlineColor ("Outline", Color) = (0.03, 0.026, 0.022, 1)
        _OutlinePixels ("Width In Pixels At 1080p", Range(0.5, 4)) = 1.6
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.4
        _Grid ("Atlas Grid", Vector) = (1, 1, 0, 0)
        _SeenColor ("Seen Through Walls", Color) = (0.86, 0.82, 0.72, 0.85)
        _SeenFill ("Seen Through Fill", Color) = (0.05, 0.045, 0.04, 0.35)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _OutlineColor;
            half _OutlinePixels;
            half _Cutoff;
            float4 _Grid;
            half4 _SeenColor;
            half4 _SeenFill;
        CBUFFER_END

        struct OutlineAttributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct OutlineVaryings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            half fog : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        OutlineVaryings OutlineVert(OutlineAttributes input)
        {
            OutlineVaryings output = (OutlineVaryings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionCS = position.positionCS;
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.fog = ComputeFogFactor(position.positionCS.z);
            return output;
        }

        half CardAlpha(float2 uv, float2 low, float2 high, float2 gx, float2 gy)
        {
            return SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, clamp(uv, low, high), gx, gy).a;
        }

        half2 OutlineMasks(float2 uv)
        {
            float2 gx = ddx(uv);
            float2 gy = ddy(uv);
            float2 grid = max(_Grid.xy, float2(1.0, 1.0));
            float2 cell = floor(uv * grid);
            float2 inset = abs(gx) + abs(gy);
            float2 low = cell / grid + inset * 0.5;
            float2 high = (cell + 1.0) / grid - inset * 0.5;
            half center = CardAlpha(uv, low, high, gx, gy);
            float reach = _OutlinePixels * max(1.0, _ScreenParams.y / 1080.0);
            float2 ox = gx * reach;
            float2 oy = gy * reach;
            float2 dx = (ox + oy) * 0.7071;
            float2 dy = (ox - oy) * 0.7071;
            half near = CardAlpha(uv + ox, low, high, gx, gy);
            near = max(near, CardAlpha(uv - ox, low, high, gx, gy));
            near = max(near, CardAlpha(uv + oy, low, high, gx, gy));
            near = max(near, CardAlpha(uv - oy, low, high, gx, gy));
            near = max(near, CardAlpha(uv + dx, low, high, gx, gy));
            near = max(near, CardAlpha(uv - dx, low, high, gx, gy));
            near = max(near, CardAlpha(uv + dy, low, high, gx, gy));
            near = max(near, CardAlpha(uv - dy, low, high, gx, gy));
            return half2(center, near);
        }

        void ClipToOutline(float2 uv)
        {
            half2 masks = OutlineMasks(uv);
            clip(_Cutoff - masks.x - 0.0001);
            clip(masks.y - _Cutoff);
        }
        ENDHLSL

        Pass
        {
            Name "Outline"
            Tags
            {
                "LightMode" = "UniversalForwardOnly"
            }

            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            half4 OutlineFrag(OutlineVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                ClipToOutline(input.uv);
                half3 color = MixFog(_OutlineColor.rgb, input.fog);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "SeenThrough"
            Tags
            {
                "LightMode" = "SRPDefaultUnlit"
            }

            ZWrite Off
            ZTest Greater
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SeenVert
            #pragma fragment SeenFrag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            static const float SeenPull = 0.6;
            static const float SeenKnee = 0.5;

            struct SeenVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float height : TEXCOORD1;
                half fog : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            SeenVaryings SeenVert(OutlineAttributes input)
            {
                SeenVaryings output = (SeenVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.height = positionWS.y;
                float3 toCamera = GetCameraPositionWS() - positionWS;
                positionWS += toCamera * (SeenPull / max(length(toCamera), SeenPull + 0.001));
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 SeenFrag(SeenVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                clip(input.height - SeenKnee);
                half2 masks = OutlineMasks(input.uv);
                clip(max(masks.x, masks.y) - _Cutoff);
                half4 color = masks.x >= _Cutoff ? _SeenFill : _SeenColor;
                color.rgb = MixFog(color.rgb, input.fog);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex OutlineVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            half DepthFrag(OutlineVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                ClipToOutline(input.uv);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags
            {
                "LightMode" = "DepthNormalsOnly"
            }

            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex OutlineNormalsVert
            #pragma fragment OutlineNormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            struct OutlineNormalsAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct OutlineNormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            OutlineNormalsVaryings OutlineNormalsVert(OutlineNormalsAttributes input)
            {
                OutlineNormalsVaryings output = (OutlineNormalsVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            void OutlineNormalsFrag(
                OutlineNormalsVaryings input
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                ClipToOutline(input.uv);
            #if defined(_GBUFFER_NORMALS_OCT)
                float3 normalWS = normalize(input.normalWS);
                float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                outNormalWS = half4(packedNormalWS, 0.0);
            #else
                outNormalWS = half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            #endif
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
