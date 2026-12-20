using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Slice.Editor
{
    public static class PolyHavenSetup
    {
        public const string Root = "Assets/Slice/Art/PolyHaven";
        private const string MatDir = "Assets/Slice/Materials/PolyHaven";

        public static readonly string[] Grounds = { "brown_mud_leaves_01", "brown_mud_rocks_01", "cobblestone_floor_08", "castle_brick_broken_06" };
        public static readonly string[] Props = { "root_cluster_01", "root_cluster_02", "single_root", "dead_tree_trunk", "dead_tree_trunk_02", "tree_stump_01", "boulder_01" };

        public static void Probe()
        {
            var mats = Configure();
            foreach (var name in Props)
            {
                var source = Model(name);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
                var renderers = go.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach (var r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                }
                var subs = string.Join(",", go.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh.name + ":" + f.sharedMesh.subMeshCount + ":" + f.sharedMesh.vertexCount));
                Debug.Log("PH| " + name + " size " + bounds.size.ToString("F2") + " center " + bounds.center.ToString("F2") + " renderers " + renderers.Length + " meshes " + subs + " scale " + go.transform.localScale.ToString("F3"));
                Object.DestroyImmediate(go);
            }
            Debug.Log("PH| materials " + string.Join(",", mats.Keys));
        }

        public static Dictionary<string, Material> Configure()
        {
            EnsureFolder(MatDir);
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var name in Grounds)
                {
                    var dir = Root + "/textures/" + name + "/" + name;
                    Texture(dir + "_Diffuse_1k.jpg", TextureImporterType.Default, true, false);
                    Texture(dir + "_nor_gl_1k.jpg", TextureImporterType.NormalMap, false, false);
                    Texture(dir + "_Rough_1k.jpg", TextureImporterType.Default, false, true);
                    Texture(dir + "_AO_1k.jpg", TextureImporterType.Default, false, false);
                }
                foreach (var name in Props)
                {
                    var dir = Root + "/models/" + name + "/textures/" + name;
                    Texture(dir + "_diff_1k.jpg", TextureImporterType.Default, true, false);
                    Texture(dir + "_nor_gl_1k.exr", TextureImporterType.NormalMap, false, false);
                    Texture(dir + "_rough_1k.exr", TextureImporterType.Default, false, true);
                    var importer = (ModelImporter)AssetImporter.GetAtPath(Root + "/models/" + name + "/" + name + "_1k.fbx");
                    importer.animationType = ModelImporterAnimationType.None;
                    importer.importAnimation = false;
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            var result = new Dictionary<string, Material>();
            foreach (var name in Grounds)
            {
                var dir = Root + "/textures/" + name + "/" + name;
                result[name] = Build(name, dir + "_Diffuse_1k.jpg", dir + "_nor_gl_1k.jpg", dir + "_Rough_1k.jpg", dir + "_AO_1k.jpg");
            }
            foreach (var name in Props)
            {
                var dir = Root + "/models/" + name + "/textures/" + name;
                result[name] = Build(name, dir + "_diff_1k.jpg", dir + "_nor_gl_1k.exr", dir + "_rough_1k.exr", null);
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        public static Material Load(string name)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/PH_" + name + ".mat");
            if (mat == null)
            {
                throw new FileNotFoundException("PolyHavenSetup: no material for " + name);
            }
            return mat;
        }

        public static GameObject Model(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/models/" + name + "/" + name + "_1k.fbx");
        }

        private static void Texture(string path, TextureImporterType type, bool srgb, bool readable)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                throw new FileNotFoundException("PolyHavenSetup: missing " + path);
            }
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.isReadable = readable;
            importer.textureCompression = readable ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 1024;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        private static Material Build(string name, string baseMap, string normal, string rough, string occlusion)
        {
            var path = MatDir + "/PH_" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseMap));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", SmoothnessMap(rough));
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 1f);
            if (occlusion != null)
            {
                mat.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(occlusion));
                mat.SetFloat("_OcclusionStrength", 1f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            mat.SetColor("_EmissionColor", Color.black);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D SmoothnessMap(string roughPath)
        {
            var outPath = Path.ChangeExtension(roughPath, null) + "_smooth.png";
            var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath);
            var source = rough.GetPixels();
            var pixels = new Color32[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                var gloss = (byte)Mathf.RoundToInt(Mathf.Clamp01(1f - source[i].r) * 255f);
                pixels[i] = new Color32(0, 0, 0, gloss);
            }
            var map = new Texture2D(rough.width, rough.height, TextureFormat.RGBA32, false, true);
            map.SetPixels32(pixels);
            map.Apply();
            File.WriteAllBytes(Path.GetFullPath(outPath), map.EncodeToPNG());
            Object.DestroyImmediate(map);
            AssetDatabase.ImportAsset(outPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(outPath);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = false;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 1024;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
