using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo.Editor
{
    public static class CardOutlineAssets
    {
        public const string ShaderPath = "Assets/TechDemo/Shaders/CardOutline.shader";
        public const string MaterialAssetPath = "Assets/TechDemo/Resources/" + CardOutline.MaterialPath + ".mat";

        public static readonly Color SeenEdge = new Color(0.86f, 0.82f, 0.72f, 0.85f);
        public static readonly Color SeenFill = new Color(0.05f, 0.045f, 0.04f, 0.35f);

        private const string Tag = "CardOutlineAssets: ";

        private static readonly string[][] KeywordSets =
        {
            new string[0],
            new[] { "FOG_EXP2", "INSTANCING_ON" },
            new[] { "FOG_LINEAR" },
            new[] { "FOG_EXP" }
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
                material.name = "CardOutline";
                AssetDatabase.CreateAsset(material, MaterialAssetPath);
                material = AssetDatabase.LoadAssetAtPath<Material>(MaterialAssetPath);
                Debug.Log(Tag + "created " + MaterialAssetPath);
            }
            string before = EditorJsonUtility.ToJson(material);
            if (material.shader != shader)
            {
                material.shader = shader;
            }
            material.SetColor("_OutlineColor", new Color(0.03f, 0.026f, 0.022f, 1f));
            material.SetFloat("_OutlinePixels", 1.6f);
            material.SetFloat("_Cutoff", 0.4f);
            material.SetVector("_Grid", new Vector4(1f, 1f, 0f, 0f));
            material.SetColor("_SeenColor", SeenEdge);
            material.SetColor("_SeenFill", SeenFill);
            material.enableInstancing = true;
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (EditorJsonUtility.ToJson(material) != before)
            {
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssets();
                Debug.Log(Tag + "configured " + MaterialAssetPath);
            }
            else
            {
                Debug.Log(Tag + "unchanged " + MaterialAssetPath);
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
            int problems = (ShaderUtil.ShaderHasError(shader) ? 1 : 0) + LogMessages(shader);
            var data = ShaderUtil.GetShaderData(shader);
            if (data == null || data.SubshaderCount == 0)
            {
                Debug.LogError(Tag + "no shader data");
                return false;
            }
            var subshader = data.GetSubshader(0);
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
                    for (int stage = 0; stage < 2; stage++)
                    {
                        var type = stage == 0 ? ShaderType.Vertex : ShaderType.Fragment;
                        if (!pass.HasShaderStage(type))
                        {
                            continue;
                        }
                        var info = pass.CompileVariant(type, set, ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64);
                        compiled++;
                        bool bad = !info.Success;
                        var messages = info.Messages;
                        for (int m = 0; messages != null && m < messages.Length; m++)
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

        private static int LogMessages(Shader shader)
        {
            var messages = ShaderUtil.GetShaderMessages(shader);
            int errors = 0;
            for (int i = 0; i < messages.Length; i++)
            {
                Debug.LogWarning(Tag + "shader message " + messages[i].severity + ": " + messages[i].message + " (" + messages[i].file + ":" + messages[i].line + ")");
                errors += messages[i].severity == ShaderCompilerMessageSeverity.Error ? 1 : 0;
            }
            return errors;
        }
    }
}
