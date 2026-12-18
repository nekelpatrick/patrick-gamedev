using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TechDemo.Editor
{
    public static class ModelProof
    {
        public const string OutEnvironment = "MODEL_PROOF_OUT";
        public const string OutArgument = "-modelProofOut";
        private const int Width = 1600;
        private const int Height = 900;
        private const float GamePitch = 40f;
        private const float GameFieldOfView = 28f;
        private const float GameDistance = 27f;
        private const float ClosePitch = 12f;
        private const float CloseFieldOfView = 28f;
        private const float CloseDistance = 9.5f;
        private const float AbovePitch = 62f;
        private const float PortraitYaw = 160f;
        private const int PortraitSize = 512;
        private const float PortraitPitch = 6f;
        private const float PortraitFieldOfView = 30f;
        private const float PortraitFocus = 0.7f;
        private const float PortraitDistance = 1.25f;
        private const string ResourcesFolder = "Assets/TechDemo/Resources/";
        private const float AboveDistance = 8f;
        private const float Spacing = 1.7f;
        private const float FacingYaw = 200f;
        private const float MinHeight = 1.2f;
        private const float MaxHeight = 2.6f;
        private static readonly float[] Phases = { 0f, 0.25f, 0.5f, 0.75f };
        private static readonly UnitKind[] PortraitKinds = { UnitKind.Templar, UnitKind.Crossbowman, UnitKind.Chaplain };

        private static readonly StringBuilder Log = new StringBuilder();
        private static readonly HashSet<GameObject> Posed = new HashSet<GameObject>();
        private static readonly List<UnityEngine.Object> Toned = new List<UnityEngine.Object>();
        private static int _failures;

        public static void Run()
        {
            Log.Length = 0;
            Posed.Clear();
            _failures = 0;
            var folder = OutFolder();
            try
            {
                Directory.CreateDirectory(folder);
                RunChecked(folder);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("threw " + exception.GetType().Name + ": " + exception.Message);
            }
            finally
            {
                ReleaseTones();
                Line("finished with " + _failures + " failures");
                WriteReport(folder);
            }
            if (_failures > 0)
            {
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                else
                {
                    throw new InvalidOperationException("ModelProof: " + _failures + " checks failed");
                }
            }
        }

        public static void Portraits()
        {
            Log.Length = 0;
            Posed.Clear();
            _failures = 0;
            try
            {
                BakePortraits();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("threw " + exception.GetType().Name + ": " + exception.Message);
            }
            finally
            {
                ReleaseTones();
            }
            Line("portraits finished with " + _failures + " failures");
            if (_failures == 0)
            {
                return;
            }
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
                return;
            }
            throw new InvalidOperationException("ModelProof: " + _failures + " portrait checks failed");
        }

        private static void BakePortraits()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (!RenderCurrentScenesAllowed())
            {
                Fail("open scenes have unsaved changes, no portraits taken");
                return;
            }
            Directory.CreateDirectory(ProjectPath(ResourcesFolder + DemoPaths.Portraits));
            var written = new List<string>();
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var made = new List<UnityEngine.Object>();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                BuildSet(made, false);
                var camera = CreateCamera();
                made.Add(camera.gameObject);
                for (var i = 0; i < PortraitKinds.Length; i++)
                {
                    var path = BakePortrait(camera, PortraitKinds[i]);
                    if (path != null)
                    {
                        written.Add(path);
                    }
                }
            }
            finally
            {
                for (var i = made.Count - 1; i >= 0; i--)
                {
                    if (made[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(made[i]);
                    }
                }
                Restore(setup);
            }
            for (var i = 0; i < written.Count; i++)
            {
                ConfigurePortrait(written[i]);
            }
        }

        private static string BakePortrait(Camera camera, UnitKind kind)
        {
            var name = ModelLibrary.Name(kind);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.CharactersFolder + name + ModelImport.ModelExtension);
            var idlePath = ClipPath(name, "idle");
            var idle = idlePath != null ? LoadClip(idlePath) : null;
            if (prefab == null || idle == null)
            {
                Fail(name + ": no model or idle clip for the portrait");
                return null;
            }
            var row = new List<GameObject>();
            var graphs = new List<PlayableGraph>();
            try
            {
                var instance = Spawn(prefab, Vector3.zero, PortraitYaw);
                row.Add(instance);
                var height = Bounds(instance.GetComponentsInChildren<Renderer>(true)).size.y;
                var graph = Arm(instance, name);
                graphs.Add(graph);
                PoseAt(graph, instance, idle, 0f);
                TurnShieldOut(instance);
                var path = ResourcesFolder + DemoPaths.Portrait(kind) + ".png";
                CaptureMatte(camera, path, Vector3.up * (height * PortraitFocus), height * PortraitDistance);
                return path;
            }
            finally
            {
                Release(row, graphs);
            }
        }

        private static void TurnShieldOut(GameObject instance)
        {
            var shield = FindChild(instance.transform, "Held " + ModelLibrary.PropName(ModelProp.Shield));
            if (shield == null)
            {
                return;
            }
            var face = Vector3.ProjectOnPlane(shield.forward, Vector3.up);
            var wanted = Vector3.ProjectOnPlane(-instance.transform.right, Vector3.up).normalized + Vector3.back;
            if (face.sqrMagnitude < 1e-6f)
            {
                return;
            }
            shield.Rotate(Vector3.up, Vector3.SignedAngle(face, wanted, Vector3.up), Space.World);
        }

        private static Transform FindChild(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }
            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindChild(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        private static void CaptureMatte(Camera camera, string assetPath, Vector3 focus, float distance)
        {
            var rotation = Quaternion.Euler(PortraitPitch, 0f, 0f);
            camera.fieldOfView = PortraitFieldOfView;
            camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
            var onBlack = RenderPixels(camera, Color.black);
            var onWhite = RenderPixels(camera, Color.white);
            var pixels = new Color32[onBlack.Length];
            var solid = 0;
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = PortraitMatte.Combine(onBlack[i], onWhite[i]);
                if (pixels[i].a == 255)
                {
                    solid++;
                }
            }
            var share = (float)solid / pixels.Length;
            Report(share > 0.1f && share < 0.9f, assetPath + ": the figure covers " + Format(share * 100f) + "% of the portrait");
            var image = new Texture2D(PortraitSize, PortraitSize, TextureFormat.RGBA32, false);
            image.SetPixels32(pixels);
            image.Apply();
            File.WriteAllBytes(ProjectPath(assetPath), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            Line("portrait " + assetPath);
        }

        private static Color32[] RenderPixels(Camera camera, Color background)
        {
            camera.backgroundColor = background;
            var target = new RenderTexture(PortraitSize, PortraitSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.antiAliasing = 1;
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(PortraitSize, PortraitSize, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, PortraitSize, PortraitSize), 0, 0);
            image.Apply();
            var pixels = image.GetPixels32();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            return pixels;
        }

        private static void ConfigurePortrait(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Fail(assetPath + ": no texture importer");
                return;
            }
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = PortraitSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            Report(AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) != null, assetPath + ": imported as a texture");
        }

        private static string ProjectPath(string assetPath)
        {
            return Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
        }

        private static void WriteReport(string folder)
        {
            try
            {
                File.WriteAllText(Path.Combine(folder, "modelproof.txt"), Log.ToString());
            }
            catch (Exception exception)
            {
                _failures++;
                Debug.LogError("ModelProof: the report could not be written to " + folder + ": " + exception.Message);
            }
        }

        private static void RunChecked(string folder)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var models = Assets(ModelImport.CharactersFolder);
            var clips = Assets(ModelImport.AnimFolder);
            if (models.Count == 0)
            {
                Fail("no model in " + ModelImport.CharactersFolder);
                return;
            }
            for (var i = 0; i < models.Count; i++)
            {
                Report(!MissingTextures(models[i]), models[i] + ": every material found its albedo on import");
                CheckModel(models[i]);
            }
            for (var i = 0; i < clips.Count; i++)
            {
                CheckClip(clips[i]);
            }
            var props = Assets(ModelImport.PropsFolder);
            for (var i = 0; i < props.Count; i++)
            {
                CheckProp(props[i]);
            }
            if (!RenderCurrentScenesAllowed())
            {
                Fail("open scenes have unsaved changes, no shots taken");
                return;
            }
            Shoot(folder, models);
        }

        private static List<string> Assets(string folder)
        {
            var result = new List<string>();
            var trimmed = folder.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(trimmed))
            {
                return result;
            }
            var guids = AssetDatabase.FindAssets("t:Model", new[] { trimmed });
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (ModelImport.IsCharacterModel(path) || ModelImport.IsClipModel(path) || ModelImport.IsPropModel(path))
                {
                    result.Add(path);
                }
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        private static bool MissingTextures(string path)
        {
            var objects = AssetDatabase.LoadAllAssetsAtPath(path);
            var folder = path.Substring(0, path.LastIndexOf('/') + 1);
            for (var i = 0; i < objects.Length; i++)
            {
                var material = objects[i] as Material;
                if (material == null)
                {
                    continue;
                }
                var albedo = ModelImport.TexturePath(folder, material.name, ModelImport.AlbedoSuffix);
                if (material.GetTexture("_BaseMap") == null && AssetDatabase.LoadAssetAtPath<Texture2D>(albedo) != null)
                {
                    return true;
                }
            }
            return false;
        }

        private static void CheckModel(string path)
        {
            var kind = Path.GetFileNameWithoutExtension(path);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Report(importer != null && importer.animationType == ModelImporterAnimationType.Human, kind + ": imported as Humanoid");
            var avatar = FindSub<Avatar>(path);
            Report(avatar != null && avatar.isValid && avatar.isHuman, kind + ": avatar valid and human");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Fail(kind + ": no prefab");
                return;
            }
            var instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var triangles = 0;
                var materials = 0;
                var textured = 0;
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                for (var i = 0; i < renderers.Length; i++)
                {
                    var mesh = SharedMesh(renderers[i]);
                    if (mesh != null)
                    {
                        triangles += TriangleCount(mesh);
                    }
                    var shared = renderers[i].sharedMaterials;
                    for (var m = 0; m < shared.Length; m++)
                    {
                        if (shared[m] == null)
                        {
                            continue;
                        }
                        materials++;
                        var lit = shared[m].shader != null && shared[m].shader.name == RenderMaterialSetup.LitShaderName;
                        var hasBase = shared[m].GetTexture("_BaseMap") != null;
                        if (lit && hasBase)
                        {
                            textured++;
                        }
                        Line(kind + ": material " + shared[m].name + " shader " + (shared[m].shader != null ? shared[m].shader.name : "none")
                            + " base " + Has(shared[m], "_BaseMap") + " normal " + Has(shared[m], "_BumpMap") + " mask " + Has(shared[m], "_MetallicGlossMap")
                            + " smoothness " + Format(shared[m].GetFloat("_Smoothness")));
                    }
                }
                Report(materials > 0 && textured == materials, kind + ": " + textured + " of " + materials + " materials are URP Lit with an albedo");
                Line(kind + ": triangles " + triangles);
                var bounds = Bounds(renderers);
                Report(bounds.min.y > -0.05f && bounds.min.y < 0.08f, kind + ": feet at y " + Format(bounds.min.y));
                Report(bounds.size.y > MinHeight && bounds.size.y < MaxHeight, kind + ": height " + Format(bounds.size.y) + " m");
                var animator = instance.GetComponent<Animator>();
                if (animator != null && animator.isHuman)
                {
                    var foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                    var toes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                    var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                    if (foot != null && toes != null)
                    {
                        var ahead = toes.position.z - foot.position.z;
                        Report(ahead > 0f, kind + ": faces +Z (left toes " + Format(ahead) + " m ahead of the ankle)");
                    }
                    if (hips != null)
                    {
                        Line(kind + ": hips at " + Format(hips.position.x) + ", " + Format(hips.position.y) + ", " + Format(hips.position.z));
                    }
                }
                else
                {
                    Fail(kind + ": no human Animator on the prefab root");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void CheckProp(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var filter = prefab != null ? prefab.GetComponentInChildren<MeshFilter>() : null;
            var look = prefab != null ? prefab.GetComponentInChildren<MeshRenderer>() : null;
            if (filter == null || filter.sharedMesh == null || look == null)
            {
                Fail("prop " + name + ": no mesh");
                return;
            }
            var material = look.sharedMaterial;
            var lit = material != null && material.shader != null && material.shader.name == RenderMaterialSetup.LitShaderName;
            Report(lit && material.GetTexture("_BaseMap") != null && material.GetTexture("_MetallicGlossMap") != null, "prop " + name + ": URP Lit with albedo and mask");
            var size = filter.sharedMesh.bounds.size;
            Line("prop " + name + ": triangles " + TriangleCount(filter.sharedMesh) + ", size " + Format(size.x) + " x " + Format(size.y) + " x " + Format(size.z) + " m");
        }

        private static void CheckClip(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Report(importer != null && importer.animationType == ModelImporterAnimationType.Human, "clip " + name + ": imported as Humanoid");
            var avatar = FindSub<Avatar>(path);
            Report(avatar != null && avatar.isValid && avatar.isHuman, "clip " + name + ": source avatar valid and human");
            var clip = LoadClip(path);
            if (clip == null)
            {
                Fail("clip " + name + ": no clip named " + name);
                return;
            }
            Report(clip.humanMotion, "clip " + name + ": human motion");
            Report(clip.isLooping == ModelImport.Loops(name), "clip " + name + ": loop " + clip.isLooping + ", length " + Format(clip.length) + " s, " + Format(clip.frameRate) + " fps");
        }

        public static AnimationClip LoadClip(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var objects = AssetDatabase.LoadAllAssetsAtPath(path);
            for (var i = 0; i < objects.Length; i++)
            {
                var clip = objects[i] as AnimationClip;
                if (clip != null && clip.name == name)
                {
                    return clip;
                }
            }
            return null;
        }

        private static T FindSub<T>(string path) where T : UnityEngine.Object
        {
            var objects = AssetDatabase.LoadAllAssetsAtPath(path);
            for (var i = 0; i < objects.Length; i++)
            {
                var found = objects[i] as T;
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        private static Mesh SharedMesh(Renderer renderer)
        {
            var skinned = renderer as SkinnedMeshRenderer;
            if (skinned != null)
            {
                return skinned.sharedMesh;
            }
            var filter = renderer.GetComponent<MeshFilter>();
            return filter != null ? filter.sharedMesh : null;
        }

        private static Bounds Bounds(Renderer[] renderers)
        {
            var bounds = new Bounds();
            var any = false;
            for (var i = 0; i < renderers.Length; i++)
            {
                var b = renderers[i].bounds;
                var skinned = renderers[i] as SkinnedMeshRenderer;
                if (skinned != null && skinned.sharedMesh != null)
                {
                    b = TransformBounds(skinned.transform, skinned.sharedMesh.bounds);
                }
                if (!any)
                {
                    bounds = b;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(b);
                }
            }
            return bounds;
        }

        private static Bounds TransformBounds(Transform transform, Bounds local)
        {
            var result = new Bounds(transform.TransformPoint(local.center), Vector3.zero);
            for (var i = 0; i < 8; i++)
            {
                var corner = local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                result.Encapsulate(transform.TransformPoint(corner));
            }
            return result;
        }

        private static string Has(Material material, string property)
        {
            return material.HasProperty(property) && material.GetTexture(property) != null ? "yes" : "no";
        }

        private static bool RenderCurrentScenesAllowed()
        {
            if (Application.isBatchMode)
            {
                return true;
            }
            return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        private static void Shoot(string folder, List<string> models)
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var made = new List<UnityEngine.Object>();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                BuildSet(made, true);
                var camera = CreateCamera();
                made.Add(camera.gameObject);
                ShootModels(camera, folder, models);
                ShootClips(camera, folder, models);
                ShootAim(camera, folder, models);
                ShootPortraits(camera, folder, models);
            }
            finally
            {
                for (var i = made.Count - 1; i >= 0; i--)
                {
                    if (made[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(made[i]);
                    }
                }
                Restore(setup);
            }
        }

        private static void Restore(SceneSetup[] setup)
        {
            var saved = new List<SceneSetup>();
            for (var i = 0; i < setup.Length; i++)
            {
                if (!string.IsNullOrEmpty(setup[i].path))
                {
                    saved.Add(setup[i]);
                }
            }
            if (saved.Count == 0)
            {
                return;
            }
            var active = false;
            for (var i = 0; i < saved.Count; i++)
            {
                active |= saved[i].isActive;
            }
            if (!active)
            {
                saved[0].isActive = true;
            }
            EditorSceneManager.RestoreSceneManagerSetup(saved.ToArray());
        }

        private static void ShootModels(Camera camera, string folder, List<string> models)
        {
            var lineup = new List<GameObject>();
            var graphs = new List<PlayableGraph>();
            try
            {
                for (var i = 0; i < models.Count; i++)
                {
                    var kind = Path.GetFileNameWithoutExtension(models[i]);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(models[i]);
                    if (prefab == null)
                    {
                        continue;
                    }
                    var walkPath = WalkClipPath(kind);
                    var walk = walkPath != null ? LoadClip(walkPath) : null;
                    Line(kind + ": walk clip " + (walk != null ? walkPath : "none, rest pose shown"));
                    var row = new List<GameObject>();
                    var rowGraphs = new List<PlayableGraph>();
                    try
                    {
                        for (var p = 0; p < Phases.Length; p++)
                        {
                            var x = (p - (Phases.Length - 1) * 0.5f) * Spacing;
                            var instance = Spawn(prefab, new Vector3(x, 0f, 0f), FacingYaw);
                            row.Add(instance);
                            var graph = Arm(instance, kind);
                            if (walk != null)
                            {
                                PoseAt(graph, instance, walk, Phases[p] * walk.length);
                            }
                            rowGraphs.Add(graph);
                        }
                        Capture(camera, folder, kind + "-game", Vector3.up * 0.9f, GamePitch, 0f, GameDistance, GameFieldOfView);
                        Capture(camera, folder, kind + "-close", Vector3.up * 0.95f, ClosePitch, 0f, CloseDistance, CloseFieldOfView);
                        Capture(camera, folder, kind + "-close-back", Vector3.up * 0.95f, ClosePitch, 180f, CloseDistance, CloseFieldOfView);
                        Capture(camera, folder, kind + "-above", Vector3.up * 0.9f, AbovePitch, 0f, AboveDistance, CloseFieldOfView);
                    }
                    finally
                    {
                        Release(row, rowGraphs);
                    }
                }
                for (var i = 0; i < models.Count; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(models[i]);
                    if (prefab == null)
                    {
                        continue;
                    }
                    var kind = Path.GetFileNameWithoutExtension(models[i]);
                    var x = (i - (models.Count - 1) * 0.5f) * Spacing;
                    var instance = Spawn(prefab, new Vector3(x, 0f, 0f), FacingYaw);
                    lineup.Add(instance);
                    var graph = Arm(instance, kind);
                    graphs.Add(graph);
                    var idlePath = ClipPath(kind, "idle");
                    var idle = idlePath != null ? LoadClip(idlePath) : null;
                    if (idle != null)
                    {
                        PoseAt(graph, instance, idle, 0f);
                    }
                }
                var lineupDistance = Mathf.Max(CloseDistance, models.Count * Spacing * 1.25f);
                Capture(camera, folder, "lineup-close", Vector3.up * 0.95f, ClosePitch, 0f, lineupDistance, CloseFieldOfView);
                Capture(camera, folder, "lineup-game", Vector3.up * 0.9f, GamePitch, 0f, GameDistance, GameFieldOfView);
            }
            finally
            {
                Release(lineup, graphs);
            }
        }

        private static void ShootAim(Camera camera, string folder, List<string> models)
        {
            for (var i = 0; i < models.Count; i++)
            {
                var kind = Path.GetFileNameWithoutExtension(models[i]);
                if (!TryKind(kind, out var unit) || CardKindTraits.HeldProp(unit) != ModelProp.Crossbow)
                {
                    continue;
                }
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(models[i]);
                var path = ClipPath(kind, ModelLibrary.AttackClip(unit));
                var clip = path != null ? LoadClip(path) : null;
                if (prefab == null || clip == null)
                {
                    continue;
                }
                var row = new List<GameObject>();
                var graphs = new List<PlayableGraph>();
                try
                {
                    var instance = Spawn(prefab, Vector3.zero, 0f);
                    row.Add(instance);
                    var graph = Arm(instance, kind);
                    graphs.Add(graph);
                    if (!Aim(graph, instance, clip, out var aimTime, out var aimYaw))
                    {
                        Fail(kind + ": no aim found in " + clip.name);
                        continue;
                    }
                    instance.transform.rotation = Quaternion.Euler(0f, 90f - aimYaw, 0f);
                    PoseAt(graph, instance, clip, aimTime);
                    Grip(instance);
                    Line(kind + ": aims at " + Format(aimTime) + " s, " + Format(aimYaw) + " deg from the root");
                    Capture(camera, folder, kind + "-aim", Vector3.up * 1.2f, ClosePitch, 0f, CloseDistance * 0.5f, CloseFieldOfView);
                    Capture(camera, folder, kind + "-aim-game", Vector3.up * 0.9f, GamePitch, 30f, GameDistance * 0.5f, GameFieldOfView);
                }
                finally
                {
                    Release(row, graphs);
                }
            }
        }

        private static void Grip(GameObject instance)
        {
            var animator = instance.GetComponent<Animator>();
            var hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            var crossbow = hand != null ? hand.Find("Held " + ModelLibrary.PropName(ModelProp.Crossbow)) : null;
            if (crossbow == null)
            {
                Fail(instance.name + ": no crossbow in the right hand to grip");
                return;
            }
            var free = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            ModelReach.Grip(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), free, crossbow, instance.transform, 1f);
            var miss = free != null ? Vector3.Distance(free.position, crossbow.TransformPoint(ModelReach.StockPoint)) : 1f;
            Report(miss < 0.02f, instance.name + ": the free hand holds the crossbow stock, " + Format(miss) + " m off");
        }

        private static void ShootPortraits(Camera camera, string folder, List<string> models)
        {
            for (var i = 0; i < models.Count; i++)
            {
                var kind = Path.GetFileNameWithoutExtension(models[i]);
                if (!TryKind(kind, out var unit) || (unit != UnitKind.Templar && unit != UnitKind.Crossbowman && unit != UnitKind.Chaplain))
                {
                    continue;
                }
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(models[i]);
                var idlePath = ClipPath(kind, "idle");
                var idle = idlePath != null ? LoadClip(idlePath) : null;
                if (prefab == null || idle == null)
                {
                    continue;
                }
                var row = new List<GameObject>();
                var graphs = new List<PlayableGraph>();
                try
                {
                    var instance = Spawn(prefab, Vector3.zero, PortraitYaw);
                    row.Add(instance);
                    var height = Bounds(instance.GetComponentsInChildren<Renderer>(true)).size.y;
                    var graph = Arm(instance, kind);
                    graphs.Add(graph);
                    PoseAt(graph, instance, idle, 0f);
                    Capture(camera, folder, kind + "-portrait", Vector3.up * (height * 0.78f), 6f, 0f, height * 1.05f, 30f);
                }
                finally
                {
                    Release(row, graphs);
                }
            }
        }

        private static void Release(List<GameObject> instances, List<PlayableGraph> graphs)
        {
            for (var g = 0; g < graphs.Count; g++)
            {
                if (graphs[g].IsValid())
                {
                    graphs[g].Destroy();
                }
            }
            for (var r = 0; r < instances.Count; r++)
            {
                UnityEngine.Object.DestroyImmediate(instances[r]);
            }
        }

        private static void ShootClips(Camera camera, string folder, List<string> models)
        {
            var pilot = models[0];
            for (var i = 0; i < models.Count; i++)
            {
                if (Path.GetFileNameWithoutExtension(models[i]) == "templar")
                {
                    pilot = models[i];
                }
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pilot);
            if (prefab == null)
            {
                return;
            }
            var row = new List<GameObject>();
            var graphs = new List<PlayableGraph>();
            try
            {
                var clips = ModelImport.SharedClips;
                for (var i = 0; i < clips.Length; i++)
                {
                    var path = ClipPath(Path.GetFileNameWithoutExtension(pilot), clips[i]);
                    var clip = path != null ? LoadClip(path) : null;
                    if (clip == null)
                    {
                        Line("clip sheet: " + clips[i] + " missing");
                        continue;
                    }
                    var x = (i - (clips.Length - 1) * 0.5f) * Spacing;
                    var instance = Spawn(prefab, new Vector3(x, 0f, 0f), 180f);
                    row.Add(instance);
                    graphs.Add(Pose(instance, clip, clip.length * 0.4f));
                    Line("clip sheet: " + clips[i] + " at x " + Format(x) + ", torso turned " + Format(TorsoTurn(instance)) + " deg from the root");
                }
                var distance = Mathf.Max(CloseDistance, clips.Length * Spacing * 1.25f);
                Capture(camera, folder, "clips-front", Vector3.up * 0.95f, ClosePitch, 0f, distance, CloseFieldOfView);
                Capture(camera, folder, "clips-game", Vector3.up * 0.9f, GamePitch, 0f, GameDistance, GameFieldOfView);
            }
            finally
            {
                for (var g = 0; g < graphs.Count; g++)
                {
                    graphs[g].Destroy();
                }
                for (var r = 0; r < row.Count; r++)
                {
                    UnityEngine.Object.DestroyImmediate(row[r]);
                }
            }
        }

        private static float TorsoTurn(GameObject instance)
        {
            var animator = instance.GetComponent<Animator>();
            if (animator == null || !animator.isHuman)
            {
                return 0f;
            }
            var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (left == null || right == null)
            {
                return 0f;
            }
            var across = right.position - left.position;
            across.y = 0f;
            var facing = Vector3.Cross(across, Vector3.up);
            var root = instance.transform.forward;
            root.y = 0f;
            return Vector3.SignedAngle(root, facing, Vector3.up);
        }

        private static string WalkClipPath(string kind)
        {
            return ClipPath(kind, "walk");
        }

        public static string ClipPath(string kind, string clip)
        {
            var own = ModelImport.AnimFolder + kind + "_" + clip + ModelImport.ModelExtension;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(own) != null)
            {
                return own;
            }
            var shared = ModelImport.AnimFolder + clip + ModelImport.ModelExtension;
            return AssetDatabase.LoadAssetAtPath<GameObject>(shared) != null ? shared : null;
        }

        private static GameObject Spawn(GameObject prefab, Vector3 position, float yaw)
        {
            var instance = UnityEngine.Object.Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f));
            var skinned = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (var i = 0; i < skinned.Length; i++)
            {
                skinned[i].updateWhenOffscreen = true;
                skinned[i].shadowCastingMode = ShadowCastingMode.On;
            }
            var animator = instance.GetComponent<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            return instance;
        }

        private static PlayableGraph NewGraph(GameObject instance)
        {
            var graph = PlayableGraph.Create("ModelProof");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var animator = instance.GetComponent<Animator>();
            if (animator != null)
            {
                AnimationPlayableOutput.Create(graph, "pose", animator);
            }
            return graph;
        }

        private static PlayableGraph Pose(GameObject instance, AnimationClip clip, float time)
        {
            var graph = NewGraph(instance);
            PoseAt(graph, instance, clip, time);
            return graph;
        }

        private static AnimationClipPlayable Source(PlayableGraph graph, AnimationClip clip)
        {
            var output = graph.GetOutputByType<AnimationPlayableOutput>(0);
            var old = output.GetSourcePlayable();
            if (old.IsValid())
            {
                graph.DestroyPlayable(old);
            }
            var playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(true);
            output.SetSourcePlayable(playable);
            graph.Play();
            return playable;
        }

        private static void PoseAt(PlayableGraph graph, GameObject instance, AnimationClip clip, float time)
        {
            var animator = instance.GetComponent<Animator>();
            if (animator == null || graph.GetOutputCount() == 0)
            {
                return;
            }
            var hand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            var before = hand != null ? hand.position : Vector3.zero;
            var playable = Source(graph, clip);
            playable.SetTime(time);
            graph.Evaluate(0f);
            if (!Posed.Add(instance))
            {
                return;
            }
            var moved = hand != null ? Vector3.Distance(before, hand.position) : 0f;
            var route = "graph";
            if (moved < 0.01f)
            {
                clip.SampleAnimation(instance, time);
                moved = hand != null ? Vector3.Distance(before, hand.position) : 0f;
                route = "SampleAnimation";
            }
            Report(moved > 0.03f, instance.name + ": " + clip.name + " at " + Format(time) + " s moved the left hand " + Format(moved) + " m by " + route);
        }

        private static int TriangleCount(Mesh mesh)
        {
            var triangles = 0;
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                triangles += (int)(mesh.GetIndexCount(s) / 3);
            }
            return triangles;
        }

        private static bool Aim(PlayableGraph graph, GameObject instance, AnimationClip clip, out float aimTime, out float aimYaw)
        {
            aimTime = -1f;
            aimYaw = 0f;
            var animator = instance.GetComponent<Animator>();
            if (animator == null || !animator.isHuman || graph.GetOutputCount() == 0)
            {
                return false;
            }
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hips == null || leftHand == null || rightHand == null)
            {
                return false;
            }
            var height = Bounds(instance.GetComponentsInChildren<Renderer>(true)).size.y;
            var count = Mathf.Clamp(Mathf.RoundToInt(clip.length * 30f), 8, 240);
            var step = clip.length / count;
            var left = new Vector3[count];
            var right = new Vector3[count];
            var playable = Source(graph, clip);
            var inverse = Quaternion.Inverse(instance.transform.rotation);
            for (var i = 0; i < count; i++)
            {
                playable.SetTime(i * step);
                graph.Evaluate(0f);
                left[i] = inverse * (leftHand.position - hips.position);
                right[i] = inverse * (rightHand.position - hips.position);
            }
            if (!ModelMotionMath.AimWindow(left, right, count, height * ModelGear.AimLift, height * ModelGear.AimReach, out var from, out var to))
            {
                return false;
            }
            aimTime = (from + to) * 0.5f * step;
            aimYaw = ModelMotionMath.AimYaw(left, right, from, to);
            return true;
        }

        private static PlayableGraph Arm(GameObject instance, string kind)
        {
            var graph = Equip(instance, kind);
            if (TryKind(kind, out var unit))
            {
                Tone(instance, unit);
            }
            return graph;
        }

        private static void Tone(GameObject instance, UnitKind unit)
        {
            var host = new GameObject("ModelProof Tone");
            host.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var tone = new ModelTone(host.AddComponent<CardSystem>().TeamTone(CardKindStyle.For(unit).Rust), Toned);
                tone.Paint(instance.GetComponentsInChildren<Renderer>(true));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private static void ReleaseTones()
        {
            for (var i = 0; i < Toned.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(Toned[i]);
            }
            Toned.Clear();
        }

        private static PlayableGraph Equip(GameObject instance, string kind)
        {
            var graph = NewGraph(instance);
            var animator = instance.GetComponent<Animator>();
            if (!TryKind(kind, out var unit) || animator == null || !animator.isHuman)
            {
                return graph;
            }
            var held = CardKindTraits.HeldProp(unit);
            var arm = CardKindTraits.ArmProp(unit);
            if (!ModelGear.Fitted(held) && !ModelGear.Fitted(arm))
            {
                return graph;
            }
            var idlePath = ClipPath(kind, "idle");
            var idle = idlePath != null ? LoadClip(idlePath) : null;
            var attackPath = ClipPath(kind, ModelLibrary.AttackClip(unit));
            var attack = attackPath != null ? LoadClip(attackPath) : null;
            if (held == ModelProp.Crossbow && attack != null && Aim(graph, instance, attack, out var aimTime, out _))
            {
                PoseAt(graph, instance, attack, aimTime);
            }
            else if (idle != null)
            {
                PoseAt(graph, instance, idle, 0f);
            }
            Wear(instance, animator, held, kind);
            if (ModelGear.Fitted(arm) && idle != null)
            {
                PoseAt(graph, instance, idle, 0f);
            }
            Wear(instance, animator, arm, kind);
            return graph;
        }

        private static void Wear(GameObject instance, Animator animator, ModelProp prop, string kind)
        {
            if (!ModelGear.Fitted(prop))
            {
                return;
            }
            var source = ModelLibrary.LoadProp(prop);
            var filter = source != null ? source.GetComponentInChildren<MeshFilter>() : null;
            var look = source != null ? source.GetComponentInChildren<MeshRenderer>() : null;
            var bone = animator.GetBoneTransform(ModelGear.Bone(prop));
            if (filter == null || filter.sharedMesh == null || look == null || look.sharedMaterial == null || bone == null)
            {
                Fail(kind + ": the " + ModelLibrary.PropName(prop) + " could not be worn");
                return;
            }
            if (!ModelGear.Place(prop, animator, instance.transform, out var position, out var rotation))
            {
                Fail(kind + ": no place for the " + ModelLibrary.PropName(prop));
                return;
            }
            var host = new GameObject("Held " + ModelLibrary.PropName(prop));
            host.transform.SetParent(bone, false);
            var scale = instance.transform.lossyScale.x / Mathf.Max(1e-4f, bone.lossyScale.x);
            host.transform.localScale = new Vector3(scale, scale, scale);
            host.transform.SetPositionAndRotation(position, rotation);
            host.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var renderer = host.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = look.sharedMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            Line(kind + ": wears the " + ModelLibrary.PropName(prop) + ", " + TriangleCount(filter.sharedMesh) + " triangles");
        }

        private static bool TryKind(string name, out UnitKind kind)
        {
            for (var k = 0; k < CardFactory.KindCount; k++)
            {
                if (ModelLibrary.Name((UnitKind)k) == name)
                {
                    kind = (UnitKind)k;
                    return true;
                }
            }
            kind = default;
            return false;
        }

        private static void BuildSet(List<UnityEngine.Object> made, bool withGround)
        {
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.38f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.22f, 0.2f);
            RenderSettings.ambientGroundColor = new Color(0.09f, 0.08f, 0.07f);

            var sun = new GameObject("Sun").AddComponent<Light>();
            made.Add(sun.gameObject);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = withGround ? Quaternion.Euler(48f, 145f, 0f) : Quaternion.Euler(35f, 25f, 0f);

            var torch = new GameObject("Torch").AddComponent<Light>();
            made.Add(torch.gameObject);
            torch.type = LightType.Point;
            torch.color = new Color(1f, 0.58f, 0.28f);
            torch.intensity = 4f;
            torch.range = 9f;
            torch.shadows = LightShadows.Soft;
            torch.transform.position = withGround ? new Vector3(-3.5f, 2.2f, -2.5f) : new Vector3(3f, 2.4f, 2.5f);
            if (!withGround)
            {
                return;
            }

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            made.Add(ground);
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            var dirt = Resources.Load<Material>(DemoPaths.DirtMaterial);
            var renderer = ground.GetComponent<Renderer>();
            if (dirt != null)
            {
                renderer.sharedMaterial = dirt;
            }
            else
            {
                var plain = new Material(Shader.Find(RenderMaterialSetup.LitShaderName));
                made.Add(plain);
                plain.SetColor("_BaseColor", new Color(0.32f, 0.28f, 0.24f));
                renderer.sharedMaterial = plain;
            }
        }

        private static Camera CreateCamera()
        {
            var host = new GameObject("ProofCamera");
            var camera = host.AddComponent<Camera>();
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 200f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.16f, 0.17f);
            var data = camera.GetUniversalAdditionalCameraData();
            data.SetRenderer(DemoPaths.Renderer3DIndex);
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderShadows = true;
            return camera;
        }

        private static void Capture(Camera camera, string folder, string label, Vector3 focus, float pitch, float yaw, float distance, float fieldOfView)
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            camera.fieldOfView = fieldOfView;
            camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.antiAliasing = 1;
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            var path = Path.Combine(folder, label + ".png");
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            Line("shot " + path);
        }

        private static string OutFolder()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == OutArgument)
                {
                    return args[i + 1];
                }
            }
            var fromEnvironment = Environment.GetEnvironmentVariable(OutEnvironment);
            if (!string.IsNullOrEmpty(fromEnvironment))
            {
                return fromEnvironment;
            }
            return Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "ModelProof");
        }

        private static void Report(bool ok, string message)
        {
            if (ok)
            {
                Line("ok   " + message);
            }
            else
            {
                Fail(message);
            }
        }

        private static void Fail(string message)
        {
            _failures++;
            Line("FAIL " + message);
        }

        private static void Line(string message)
        {
            Log.AppendLine(message);
            Debug.Log("MODELPROOF " + message);
        }

        private static string Format(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
