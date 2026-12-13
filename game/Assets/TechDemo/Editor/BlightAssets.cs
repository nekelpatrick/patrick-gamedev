using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo.Editor
{
    public static class BlightAssets
    {
        public const string ShaderPath = "Assets/TechDemo/Shaders/BlightFlesh.shader";
        public const string PropFadeShaderPath = "Packages/com.patrickgamedev.core/Runtime/Rendering/Shaders/OccluderFade.shader";
        public const float LivingCreaseGlow = 0.1f;
        public const float LivingHeatReach = 4f;
        public const float LivingBreath = 0.2f;
        public const float LivingHeartSwell = 0.08f;
        public const float LivingHeave = 0.14f;
        public const float LivingHeartHeave = 0.08f;
        public const float CordBreath = -0.05f;
        public const float CordLag = 0.06f;
        public const float CrustBreath = 0.24f;

        private const string ResourcesRoot = "Assets/TechDemo/Resources/";
        private const string MaterialsFolder = "Assets/TechDemo/Resources/TechDemo/Materials";
        private const string Tag = "BlightAssets: ";

        private static readonly string[][] KeywordSets =
        {
            new string[0],
            new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_ADDITIONAL_LIGHTS", "_ADDITIONAL_LIGHT_SHADOWS", "_SHADOWS_SOFT_HIGH", "_SCREEN_SPACE_OCCLUSION", "_CLUSTER_LIGHT_LOOP", "FOG_EXP2", "_LIGHT_LAYERS", "_REFLECTION_PROBE_BLENDING", "_REFLECTION_PROBE_BOX_PROJECTION", "_LIGHT_COOKIES", "_DBUFFER_MRT3", "_WRITE_RENDERING_LAYERS", "INSTANCING_ON" },
            new[] { "_MAIN_LIGHT_SHADOWS", "_ADDITIONAL_LIGHTS_VERTEX", "FOG_LINEAR", "EVALUATE_SH_VERTEX", "LIGHTMAP_ON", "DIRLIGHTMAP_COMBINED", "SHADOWS_SHADOWMASK", "DEBUG_DISPLAY" },
            new[] { "_MAIN_LIGHT_SHADOWS_SCREEN", "PROBE_VOLUMES_L2", "EVALUATE_SH_MIXED", "LOD_FADE_CROSSFADE", "DOTS_INSTANCING_ON" },
            new[] { "DYNAMICLIGHTMAP_ON", "PROBE_VOLUMES_L1", "_SCREEN_SPACE_IRRADIANCE" },
            new[] { "_CASTING_PUNCTUAL_LIGHT_SHADOW", "_GBUFFER_NORMALS_OCT", "LOD_FADE_CROSSFADE", "INSTANCING_ON" }
        };

        public static void Run()
        {
            bool ok = true;
            try
            {
                Ensure();
                RustGroundAssets.Ensure();
                EnsurePropFade();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                ok = false;
            }
            bool flesh = CheckShader();
            bool ground = RustGroundAssets.CheckShader();
            bool fade = CheckShaderAt(PropFadeShaderPath);
            ok &= flesh && ground && fade;
            Debug.Log(Tag + "Run " + (ok ? "PASS" : "FAIL") + " (flesh shader " + (flesh ? "clean" : "problems") + ", ground shader " + (ground ? "clean" : "problems") + ", prop fade shader " + (fade ? "clean" : "problems") + ")");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        public static void Ensure()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
            {
                throw new InvalidOperationException(Tag + "shader not found at " + ShaderPath);
            }
            if (ShaderUtil.ShaderHasError(shader))
            {
                LogMessages(shader);
                throw new InvalidOperationException(Tag + ShaderPath + " has compile errors");
            }
            EnsureFolder(MaterialsFolder);
            EnsureMaterial(shader, BlightMaterials.FleshPath, ApplyFlesh);
            EnsureMaterial(shader, BlightMaterials.BonePath, ApplyBone);
            EnsureMaterial(shader, BlightMaterials.SinewPath, ApplySinew);
            EnsureMaterial(shader, BlightMaterials.CinderPath, ApplyCinder);
            EnsureMaterial(shader, BlightMaterials.CrustPath, ApplyCrust);
            AssetDatabase.SaveAssets();
        }

        public static void EnsurePropFade()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(PropFadeShaderPath);
            if (shader == null)
            {
                throw new InvalidOperationException(Tag + "shader not found at " + PropFadeShaderPath);
            }
            if (ShaderUtil.ShaderHasError(shader))
            {
                LogMessages(shader);
                throw new InvalidOperationException(Tag + PropFadeShaderPath + " has compile errors");
            }
            EnsureFolder(MaterialsFolder);
            EnsureMaterial(shader, ArenaMaterials.PropFadePath, ApplyPropFade);
            AssetDatabase.SaveAssets();
        }

        public static bool CheckShader()
        {
            return CheckShaderAt(ShaderPath);
        }

        public static bool CheckShaderAt(string shaderPath)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            if (shader == null)
            {
                Debug.LogError(Tag + "shader not found at " + shaderPath);
                return false;
            }
            int problems = (ShaderUtil.ShaderHasError(shader) ? 1 : 0) + LogMessages(shader);
            var data = ShaderUtil.GetShaderData(shader);
            if (data == null || data.SubshaderCount == 0)
            {
                Debug.LogError(Tag + "no shader data");
                return false;
            }
            var subshader = data.GetSubshader(0);
            var stages = new[] { ShaderType.Vertex, ShaderType.Fragment };
            var seen = new HashSet<string>();
            int compiled = 0;
            for (int p = 0; p < subshader.PassCount; p++)
            {
                var pass = subshader.GetPass(p);
                var passId = new PassIdentifier(0, (uint)p);
                var keywords = ShaderUtil.GetPassKeywords(shader, in passId);
                var valid = new HashSet<string>();
                for (int k = 0; k < keywords.Length; k++)
                {
                    valid.Add(keywords[k].name);
                }
                for (int s = 0; s < KeywordSets.Length; s++)
                {
                    var set = Filter(KeywordSets[s], valid);
                    for (int st = 0; st < stages.Length; st++)
                    {
                        if (!pass.HasShaderStage(stages[st]))
                        {
                            continue;
                        }
                        var info = pass.CompileVariant(stages[st], set, ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64);
                        compiled++;
                        bool bad = !info.Success;
                        var messages = info.Messages;
                        if (messages != null)
                        {
                            for (int m = 0; m < messages.Length; m++)
                            {
                                if (messages[m].severity != ShaderCompilerMessageSeverity.Error && messages[m].severity != ShaderCompilerMessageSeverity.Warning)
                                {
                                    continue;
                                }
                                bad = true;
                                string text = pass.Name + " " + stages[st] + ": " + messages[m].message + " (" + messages[m].file + ":" + messages[m].line + ")";
                                if (seen.Add(text))
                                {
                                    Debug.LogWarning(Tag + text + " [" + string.Join(" ", set) + "]");
                                }
                            }
                        }
                        if (bad)
                        {
                            problems++;
                        }
                    }
                }
            }
            Debug.Log(Tag + "compiled " + compiled + " D3D variants of " + shader.name + ", " + problems + " problems, result " + (problems == 0 ? "CLEAN" : "PROBLEMS"));
            return problems == 0;
        }

        private static void EnsureMaterial(Shader shader, string resourcePath, Action<Material> preset)
        {
            string path = ResourcesRoot + resourcePath + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                material.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(material, path);
                material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Debug.Log(Tag + "created " + path);
            }
            string before = EditorJsonUtility.ToJson(material);
            if (material.shader != shader)
            {
                material.shader = shader;
            }
            ResetMaterialState(material);
            ApplyShaderDefaults(material, shader);
            preset(material);
            material.enableInstancing = true;
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (EditorJsonUtility.ToJson(material) != before)
            {
                EditorUtility.SetDirty(material);
                Debug.Log(Tag + "configured " + path);
            }
            else
            {
                Debug.Log(Tag + "unchanged " + path);
            }
        }

        public static void ResetMaterialState(Material material)
        {
            material.renderQueue = -1;
            material.shaderKeywords = Array.Empty<string>();
            using (var serialized = new SerializedObject(material))
            {
                var tags = serialized.FindProperty("stringTagMap");
                var tagNames = new List<string>();
                if (tags != null && tags.isArray)
                {
                    for (int i = 0; i < tags.arraySize; i++)
                    {
                        var first = tags.GetArrayElementAtIndex(i).FindPropertyRelative("first");
                        if (first != null)
                        {
                            tagNames.Add(first.stringValue);
                        }
                    }
                }
                for (int i = 0; i < tagNames.Count; i++)
                {
                    material.SetOverrideTag(tagNames[i], string.Empty);
                }
                serialized.Update();
                var passes = serialized.FindProperty("disabledShaderPasses");
                if (passes != null && passes.isArray && passes.arraySize > 0)
                {
                    passes.ClearArray();
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void ApplyPropFade(Material material)
        {
            material.SetFloat("_Smoothness", 0.1f);
        }

        private static void ApplyFlesh(Material material)
        {
            material.SetColor("_FleshColor", new Color(0.13f, 0.122f, 0.112f, 1f));
            material.SetColor("_DarkColor", new Color(0.048f, 0.042f, 0.038f, 1f));
            material.SetColor("_UmberColor", new Color(0.15f, 0.138f, 0.122f, 1f));
            material.SetColor("_SacColor", new Color(0.44f, 0.415f, 0.35f, 1f));
            material.SetColor("_BoneColor", new Color(0.43f, 0.415f, 0.39f, 1f));
            material.SetColor("_SacDark", new Color(0.12f, 0.106f, 0.092f, 1f));
            material.SetFloat("_CellScale", 4.2f);
            material.SetFloat("_Bump", 2.4f);
            material.SetFloat("_KnotAmount", 0.35f);
            material.SetFloat("_FibreScale", 7f);
            material.SetFloat("_FibreDepth", 0.65f);
            material.SetFloat("_PitDark", 0.85f);
            material.SetFloat("_VeinAmount", 0f);
            material.SetFloat("_HeatReach", LivingHeatReach);
            material.SetFloat("_CreaseGlow", LivingCreaseGlow);
            ApplyBreath(material, LivingBreath, 0f, LivingHeartSwell);
        }

        private static void ApplyBreath(Material material, float breath, float lag, float heartSwell)
        {
            material.SetFloat("_Breath", breath);
            material.SetFloat("_BreathLag", lag);
            material.SetFloat("_HeartSwell", heartSwell);
            material.SetFloat("_Heave", LivingHeave);
            material.SetFloat("_HeartHeave", LivingHeartHeave);
        }

        private static void ApplyBone(Material material)
        {
            material.SetFloat("_Bone", 0.7f);
            material.SetFloat("_KnotAmount", 1f);
            material.SetFloat("_VeinAmount", 0f);
            material.SetFloat("_HeatReach", LivingHeatReach);
            material.SetFloat("_CreaseGlow", LivingCreaseGlow);
            material.SetFloat("_WetSmoothness", 0.2f);
            material.SetFloat("_DrySmoothness", 0.1f);
            material.SetColor("_BoneColor", new Color(0.35f, 0.34f, 0.32f, 1f));
            material.SetColor("_SacColor", new Color(0.37f, 0.355f, 0.33f, 1f));
            material.SetColor("_SacDark", new Color(0.12f, 0.11f, 0.1f, 1f));
            material.SetFloat("_FibreDepth", 0.3f);
            material.SetFloat("_PitDark", 0.85f);
            ApplyBreath(material, LivingBreath * 0.5f, 0f, LivingHeartSwell);
        }

        private static void ApplySinew(Material material)
        {
            material.SetColor("_FleshColor", new Color(0.03f, 0.027f, 0.025f, 1f));
            material.SetColor("_DarkColor", new Color(0.014f, 0.013f, 0.012f, 1f));
            material.SetColor("_UmberColor", new Color(0.04f, 0.034f, 0.03f, 1f));
            material.SetColor("_SacColor", new Color(0.05f, 0.045f, 0.04f, 1f));
            material.SetColor("_SacDark", new Color(0.02f, 0.018f, 0.016f, 1f));
            material.SetFloat("_CellScale", 2.4f);
            material.SetFloat("_KnotAmount", 0.12f);
            material.SetFloat("_CreaseDark", 0f);
            material.SetFloat("_RibFrequency", 4.5f);
            material.SetFloat("_RibDepth", 0.7f);
            material.SetFloat("_FibreScale", 16f);
            material.SetFloat("_FibreDepth", 0.4f);
            material.SetFloat("_WetSmoothness", 0.2f);
            material.SetFloat("_DrySmoothness", 0.1f);
            material.SetFloat("_VeinAmount", 0f);
            material.SetFloat("_HeatReach", LivingHeatReach);
            material.SetFloat("_CreaseGlow", LivingCreaseGlow);
            material.SetFloat("_Sway", 0.06f);
            ApplyBreath(material, CordBreath, CordLag, LivingHeartSwell * 0.5f);
        }

        private static void ApplyCrust(Material material)
        {
            material.SetColor("_FleshColor", new Color(0.09f, 0.078f, 0.07f, 1f));
            material.SetColor("_DarkColor", new Color(0.042f, 0.036f, 0.033f, 1f));
            material.SetColor("_UmberColor", new Color(0.11f, 0.092f, 0.076f, 1f));
            material.SetColor("_SacColor", new Color(0.3f, 0.275f, 0.225f, 1f));
            material.SetColor("_BoneColor", new Color(0.29f, 0.28f, 0.26f, 1f));
            material.SetColor("_SacDark", new Color(0.1f, 0.09f, 0.08f, 1f));
            material.SetFloat("_CellScale", 2.1f);
            material.SetFloat("_KnotAmount", 0.55f);
            material.SetFloat("_RibDepth", 0.3f);
            material.SetFloat("_Bump", 1.7f);
            material.SetFloat("_FibreScale", 5f);
            material.SetFloat("_FibreDepth", 0.45f);
            material.SetFloat("_PitDark", 0.8f);
            material.SetFloat("_WetSmoothness", 0.22f);
            material.SetFloat("_DrySmoothness", 0.11f);
            material.SetFloat("_VeinAmount", 0f);
            material.SetFloat("_HeatReach", LivingHeatReach);
            material.SetFloat("_CreaseGlow", LivingCreaseGlow);
            ApplyBreath(material, CrustBreath, 0f, 0.36f);
            material.SetFloat("_HeartHeave", 0.16f);
        }

        private static void ApplyCinder(Material material)
        {
            material.SetFloat("_Ash", 1f);
            material.SetColor("_AshColor", new Color(0.21f, 0.2f, 0.19f, 1f));
            material.SetFloat("_VeinAmount", 0f);
            material.SetFloat("_Breath", 0f);
            material.SetFloat("_HeartSwell", 0f);
            material.SetFloat("_Flinch", 0f);
            material.SetFloat("_Sway", 0f);
            material.SetFloat("_ReachMax", 0f);
            material.SetFloat("_RecoilPush", 0f);
            material.SetFloat("_Heave", 0f);
            material.SetFloat("_HeartHeave", 0f);
            material.SetFloat("_CreaseGlow", 0f);
        }

        private static void ApplyShaderDefaults(Material material, Shader shader)
        {
            int count = shader.GetPropertyCount();
            for (int i = 0; i < count; i++)
            {
                string name = shader.GetPropertyName(i);
                switch (shader.GetPropertyType(i))
                {
                    case ShaderPropertyType.Float:
                    case ShaderPropertyType.Range:
                        material.SetFloat(name, shader.GetPropertyDefaultFloatValue(i));
                        break;
                    case ShaderPropertyType.Color:
                        material.SetColor(name, shader.GetPropertyDefaultVectorValue(i));
                        break;
                    case ShaderPropertyType.Vector:
                        material.SetVector(name, shader.GetPropertyDefaultVectorValue(i));
                        break;
                }
            }
        }

        private static int LogMessages(Shader shader)
        {
            var messages = ShaderUtil.GetShaderMessages(shader);
            for (int i = 0; i < messages.Length; i++)
            {
                Debug.LogWarning(Tag + "shader message " + messages[i].severity + ": " + messages[i].message + " (" + messages[i].file + ":" + messages[i].line + ")");
            }
            return messages.Length;
        }

        private static string[] Filter(string[] keywords, HashSet<string> valid)
        {
            var kept = new List<string>(keywords.Length);
            for (int i = 0; i < keywords.Length; i++)
            {
                if (valid.Contains(keywords[i]))
                {
                    kept.Add(keywords[i]);
                }
            }
            return kept.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
