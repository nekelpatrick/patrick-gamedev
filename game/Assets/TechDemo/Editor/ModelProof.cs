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
        private const float Spacing = 1.7f;
        private const float FacingYaw = 200f;
        private const float MinHeight = 1.2f;
        private const float MaxHeight = 2.6f;
        private static readonly float[] Phases = { 0f, 0.25f, 0.5f, 0.75f };

        private static readonly StringBuilder Log = new StringBuilder();
        private static int _failures;

        public static void Run()
        {
            Log.Length = 0;
            _failures = 0;
            var folder = OutFolder();
            Directory.CreateDirectory(folder);
            try
            {
                RunChecked(folder);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail("threw " + exception.GetType().Name + ": " + exception.Message);
            }
            Line("finished with " + _failures + " failures");
            File.WriteAllText(Path.Combine(folder, "modelproof.txt"), Log.ToString());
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
                if (ModelImport.IsCharacterModel(path) || ModelImport.IsClipModel(path))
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
                        for (var s = 0; s < mesh.subMeshCount; s++)
                        {
                            triangles += (int)(mesh.GetIndexCount(s) / 3);
                        }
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
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSet();
            var camera = CreateCamera();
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
                    for (var p = 0; p < Phases.Length; p++)
                    {
                        var x = (p - (Phases.Length - 1) * 0.5f) * Spacing;
                        var instance = Spawn(prefab, new Vector3(x, 0f, 0f), FacingYaw);
                        row.Add(instance);
                        if (walk != null)
                        {
                            rowGraphs.Add(Pose(instance, walk, Phases[p] * walk.length));
                        }
                    }
                    Capture(camera, folder, kind + "-game", Vector3.up * 0.9f, GamePitch, 0f, GameDistance, GameFieldOfView);
                    Capture(camera, folder, kind + "-close", Vector3.up * 0.95f, ClosePitch, 0f, CloseDistance, CloseFieldOfView);
                    Capture(camera, folder, kind + "-close-back", Vector3.up * 0.95f, ClosePitch, 180f, CloseDistance, CloseFieldOfView);
                    for (var g = 0; g < rowGraphs.Count; g++)
                    {
                        rowGraphs[g].Destroy();
                    }
                    for (var r = 0; r < row.Count; r++)
                    {
                        UnityEngine.Object.DestroyImmediate(row[r]);
                    }
                }
                for (var i = 0; i < models.Count; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(models[i]);
                    if (prefab == null)
                    {
                        continue;
                    }
                    var x = (i - (models.Count - 1) * 0.5f) * Spacing;
                    var instance = Spawn(prefab, new Vector3(x, 0f, 0f), FacingYaw);
                    lineup.Add(instance);
                    var idlePath = ClipPath(Path.GetFileNameWithoutExtension(models[i]), "idle");
                    var idle = idlePath != null ? LoadClip(idlePath) : null;
                    if (idle != null)
                    {
                        graphs.Add(Pose(instance, idle, 0f));
                    }
                }
                var lineupDistance = Mathf.Max(CloseDistance, models.Count * Spacing * 1.25f);
                Capture(camera, folder, "lineup-close", Vector3.up * 0.95f, ClosePitch, 0f, lineupDistance, CloseFieldOfView);
                Capture(camera, folder, "lineup-game", Vector3.up * 0.9f, GamePitch, 0f, GameDistance, GameFieldOfView);
            }
            finally
            {
                for (var g = 0; g < graphs.Count; g++)
                {
                    graphs[g].Destroy();
                }
                for (var i = 0; i < lineup.Count; i++)
                {
                    UnityEngine.Object.DestroyImmediate(lineup[i]);
                }
            }
            ShootClips(camera, folder, models);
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

        private static PlayableGraph Pose(GameObject instance, AnimationClip clip, float time)
        {
            var animator = instance.GetComponent<Animator>();
            var graph = PlayableGraph.Create("ModelProof");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            if (animator == null)
            {
                return graph;
            }
            var hand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            var before = hand != null ? hand.position : Vector3.zero;
            var output = AnimationPlayableOutput.Create(graph, "pose", animator);
            var playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(true);
            playable.SetTime(time);
            output.SetSourcePlayable(playable);
            graph.Play();
            graph.Evaluate(0f);
            var moved = hand != null ? Vector3.Distance(before, hand.position) : 0f;
            var route = "graph";
            if (moved < 0.01f)
            {
                clip.SampleAnimation(instance, time);
                moved = hand != null ? Vector3.Distance(before, hand.position) : 0f;
                route = "SampleAnimation";
            }
            Report(moved > 0.03f, instance.name + ": " + clip.name + " at " + Format(time) + " s moved the left hand " + Format(moved) + " m by " + route);
            return graph;
        }

        private static void BuildSet()
        {
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.38f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.22f, 0.2f);
            RenderSettings.ambientGroundColor = new Color(0.09f, 0.08f, 0.07f);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, 145f, 0f);

            var torch = new GameObject("Torch").AddComponent<Light>();
            torch.type = LightType.Point;
            torch.color = new Color(1f, 0.58f, 0.28f);
            torch.intensity = 4f;
            torch.range = 9f;
            torch.shadows = LightShadows.Soft;
            torch.transform.position = new Vector3(-3.5f, 2.2f, -2.5f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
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
