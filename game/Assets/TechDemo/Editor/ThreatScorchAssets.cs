using System;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

namespace TechDemo.Editor
{
    public static class ThreatScorchAssets
    {
        public const string ShaderPath = "Assets/TechDemo/Shaders/ThreatScorch.shader";
        public const string MaterialAssetPath = "Assets/TechDemo/Resources/" + DemoPaths.ThreatScorchMaterial + ".mat";

        private const float CrackScale = 2f;

        private static readonly Color EmberColor = new Color(0.62f, 0.55f, 0.45f, 1f);
        private static readonly Color CrackColor = new Color(0.29f, 0.11f, 0.1f, 1f);
        private static readonly Color SootColor = new Color(0.03f, 0.025f, 0.02f, 1f);
        private static readonly Color AshColor = new Color(0.05f, 0.038f, 0.03f, 1f);
        private static readonly Vector4 Scorch = new Vector4(0.1f, 0.42f, 0.25f, 0.4f);
        private static readonly Vector4 Glow = new Vector4(0.5f, 0.3f, 0.5f, 0.12f);
        private static readonly Vector4 HeatRange = new Vector4(0.6f, 0.75f, 0.7f, 0.4f);
        private static readonly Vector4 NightLook = new Vector4(1.5f, 0.3f, 0.8f, 0.9f);
        private static readonly Vector4 Widths = new Vector4(0.06f, 0.05f, 0.35f, 0.045f);
        private static readonly Vector4 Lane = new Vector4(0.75f, 0.05f, 0f, 0f);
        private static readonly Vector4 Height = new Vector4(0.8f, ThreatMarks.Above, ThreatMarks.Below, 0f);

        private const string Tag = "ThreatScorchAssets: ";

        private static readonly string[][] KeywordSets =
        {
            new string[0],
            new[] { "FOG_LINEAR" },
            new[] { "FOG_EXP2" }
        };

        public static void Run()
        {
            bool ok;
            try
            {
                ok = Ensure() && CheckShader();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                ok = false;
            }
            Debug.Log(Tag + "Run " + (ok ? "PASS" : "FAIL"));
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        public static bool Ensure()
        {
            AssetDatabase.ImportAsset(ShaderPath, ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
            {
                Debug.LogError(Tag + "shader not found at " + ShaderPath);
                return false;
            }
            if (ShaderUtil.ShaderHasError(shader))
            {
                LogMessages(shader);
                Debug.LogError(Tag + ShaderPath + " has compile errors");
                return false;
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialAssetPath);
            if (material == null)
            {
                material = new Material(shader);
                material.name = "ThreatScorch";
                AssetDatabase.CreateAsset(material, MaterialAssetPath);
                material = AssetDatabase.LoadAssetAtPath<Material>(MaterialAssetPath);
                Debug.Log(Tag + "created " + MaterialAssetPath);
            }
            var before = EditorJsonUtility.ToJson(material);
            if (material.shader != shader)
            {
                material.shader = shader;
            }
            material.SetColor("_EmberColor", EmberColor);
            material.SetColor("_CrackColor", CrackColor);
            material.SetColor("_SootColor", SootColor);
            material.SetColor("_AshColor", AshColor);
            material.SetVector("_Scorch", Scorch);
            material.SetVector("_Glow", Glow);
            material.SetVector("_HeatRange", HeatRange);
            material.SetVector("_NightLook", NightLook);
            material.SetVector("_Widths", Widths);
            material.SetFloat("_CrackScale", CrackScale);
            material.SetVector("_Lane", Lane);
            material.SetVector("_Height", Height);
            material.renderQueue = -1;
            material.enableInstancing = false;
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (EditorJsonUtility.ToJson(material) != before)
            {
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssets();
                Debug.Log(Tag + "configured " + MaterialAssetPath);
            }
            return true;
        }

        public static bool CheckShader()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
            {
                return false;
            }
            var problems = (ShaderUtil.ShaderHasError(shader) ? 1 : 0) + LogMessages(shader);
            var data = ShaderUtil.GetShaderData(shader);
            if (data == null || data.SubshaderCount == 0)
            {
                Debug.LogError(Tag + "no shader data");
                return false;
            }
            var subshader = data.GetSubshader(0);
            var compiled = 0;
            for (var p = 0; p < subshader.PassCount; p++)
            {
                var pass = subshader.GetPass(p);
                for (var s = 0; s < KeywordSets.Length; s++)
                {
                    for (var stage = 0; stage < 2; stage++)
                    {
                        var type = stage == 0 ? ShaderType.Vertex : ShaderType.Fragment;
                        if (!pass.HasShaderStage(type))
                        {
                            continue;
                        }
                        var info = pass.CompileVariant(type, KeywordSets[s], ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64);
                        compiled++;
                        var bad = !info.Success;
                        var messages = info.Messages;
                        for (var m = 0; messages != null && m < messages.Length; m++)
                        {
                            if (messages[m].severity == ShaderCompilerMessageSeverity.Error)
                            {
                                bad = true;
                                Debug.LogWarning(Tag + pass.Name + " " + type + ": " + messages[m].message + " (" + messages[m].file + ":" + messages[m].line + ")");
                            }
                        }
                        problems += bad ? 1 : 0;
                    }
                }
            }
            Debug.Log(Tag + "compiled " + compiled + " D3D variants, " + problems + " problems");
            return problems == 0 && compiled > 0;
        }

        private static int LogMessages(Shader shader)
        {
            var messages = ShaderUtil.GetShaderMessages(shader);
            var errors = 0;
            for (var i = 0; i < messages.Length; i++)
            {
                Debug.LogWarning(Tag + "shader message " + messages[i].severity + ": " + messages[i].message + " (" + messages[i].file + ":" + messages[i].line + ")");
                errors += messages[i].severity == ShaderCompilerMessageSeverity.Error ? 1 : 0;
            }
            return errors;
        }
    }
}
