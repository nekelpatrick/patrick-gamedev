Shader "TechDemo/RustGround"
{
    Properties
    {
        _GrassAlbedo("Grass Albedo", 2D) = "white" {}
        [Normal] _GrassHeight("Grass Normal", 2D) = "bump" {}
        _GrassTiling("Grass Tiling", Float) = 0.3
        _GrassBump("Grass Bump", Float) = 0.8
        _GrassSmoothness("Grass Smoothness", Range(0, 1)) = 0.12
        _GrassColor("Grass Color", Color) = (0.36, 0.44, 0.19, 1)
        _GrassDryColor("Grass Dry Color", Color) = (0.55, 0.49, 0.25, 1)
        _GrassDarkColor("Grass Dark Color", Color) = (0.21, 0.28, 0.12, 1)

        _RustAlbedo("Rust Albedo", 2D) = "white" {}
        [Normal] _RustHeight("Rust Normal", 2D) = "bump" {}
        _RustEmbers("Rust Embers", 2D) = "black" {}
        _RustTiling("Rust Tiling", Float) = 0.25
        _RustBump("Rust Bump", Float) = 1.25
        _RustSmoothness("Rust Smoothness", Range(0, 1)) = 0.16
        _RustColor("Rust Color", Color) = (0.47, 0.31, 0.215, 1)
        _RustYoungColor("Rust Young Color", Color) = (0.52, 0.35, 0.25, 1)
        _RustDarkColor("Rust Dark Color", Color) = (0.21, 0.165, 0.14, 1)
        _StainColor("Stain Multiplier", Vector) = (1.06, 0.94, 0.86, 1)

        _BlightColor("Blight Color", Color) = (0.31, 0.25, 0.22, 1)
        _BlightDarkColor("Blight Dark Color", Color) = (0.1, 0.082, 0.074, 1)
        _CrustDeadColor("Dead Crust Color", Color) = (0.6, 0.565, 0.52, 1)
        _BlightSmoothness("Blight Smoothness", Range(0, 1)) = 0.2
        _BlightWet("Blight Wet Sheen", Range(0, 1)) = 0.34
        _BurnFlash("Burn Vein Flash", Float) = 1
        _StrandAmount("Strand Amount", Range(0, 1)) = 1
        _StrandBump("Strand Bump", Range(0, 0.2)) = 0.025
        _PoreGlow("Pore Glow", Range(0, 4)) = 1
        _PoreReach("Pore Reach", Float) = 9

        _DirtAlbedo("Dirt Albedo", 2D) = "white" {}
        [Normal] _DirtHeight("Dirt Normal", 2D) = "bump" {}
        _DirtTiling("Dirt Tiling", Float) = 0.28
        _DirtBump("Dirt Bump", Float) = 1
        _DeadSmoothness("Dead Smoothness", Range(0, 1)) = 0.1
        _DeadColor("Dead Earth Color", Color) = (0.42, 0.37, 0.32, 1)
        _CharColor("Char Color", Color) = (0.23, 0.21, 0.2, 1)
        _CharAmount("Char Amount", Range(0, 1)) = 0.85
        _BurnColor("Burn Color", Color) = (0.4, 0.38, 0.36, 1)

        _IronColor("Iron Color", Color) = (0.13, 0.118, 0.11, 1)
        _IronMetallic("Iron Metallic", Range(0, 1)) = 0.2
        _IronSmoothness("Iron Smoothness", Range(0, 1)) = 0.14
        _VeinWidth("Vein Half Width", Float) = 0.24
        _VeinReach("Vein Reach", Float) = 64
        _VeinGlow("Vein Glow", Float) = 0.6
        [HDR] _VeinColor("Vein Color", Color) = (0.72, 0.11, 0.035, 1)
        [HDR] _EmberColor("Ember Color", Color) = (0.8, 0.22, 0.045, 1)
        [HDR] _CleanseColor("Cleanse Color", Color) = (1, 0.7, 0.28, 1)
        _CleanseCap("Cleanse Cap", Float) = 1.15

        _RustMask("Rust Mask", 2D) = "black" {}
        _RustMaskST("Rust Mask ST", Vector) = (0.015625, 0.008333, 0.5, 0.2333)
        _Valley("Valley", Vector) = (-32, 40, 3, 0)
        _Camp("Camp", Vector) = (0, -22, 9, 0)
        _Pulse("Pulse", Vector) = (0, 2.6, 14, 0)
        _Mouth0("Mouth 0", Vector) = (-10, -1, 3.4, 1)
        _Mouth1("Mouth 1", Vector) = (11, 30, 3.8, 1)
        _Mouth2("Mouth 2", Vector) = (0, 71, 5.2, 1)
        _Mouth3("Mouth 3", Vector) = (0, -1000, 1, 0)
        _CrackScale("Crack Scale", Float) = 3.2
        _CrackWidth("Crack Width", Range(0.01, 0.5)) = 0.05
        _EmberPulse("Ember Pulse", Float) = 0.9
        _EmberFront("Ember Front", Range(0, 2)) = 0.08
        _CrustGlow("Crust Glow", Range(0, 0.5)) = 0
        _TintScale("Tint Scale", Float) = 0.045
        _TrailLength("Trail Length", Float) = 5
        _MarginStart("Margin Start", Float) = 3
        _MarginRamp("Margin Ramp", Float) = 9

        _CleanseRing("Cleanse Ring", Vector) = (0, 0, 0, 1)
        _CleanseRing1("Cleanse Ring 1", Vector) = (0, 0, 0, 1)
        _CleanseRing2("Cleanse Ring 2", Vector) = (0, 0, 0, 1)
        _CleanseRing3("Cleanse Ring 3", Vector) = (0, 0, 0, 1)
        _CleanseStrength("Cleanse Strength", Vector) = (0, 0, 0, 0)
        _CleanseZMin("Cleanse Z Min", Vector) = (-100000, -100000, -100000, -100000)
        _CleanseZMax("Cleanse Z Max", Vector) = (100000, 100000, 100000, 100000)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode" = "UniversalForwardOnly"
            }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5

            #pragma vertex RustGroundVertex
            #pragma fragment RustGroundFragment

#if defined(UNITY_PLATFORM_META_QUEST)
            #pragma multi_compile _ META_QUEST_LIGHTUNROLL
#endif
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
#if defined(UNITY_PLATFORM_META_QUEST)
            #pragma multi_compile _ META_QUEST_ORTHO_PROJ
            #pragma multi_compile _ META_QUEST_NO_SPOTLIGHTS_LIGHT_LOOP
#endif
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile_fragment _ REFLECTION_PROBE_ROTATION
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"

            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "RustGroundInput.hlsl"
            #include "RustGroundForwardPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "RustGroundInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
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
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #pragma multi_compile _ LOD_FADE_CROSSFADE

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "RustGroundInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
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
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #pragma multi_compile _ LOD_FADE_CROSSFADE

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "RustGroundInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
