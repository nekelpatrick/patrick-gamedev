using System;
using UnityEditor;
using UnityEngine;

namespace TechDemo.Editor
{
    public static class RootAssets
    {
        public const string ShaderPath = "Assets/TechDemo/Shaders/BlightRoot.shader";
        private const string MaterialsFolder = "Assets/TechDemo/Resources/TechDemo/Materials";
        private const string Tag = "RootAssets: ";

        public static void Run()
        {
            var ok = true;
            try
            {
                Ensure();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                ok = false;
            }
            var clean = BlightAssets.CheckShaderAt(ShaderPath);
            ok &= clean;
            Debug.Log(Tag + "Run " + (ok ? "PASS" : "FAIL") + " (root shader " + (clean ? "clean" : "problems") + ")");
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
                throw new InvalidOperationException(Tag + ShaderPath + " has compile errors");
            }
            BlightAssets.EnsureFolder(MaterialsFolder);
            BlightAssets.EnsureMaterial(shader, RootMaterials.RootPath, ApplyRoot);
            BlightAssets.EnsureMaterial(shader, RootMaterials.TarPath, ApplyTar);
            AssetDatabase.SaveAssets();
        }

        private static void ApplyPalette(Material material)
        {
            material.SetColor("_BodyColor", RootPalette.Body);
            material.SetColor("_TopColor", RootPalette.Top);
            material.SetColor("_CreaseColor", RootPalette.Crease);
            material.SetColor("_BoneColor", RootPalette.Bone);
            material.SetColor("_SacColor", RootPalette.Sac);
            material.SetColor("_SacVeinColor", RootPalette.SacVein);
            material.SetColor("_MudColor", RootPalette.Mud);
            material.SetColor("_MudLightColor", RootPalette.MudLight);
            material.SetColor("_DebrisColor", RootPalette.Debris);
            material.SetColor("_BloodColor", RootPalette.Blood);
            material.SetColor("_CharColor", RootPalette.Char);
            material.SetColor("_EarthColor", RootPalette.Earth);
            material.SetColor("_TarDeepColor", RootPalette.TarDeep);
            material.SetColor("_TarLightColor", RootPalette.TarLight);
            material.SetColor("_TarSkinColor", RootPalette.TarSkin);
            material.SetFloat("_TopSmoothness", RootPalette.TopSmoothness);
            material.SetFloat("_WetSmoothness", RootPalette.WetSmoothness);
            material.SetFloat("_SacSmoothness", RootPalette.SacSmoothness);
            material.SetFloat("_MudSmoothness", RootPalette.MudSmoothness);
            material.SetFloat("_TarSmoothness", RootPalette.TarSmoothness);
        }

        private static void ApplyRoot(Material material)
        {
            ApplyPalette(material);
            material.SetFloat("_Tar", 0f);
            material.SetFloat("_EmberGlow", 1.1f);
        }

        private static void ApplyTar(Material material)
        {
            ApplyPalette(material);
            material.SetFloat("_Tar", 1f);
            material.SetFloat("_Breath", 0f);
            material.SetFloat("_HeartSwell", 0f);
            material.SetFloat("_ReachMax", 0f);
            material.SetFloat("_Sway", 0f);
        }
    }
}
