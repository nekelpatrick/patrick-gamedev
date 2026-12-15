using System.IO;
using UnityEditor;
using UnityEngine;
using ParticleGUI = UnityEditor.Rendering.Universal.ShaderGUI.ParticleGUI;

namespace TechDemo.Editor
{
    public static class VfxAssets
    {
        public const string FxFolder = "Assets/TechDemo/Resources/TechDemo/Fx";
        public const string MaterialsFolder = "Assets/TechDemo/Resources/TechDemo/Materials";
        private const string Prefix = "VfxAssets: ";
        private const float CameraNearFade = 2.5f;
        private const float CameraFarFade = 6.5f;

        public static void Ensure()
        {
            var shader = Shader.Find(FxMaterialSpecs.ParticleShader);
            if (shader == null)
            {
                throw new System.InvalidOperationException(Prefix + "shader " + FxMaterialSpecs.ParticleShader + " not found, nothing written");
            }

            EnsureFolder(FxFolder);
            EnsureFolder(MaterialsFolder);
            var textures = new Texture2D[FxTextures.Count];
            for (var i = 0; i < textures.Length; i++)
            {
                textures[i] = WriteTexture((FxTexture)i);
            }

            for (var k = 0; k < FxMaterialSpecs.Count; k++)
            {
                var kind = (FxMaterialKind)k;
                WriteMaterial(shader, kind, textures[(int)FxMaterialSpecs.Texture(kind)]);
            }

            AssetDatabase.SaveAssets();
        }

        private static Texture2D WriteTexture(FxTexture id)
        {
            var path = FxFolder + "/" + FxTextures.FileName(id) + ".png";
            var bytes = Encode(id);
            var full = Application.dataPath + path.Substring("Assets".Length);
            var changed = !File.Exists(full) || !Same(File.ReadAllBytes(full), bytes);
            if (changed)
            {
                File.WriteAllBytes(full, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                Debug.Log(Prefix + "wrote " + path);
            }
            else if (AssetImporter.GetAtPath(path) == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && TechDemoTextureImport.Handles(path) && TechDemoTextureImport.Apply(importer, path))
            {
                importer.SaveAndReimport();
                Debug.Log(Prefix + "reimported " + path);
            }

            if (importer == null)
            {
                throw new System.InvalidOperationException(Prefix + "no texture importer for " + path + " after import");
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                throw new System.InvalidOperationException(Prefix + "could not load " + path + " as a texture after import");
            }
            return texture;
        }

        private static byte[] Encode(FxTexture id)
        {
            var pixels = FxTextures.Pixels(id, out var width, out var height);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                return texture.EncodeToPNG();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (var i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static void WriteMaterial(Shader shader, FxMaterialKind kind, Texture2D texture)
        {
            var name = FxMaterialSpecs.AssetName(kind);
            var path = MaterialsFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                material.name = name;
                AssetDatabase.CreateAsset(material, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Debug.Log(Prefix + "created " + path);
            }

            var before = EditorJsonUtility.ToJson(material);
            if (material.shader != shader)
            {
                material.shader = shader;
            }

            var fade = FxMaterialSpecs.SoftFadeDistance(kind);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", FxMaterialSpecs.Additive(kind) ? 2f : 0f);
            material.SetFloat("_ColorMode", 0f);
            material.SetFloat("_Cull", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_QueueOffset", 0f);
            material.SetFloat("_FlipbookBlending", 0f);
            material.SetFloat("_SoftParticlesEnabled", fade > 0f ? 1f : 0f);
            material.SetFloat("_SoftParticlesNearFadeDistance", 0f);
            material.SetFloat("_SoftParticlesFarFadeDistance", fade > 0f ? fade : 1f);
            material.SetFloat("_CameraFadingEnabled", 1f);
            material.SetFloat("_CameraNearFadeDistance", CameraNearFade);
            material.SetFloat("_CameraFarFadeDistance", CameraFarFade);
            material.SetFloat("_DistortionEnabled", 0f);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            material.enableInstancing = false;
            BaseShaderGUI.SetMaterialKeywords(material, null, ParticleGUI.SetMaterialKeywords);
            if (EditorJsonUtility.ToJson(material) != before)
            {
                EditorUtility.SetDirty(material);
                Debug.Log(Prefix + "configured " + name + " (" + string.Join(" ", material.shaderKeywords) + ")");
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var slash = path.LastIndexOf('/');
            var parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
