using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Slice.Editor
{
    public static class BodySetup
    {
        public const string BodyRoot = "Assets/Slice/Art/Bodies";
        public const string KevinRoot = "Assets/Slice/Art/Animations/Kevin";
        public const string QuaterniusClips = "Assets/Slice/Art/Animations/Quaternius/UAL2_Standard.fbx";
        private const string MatDir = "Assets/Slice/Materials/Bodies";
        private const int MaxTexture = 2048;

        public static readonly string[] Bodies = { "StrongKnight", "Paladin", "BloodKnight", "SkeletonLord", "Zombie", "Ghoul" };

        private static readonly string[] LoopClips = { "CombatIdle1H01", "CombatIdle2H01", "CombatIdle01", "Idle01", "Run01_Forward", "Zombie_Idle_Loop", "Zombie_Walk_Fwd_Loop" };
        private static readonly string[] QuaterniusKeep = { "LayToIdle", "Zombie_Idle_Loop", "Zombie_Walk_Fwd_Loop", "Zombie_Scratch", "Melee_Hook", "Melee_Hook_Rec", "Hit_Knockback", "Sword_Regular_A", "Sword_Regular_A_Rec", "Sword_Regular_B", "Sword_Regular_B_Rec", "Sword_Dash" };

        private sealed class Slot
        {
            public string Body;
            public string Name;
            public string Color;
            public string Normal;
            public string Specular;
            public string Metallic;
            public string Roughness;
            public string Smoothness;
            public string Occlusion;
            public float Gloss = 0.35f;
        }

        private static readonly Slot[] Slots =
        {
            new Slot { Body = "StrongKnight", Name = "knight", Color = "knight1Color", Normal = "knight1Normal", Specular = "knight1Specular" },
            new Slot { Body = "StrongKnight", Name = "cloth", Color = "clothColor", Normal = "clothNormal", Specular = "clothSpecular", Gloss = 0.15f },
            new Slot { Body = "StrongKnight", Name = "weapons", Color = "weaponsColor", Normal = "weaponsNormal", Specular = "weaponsSpecular" },
            new Slot { Body = "Paladin", Name = "paladin", Color = "paladinbodyColor", Normal = "paladinbodyNormal", Metallic = "paladinbodyMetallic", Roughness = "paladinbodyRoughness" },
            new Slot { Body = "Paladin", Name = "cloth", Color = "paladinclothColor", Normal = "paladinclothNormal", Roughness = "paladinclothRoughness" },
            new Slot { Body = "Paladin", Name = "weapons", Color = "paladinWeaponsCOlor", Normal = "paladinweaponsNormal", Metallic = "paladinweaponsMetallic", Roughness = "paladinweaponsRoughness" },
            new Slot { Body = "BloodKnight", Name = "Mat", Color = "drakulColor", Normal = "drakulNormal", Metallic = "drakulMetallic", Smoothness = "drakulSmoothness", Occlusion = "1Ambient_Occlusion" },
            new Slot { Body = "SkeletonLord", Name = "body", Color = "bodyColor", Normal = "bodyNormal", Metallic = "bodyMetallic", Roughness = "bodyRoughness" },
            new Slot { Body = "SkeletonLord", Name = "cloth", Color = "clothColor", Normal = "clothNormal", Roughness = "clothRoughness" },
            new Slot { Body = "SkeletonLord", Name = "helmet", Color = "helmetcolor", Normal = "helmetNormal", Metallic = "helmetMetallic", Roughness = "helmetRoughness" },
            new Slot { Body = "SkeletonLord", Name = "sword", Color = "swordColor", Normal = "swordNormal", Metallic = "swordMetallic", Roughness = "swordRoughness" },
            new Slot { Body = "Zombie", Name = "zombie1", Color = "zombie1Color", Normal = "zombie1Normal", Specular = "zombie1Specular", Gloss = 0.3f },
            new Slot { Body = "Ghoul", Name = "Mat", Color = "ghoulColor", Normal = "ghoulNormal", Metallic = "ghoulMetallic", Roughness = "ghoulRoughness", Occlusion = "ghoulAO" }
        };

        public static string BodyPath(string body)
        {
            return BodyRoot + "/" + body + "/" + body + ".fbx";
        }

        public static GameObject Body(string body)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(BodyPath(body));
            if (model == null)
            {
                throw new FileNotFoundException("BodySetup: missing " + BodyPath(body));
            }
            return model;
        }

        public static AnimationClip Clip(string name)
        {
            var paths = AssetDatabase.FindAssets("t:Model", new[] { KevinRoot }).Select(AssetDatabase.GUIDToAssetPath).Append(QuaterniusClips);
            foreach (var path in paths)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
                if (clip != null)
                {
                    return clip;
                }
            }
            throw new InvalidOperationException("BodySetup: no clip " + name);
        }

        public static void Configure()
        {
            EnsureFolder(MatDir);
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var slot in Slots)
                {
                    Texture(slot.Body, slot.Color, TextureImporterType.Default, true, false);
                    Texture(slot.Body, slot.Normal, TextureImporterType.NormalMap, false, false);
                    Texture(slot.Body, slot.Specular, TextureImporterType.Default, true, false);
                    Texture(slot.Body, slot.Metallic, TextureImporterType.Default, false, true);
                    Texture(slot.Body, slot.Roughness, TextureImporterType.Default, false, true);
                    Texture(slot.Body, slot.Smoothness, TextureImporterType.Default, false, true);
                    Texture(slot.Body, slot.Occlusion, TextureImporterType.Default, false, false);
                }
                foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { KevinRoot }).Select(AssetDatabase.GUIDToAssetPath))
                {
                    Clips(path, null);
                }
                Clips(QuaterniusClips, QuaterniusKeep);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            var materials = Slots.ToDictionary(s => s.Body + "/" + s.Name, Build);
            AssetDatabase.SaveAssets();
            foreach (var body in Bodies)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(BodyPath(body));
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                foreach (var slot in Slots.Where(s => s.Body == body))
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), slot.Name), materials[body + "/" + slot.Name]);
                }
                importer.SaveAndReimport();
            }
        }

        private static void Clips(string path, string[] keep)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var clips = new List<ModelImporterClipAnimation>();
            foreach (var clip in importer.defaultClipAnimations)
            {
                var name = clip.takeName;
                var cut = Math.Max(name.LastIndexOf('|'), name.LastIndexOf('@'));
                name = cut >= 0 ? name.Substring(cut + 1) : name;
                if (keep != null && Array.IndexOf(keep, name) < 0)
                {
                    continue;
                }
                var loop = Array.IndexOf(LoopClips, name) >= 0;
                clip.name = name;
                clip.loopTime = loop;
                clip.loopPose = loop;
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = !loop;
                clip.keepOriginalPositionXZ = true;
                clips.Add(clip);
            }
            importer.clipAnimations = clips.ToArray();
            importer.SaveAndReimport();
        }

        private static string TexturePath(string body, string name)
        {
            return BodyRoot + "/" + body + "/Textures/" + name + ".png";
        }

        private static void Texture(string body, string name, TextureImporterType type, bool srgb, bool readable)
        {
            if (name == null)
            {
                return;
            }
            var path = TexturePath(body, name);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                throw new FileNotFoundException("BodySetup: missing " + path);
            }
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.isReadable = readable;
            importer.textureCompression = readable ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = MaxTexture;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }

        private static Material Build(Slot slot)
        {
            var path = MatDir + "/BD_" + slot.Body + "_" + slot.Name + ".mat";
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(slot.Body, slot.Color)));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(slot.Body, slot.Normal)));
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
            if (slot.Specular != null)
            {
                mat.SetFloat("_WorkflowMode", 0f);
                mat.EnableKeyword("_SPECULAR_SETUP");
                mat.SetTexture("_SpecGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(slot.Body, slot.Specular)));
                mat.SetColor("_SpecColor", Color.white);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Smoothness", slot.Gloss);
            }
            else
            {
                mat.SetFloat("_WorkflowMode", 1f);
                mat.DisableKeyword("_SPECULAR_SETUP");
                mat.SetTexture("_MetallicGlossMap", MetalGloss(slot));
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat("_Smoothness", 1f);
            }
            if (slot.Occlusion != null)
            {
                mat.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(slot.Body, slot.Occlusion)));
                mat.SetFloat("_OcclusionStrength", 1f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            mat.SetColor("_EmissionColor", Color.black);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D MetalGloss(Slot slot)
        {
            var outPath = BodyRoot + "/" + slot.Body + "/Textures/" + slot.Name + "_metalgloss.png";
            var metal = slot.Metallic != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(slot.Body, slot.Metallic)) : null;
            var glossName = slot.Smoothness ?? slot.Roughness;
            var gloss = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath(slot.Body, glossName));
            var width = gloss.width;
            var height = gloss.height;
            var glossPixels = gloss.GetPixels();
            var metalPixels = metal != null ? Resize(metal, width, height) : null;
            var invert = slot.Smoothness == null;
            var pixels = new Color32[glossPixels.Length];
            for (var i = 0; i < pixels.Length; i++)
            {
                var m = metalPixels != null ? (byte)Mathf.RoundToInt(Mathf.Clamp01(metalPixels[i].r) * 255f) : (byte)0;
                var g = invert ? 1f - glossPixels[i].r : glossPixels[i].r;
                pixels[i] = new Color32(m, m, m, (byte)Mathf.RoundToInt(Mathf.Clamp01(g) * 255f));
            }
            var map = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            map.SetPixels32(pixels);
            map.Apply();
            File.WriteAllBytes(Path.GetFullPath(outPath), map.EncodeToPNG());
            Object.DestroyImmediate(map);
            AssetDatabase.ImportAsset(outPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(outPath);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = false;
            importer.anisoLevel = 4;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = MaxTexture;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        private static Color[] Resize(Texture2D source, int width, int height)
        {
            if (source.width == width && source.height == height)
            {
                return source.GetPixels();
            }
            var result = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    result[y * width + x] = source.GetPixelBilinear((x + 0.5f) / width, (y + 0.5f) / height);
                }
            }
            return result;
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
