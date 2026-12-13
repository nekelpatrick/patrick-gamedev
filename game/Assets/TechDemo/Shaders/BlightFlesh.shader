Shader "TechDemo/BlightFlesh"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _FleshColor ("Flesh", Color) = (0.15, 0.118, 0.104, 1)
        _DarkColor ("Dark Flesh", Color) = (0.074, 0.062, 0.057, 1)
        _UmberColor ("Umber", Color) = (0.2, 0.158, 0.128, 1)
        _BoneColor ("Bone", Color) = (0.42, 0.4, 0.37, 1)
        _AshColor ("Ash", Color) = (0.34, 0.33, 0.32, 1)
        [HDR] _VeinColor ("Vein Ember", Color) = (0.62, 0.075, 0.03, 1)
        _SacColor ("Sac", Color) = (0.44, 0.4, 0.31, 1)
        _SacDark ("Sac Seam", Color) = (0.15, 0.135, 0.115, 1)
        _Bone ("Calcified", Range(0, 1)) = 0
        _Ash ("Ash", Range(0, 1)) = 0
        _CellScale ("Cell Scale", Float) = 1.7
        _KnotAmount ("Bone Knots", Range(0, 1)) = 0.8
        _RibFrequency ("Rib Frequency", Float) = 3.2
        _RibDepth ("Rib Depth", Range(0, 1)) = 0.8
        _Bump ("Bump", Float) = 1.2
        _WetSmoothness ("Sheen Smoothness", Range(0, 1)) = 0.26
        _DrySmoothness ("Dry Smoothness", Range(0, 1)) = 0.14
        _VeinAmount ("Veins", Range(0, 1)) = 1
        _VeinWidth ("Vein Width", Range(0.01, 0.5)) = 0.06
        _VeinGlow ("Vein Glow", Float) = 0.2
        _FlashGlow ("Burn Flash", Float) = 1.4
        _HeatReach ("Heartbeat Reach", Float) = 10
        _SwellSize ("Swell Size", Float) = 0.7
        _Breath ("Breath", Float) = 0.2
        _HeartSwell ("Heartbeat Swell", Float) = 0.3
        _Flinch ("Flinch", Float) = 0.25
        _TendrilLength ("Tendril Length", Float) = 6
        _Sway ("Sway", Float) = 0.06
        _ReachMax ("Reach", Float) = 0.75
        _RecoilPush ("Recoil", Float) = 0.35
        _Heave ("Mass Breath", Float) = 0.07
        _HeartHeave ("Mass Heartbeat", Float) = 0.14
        _CreaseGlow ("Crease Heartbeat Glow", Float) = 0.45
        _CreaseDark ("Fold Darkening", Range(0, 1)) = 0.6
        _FibreScale ("Fibre Scale", Float) = 7
        _FibreDepth ("Fibre Depth", Range(0, 1)) = 0.6
        _BreathLag ("Breath Lag", Range(0, 1)) = 0
        _PitDark ("Pit Darkening", Range(0, 1)) = 0.8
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

            #include "BlightFleshInput.hlsl"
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

            #include "BlightFleshInput.hlsl"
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

            #include "BlightFleshInput.hlsl"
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
            #include "BlightFleshInput.hlsl"
            #include "BlightFleshDepthPasses.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
