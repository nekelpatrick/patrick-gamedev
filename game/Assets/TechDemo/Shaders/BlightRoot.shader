Shader "TechDemo/BlightRoot"
{
    Properties
    {
        _BodyColor ("Body", Color) = (0.11, 0.09, 0.078, 1)
        _TopColor ("Top", Color) = (0.18, 0.141, 0.118, 1)
        _CreaseColor ("Crease", Color) = (0.059, 0.047, 0.039, 1)
        _BoneColor ("Pale Tip", Color) = (0.722, 0.671, 0.58, 1)
        _SacColor ("Sac", Color) = (0.478, 0.431, 0.365, 1)
        _SacVeinColor ("Sac Vein", Color) = (0.227, 0.18, 0.149, 1)
        _MudColor ("Mud", Color) = (0.165, 0.133, 0.11, 1)
        _MudLightColor ("Mud Light", Color) = (0.239, 0.188, 0.157, 1)
        _DebrisColor ("Debris", Color) = (0.169, 0.141, 0.122, 1)
        _BloodColor ("Blood", Color) = (0.059, 0.035, 0.031, 1)
        _CharColor ("Char", Color) = (0.125, 0.11, 0.106, 1)
        _EarthColor ("Dark Earth", Color) = (0.165, 0.125, 0.098, 1)
        _TarDeepColor ("Tar Deep", Color) = (0.078, 0.071, 0.063, 1)
        _TarLightColor ("Tar Light", Color) = (0.133, 0.114, 0.098, 1)
        _TarSkinColor ("Tar Skin", Color) = (0.098, 0.082, 0.071, 1)
        [HDR] _EmberColor ("Ember", Color) = (2.4, 0.62, 0.16, 1)
        _WetSmoothness ("Wet Smoothness", Range(0, 1)) = 0.76
        _TopSmoothness ("Top Smoothness", Range(0, 1)) = 0.62
        _SacSmoothness ("Sac Smoothness", Range(0, 1)) = 0.72
        _MudSmoothness ("Mud Smoothness", Range(0, 1)) = 0.8
        _TarSmoothness ("Tar Smoothness", Range(0, 1)) = 0.9
        _RibDepth ("Rib Depth", Range(0, 1)) = 0.75
        _Bump ("Bump", Float) = 1
        _Breath ("Breath Swell", Float) = 0.035
        _BreathWave ("Breath Wavelength", Float) = 4.2
        _HeartSwell ("Heartbeat Swell", Float) = 0.03
        _HeatReach ("Heartbeat Reach", Float) = 9
        _ReachMax ("Tip Reach", Float) = 0.28
        _Sway ("Tip Sway", Float) = 0.025
        _EmberGlow ("Ember Glow", Float) = 1.1
        _Tar ("Tar", Float) = 0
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

            #pragma vertex BlightForwardVertex
            #pragma fragment BlightForwardFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #define _ENVIRONMENTREFLECTIONS_OFF 1
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"

            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "BlightRootInput.hlsl"
            #include "BlightFleshForwardPass.hlsl"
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
            #pragma target 4.5

            #pragma vertex BlightShadowVertex
            #pragma fragment BlightShadowFragment

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #define BLIGHT_ROOT_SHADOW_PASS 1
            #include "BlightRootInput.hlsl"
            #include "BlightFleshDepthPasses.hlsl"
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
            #pragma target 4.5

            #pragma vertex BlightDepthVertex
            #pragma fragment BlightDepthFragment

            #pragma multi_compile _ LOD_FADE_CROSSFADE

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "BlightRootInput.hlsl"
            #include "BlightFleshDepthPasses.hlsl"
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
            #pragma target 4.5

            #pragma vertex BlightDepthVertex
            #pragma fragment BlightDepthNormalsFragment

            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #pragma multi_compile _ LOD_FADE_CROSSFADE

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #define BLIGHT_DEPTH_NORMALS
            #include "BlightRootInput.hlsl"
            #include "BlightFleshDepthPasses.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
