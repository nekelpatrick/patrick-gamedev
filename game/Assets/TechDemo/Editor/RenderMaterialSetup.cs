using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using ParticleGUI = UnityEditor.Rendering.Universal.ShaderGUI.ParticleGUI;
using UrpLitGUI = UnityEditor.Rendering.Universal.ShaderGUI.LitGUI;

namespace TechDemo.Editor
{
    public static class RenderMaterialSetup
    {
        public const string MaterialsFolder = "Assets/TechDemo/Resources/TechDemo/Materials";
        public const string TexturesFolder = "Assets/TechDemo/Resources/TechDemo/Textures";
        public const string LitShaderName = "Universal Render Pipeline/Lit";
        public const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";
        public const float CardSmoothness = 0.12f;
        public const float DecalSmoothness = 0.1f;
        public const float ShaftSoftFade = 3f;
        public const string ShadowCasterPass = "ShadowCaster";

        public static void Run()
        {
            var lit = Shader.Find(LitShaderName);
            if (lit == null)
            {
                throw new InvalidOperationException("RenderMaterialSetup: shader " + LitShaderName + " not found, so no material was written");
            }
            if (Shader.Find(ParticleShaderName) == null)
            {
                throw new InvalidOperationException("RenderMaterialSetup: shader " + ParticleShaderName + " not found, so no material was written");
            }

            RenderSetupLog.EnsureFolder(MaterialsFolder);
            Surface(lit, "Card", null, null, Color.white, Color.white, CardSmoothness, 0f, true, true, true);
            Surface(lit, "Stone", "stone_albedo", "stone_height", Color.white, new Color(0.46f, 0.44f, 0.41f), 0.2f, 0f, false, false, false);
            Surface(lit, "Cobble", "cobble_albedo", "cobble_height", Color.white, new Color(0.4f, 0.37f, 0.34f), 0.24f, 0f, false, false, false);
            Surface(lit, "Wood", "wood_albedo", "wood_height", Color.white, new Color(0.36f, 0.25f, 0.16f), 0.16f, 0f, false, false, false);
            Surface(lit, "Dirt", "dirt_albedo", "dirt_height", Color.white, new Color(0.33f, 0.26f, 0.19f), 0.1f, 0f, false, false, false);
            Surface(lit, "Iron", "iron_albedo", "iron_height", Color.white, new Color(0.3f, 0.29f, 0.28f), 0.45f, 0.65f, false, false, false);
            Surface(lit, "Banner", "banner", null, Color.white, new Color(0.62f, 0.09f, 0.07f), 0.1f, 0f, true, true, false);
            Surface(lit, "Decal", null, null, Color.white, Color.white, DecalSmoothness, 0f, true, false, false, TechDemoTextureImport.DecalCutoff, false);
            Shaft();
        }

        public static Texture2D FindTexture(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || !AssetDatabase.IsValidFolder(TexturesFolder))
            {
                return null;
            }

            var guids = AssetDatabase.FindAssets(fileName + " t:Texture2D", new[] { TexturesFolder });
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (Path.GetFileNameWithoutExtension(path) == fileName && Path.GetDirectoryName(path).Replace('\\', '/') == TexturesFolder)
                {
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }
            }

            return null;
        }

        private static Material Load(Shader shader, string materialName)
        {
            var path = MaterialsFolder + "/" + materialName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                material.name = materialName;
                AssetDatabase.CreateAsset(material, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                material = AssetDatabase.LoadAssetAtPath<Material>(path);
                RenderSetupLog.Change("created material " + path);
            }

            return material;
        }

        private static void Surface(Shader lit, string materialName, string albedoName, string heightName, Color texturedColor, Color fallbackColor, float smoothness, float metallic, bool clip, bool twoSided, bool emission, float cutoff = TechDemoTextureImport.AlphaCutoff, bool castShadows = true)
        {
            var material = Load(lit, materialName);
            var before = EditorJsonUtility.ToJson(material);
            var albedo = FindTexture(albedoName);
            var normal = FindTexture(heightName);
            if (material.shader != lit)
            {
                material.shader = lit;
            }

            material.SetFloat("_WorkflowMode", 1f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", clip ? 1f : 0f);
            material.SetFloat("_Cutoff", cutoff);
            material.SetFloat("_Cull", twoSided ? 0f : 2f);
            material.SetFloat("_ReceiveShadows", 1f);
            material.SetFloat("_CastShadows", castShadows ? 1f : 0f);
            material.SetFloat("_QueueOffset", 0f);
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);
            material.SetColor("_BaseColor", albedo != null ? texturedColor : fallbackColor);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetFloat("_Metallic", metallic);
            material.SetTexture("_MetallicGlossMap", null);
            material.SetTexture("_OcclusionMap", null);
            material.SetTexture("_EmissionMap", null);
            material.SetFloat("_SpecularHighlights", 1f);
            material.SetFloat("_EnvironmentReflections", 1f);
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = emission ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            BaseShaderGUI.SetMaterialKeywords(material, UrpLitGUI.SetMaterialKeywords);
            if (emission && !material.IsKeywordEnabled("_EMISSION"))
            {
                material.EnableKeyword("_EMISSION");
            }

            if (material.GetShaderPassEnabled(ShadowCasterPass) != castShadows)
            {
                material.SetShaderPassEnabled(ShadowCasterPass, castShadows);
            }

            Finish(material, before, "albedo " + Describe(albedo) + ", normal " + Describe(normal) + (castShadows ? "" : ", casts no shadow"));
        }

        private static void Shaft()
        {
            var particle = Shader.Find(ParticleShaderName);
            if (particle == null)
            {
                throw new InvalidOperationException("RenderMaterialSetup: shader " + ParticleShaderName + " not found, LightShaft not written");
            }

            var material = Load(particle, "LightShaft");
            var before = EditorJsonUtility.ToJson(material);
            if (material.shader != particle)
            {
                material.shader = particle;
            }

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_ColorMode", 0f);
            material.SetFloat("_Cull", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_QueueOffset", 0f);
            material.SetFloat("_FlipbookBlending", 0f);
            material.SetFloat("_SoftParticlesEnabled", 1f);
            material.SetFloat("_SoftParticlesNearFadeDistance", 0f);
            material.SetFloat("_SoftParticlesFarFadeDistance", ShaftSoftFade);
            material.SetFloat("_CameraFadingEnabled", 0f);
            material.SetFloat("_DistortionEnabled", 0f);
            material.SetTexture("_BaseMap", null);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            material.enableInstancing = false;
            BaseShaderGUI.SetMaterialKeywords(material, null, ParticleGUI.SetMaterialKeywords);
            Finish(material, before, "additive, soft fade " + ShaftSoftFade + " m");
        }

        private static void Finish(Material material, string before, string detail)
        {
            if (EditorJsonUtility.ToJson(material) != before)
            {
                EditorUtility.SetDirty(material);
                RenderSetupLog.Change("material " + material.name + " configured (" + detail + ", keywords " + string.Join(" ", material.shaderKeywords) + ")");
            }
            else
            {
                RenderSetupLog.Info("material " + material.name + " unchanged");
            }
        }

        private static string Describe(Texture texture)
        {
            return texture != null ? texture.name : "none";
        }
    }
}
