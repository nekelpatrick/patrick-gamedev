using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UrpLitGUI = UnityEditor.Rendering.Universal.ShaderGUI.LitGUI;

namespace TechDemo.Editor
{
    public sealed class ModelImport : AssetPostprocessor
    {
        public const string Root = "Assets/TechDemo/Resources/TechDemo/Models/";
        public const string CharactersFolder = Root + "Characters/";
        public const string AnimFolder = Root + "Anim/";
        public const string AlbedoSuffix = "_albedo";
        public const string NormalSuffix = "_normal";
        public const string MaskSuffix = "_mask";
        public const string ModelExtension = ".fbx";
        public const string TextureExtension = ".png";
        public const int TextureMaxSize = 2048;
        public const float Smoothness = 0.5f;
        public const float BareSmoothness = 0.2f;
        public static readonly string[] SharedClips = { "idle", "walk", "run", "attack_sword", "attack_shoot", "attack_claw", "hit", "shamble" };
        public static readonly string[] LoopingClips = { "idle", "walk", "run", "shamble" };
        private const uint ImportVersion = 1;
        private const int Order = 100;

        public override uint GetVersion()
        {
            return ImportVersion;
        }

        public override int GetPostprocessOrder()
        {
            return Order;
        }

        public static bool InFolder(string path, string folder)
        {
            return path != null
                && path.StartsWith(folder, StringComparison.Ordinal)
                && path.IndexOf('/', folder.Length) < 0;
        }

        public static bool IsCharacterModel(string path)
        {
            return InFolder(path, CharactersFolder) && path.EndsWith(ModelExtension, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsClipModel(string path)
        {
            return InFolder(path, AnimFolder) && path.EndsWith(ModelExtension, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsCharacterTexture(string path)
        {
            return InFolder(path, CharactersFolder) && path.EndsWith(TextureExtension, StringComparison.OrdinalIgnoreCase);
        }

        public static string BaseClip(string clipName)
        {
            for (var i = 0; i < SharedClips.Length; i++)
            {
                if (clipName == SharedClips[i])
                {
                    return clipName;
                }
            }
            for (var i = 0; i < SharedClips.Length; i++)
            {
                if (clipName.EndsWith("_" + SharedClips[i], StringComparison.Ordinal))
                {
                    return SharedClips[i];
                }
            }
            return clipName;
        }

        public static bool Loops(string clipName)
        {
            var shared = BaseClip(clipName);
            for (var i = 0; i < LoopingClips.Length; i++)
            {
                if (shared == LoopingClips[i])
                {
                    return true;
                }
            }
            return false;
        }

        public static string TexturePath(string folder, string materialName, string suffix)
        {
            return folder + materialName + suffix + TextureExtension;
        }

        private void OnPreprocessModel()
        {
            var importer = assetImporter as ModelImporter;
            if (importer == null)
            {
                return;
            }
            var character = IsCharacterModel(assetPath);
            var clip = IsClipModel(assetPath);
            if (!character && !clip)
            {
                return;
            }
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.useFileUnits = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            importer.importConstraints = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.weldVertices = true;
            importer.skinWeights = ModelImporterSkinWeights.Standard;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            if (character)
            {
                importer.importAnimation = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            }
            else
            {
                importer.importAnimation = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.animationCompression = ModelImporterAnimationCompression.Optimal;
                importer.resampleCurves = true;
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!IsClipModel(assetPath))
            {
                return;
            }
            var importer = assetImporter as ModelImporter;
            if (importer == null)
            {
                return;
            }
            var defaults = importer.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0)
            {
                Debug.LogWarning("ModelImport: no take in " + assetPath);
                return;
            }
            var source = defaults[0];
            for (var i = 1; i < defaults.Length; i++)
            {
                if (defaults[i].lastFrame - defaults[i].firstFrame > source.lastFrame - source.firstFrame)
                {
                    source = defaults[i];
                }
            }
            var name = Path.GetFileNameWithoutExtension(assetPath);
            var loop = Loops(name);
            source.name = name;
            source.loopTime = loop;
            source.loopPose = loop;
            source.lockRootRotation = true;
            source.keepOriginalOrientation = true;
            source.lockRootHeightY = true;
            source.keepOriginalPositionY = true;
            source.heightFromFeet = false;
            source.lockRootPositionXZ = loop;
            source.keepOriginalPositionXZ = true;
            source.mirror = false;
            importer.clipAnimations = new[] { source };
        }

        private void OnPreprocessTexture()
        {
            if (!IsCharacterTexture(assetPath))
            {
                return;
            }
            var importer = assetImporter as TextureImporter;
            if (importer == null)
            {
                return;
            }
            var name = Path.GetFileNameWithoutExtension(assetPath);
            var normal = name.EndsWith(NormalSuffix, StringComparison.Ordinal);
            var mask = name.EndsWith(MaskSuffix, StringComparison.Ordinal);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = !normal && !mask;
            importer.alphaSource = mask ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            importer.npotScale = TextureImporterNPOTScale.ToNearest;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = TextureMaxSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.crunchedCompression = false;
        }

        private void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!IsCharacterModel(assetPath))
            {
                return;
            }
            var shader = Shader.Find(RenderMaterialSetup.LitShaderName);
            if (shader == null)
            {
                Debug.LogWarning("ModelImport: shader " + RenderMaterialSetup.LitShaderName + " not found for " + assetPath);
                return;
            }
            material.shader = shader;
            var folder = assetPath.Substring(0, assetPath.LastIndexOf('/') + 1);
            var name = string.IsNullOrEmpty(description.materialName) ? Path.GetFileNameWithoutExtension(assetPath) : description.materialName;
            var albedo = LoadTexture(folder, name, AlbedoSuffix);
            var normal = LoadTexture(folder, name, NormalSuffix);
            var mask = LoadTexture(folder, name, MaskSuffix);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_MainTex", albedo);
            material.SetFloat("_WorkflowMode", 1f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Cull", 2f);
            material.SetFloat("_ReceiveShadows", 1f);
            material.SetFloat("_SpecularHighlights", 1f);
            material.SetFloat("_EnvironmentReflections", 1f);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetTexture("_OcclusionMap", mask);
            material.SetFloat("_OcclusionStrength", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", mask != null ? Smoothness : BareSmoothness);
            BaseShaderGUI.SetMaterialKeywords(material, UrpLitGUI.SetMaterialKeywords);
            if (albedo == null)
            {
                Debug.LogWarning("ModelImport: no " + TexturePath(folder, name, AlbedoSuffix) + " for " + assetPath + " yet, reimport the model once it exists");
            }
        }

        private Texture2D LoadTexture(string folder, string materialName, string suffix)
        {
            var path = TexturePath(folder, materialName, suffix);
            context.DependsOnArtifact(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
