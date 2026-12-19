using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PatrickGamedev.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Slice.Editor
{
    public static class SliceSetup
    {
        private const string Root = "Assets/Slice";
        private const string ArtChars = Root + "/Art/Characters";
        private const string ArtAnims = Root + "/Art/Animations";
        private const string ArtProps = Root + "/Art/Props";
        private const string ArtTex = Root + "/Art/Textures";
        private const string MatDir = Root + "/Materials";
        private const string AnimDir = Root + "/Animation";
        private const string PrefabDir = Root + "/Prefabs";
        private const string SettingsDir = Root + "/Settings";
        private const string ScenePath = Root + "/Slice.unity";
        private const string TuningPath = Root + "/SliceTuning.asset";
        private const string General = ArtAnims + "/Rig_Medium_General.fbx";
        private const string Movement = ArtAnims + "/Rig_Medium_MovementBasic.fbx";
        private const string Melee = ArtAnims + "/Rig_Medium_CombatMelee.fbx";
        private const string PipelinePath = "Assets/Settings/UniversalRP.asset";
        private const string RendererPath = "Assets/TechDemo/Settings/TechDemoRenderer.asset";
        private const float AttackClipLength = 1.035f;

        private static readonly string[] LoopClips = { "Idle_A", "Idle_B", "Walking_A", "Walking_B", "Walking_C", "Running_A", "Running_B" };
        private static readonly Color NightFog = new Color(0.05f, 0.055f, 0.07f);

        [MenuItem("Tools/Slice/Build Slice")]
        public static void Build()
        {
            foreach (var dir in new[] { MatDir, AnimDir, PrefabDir, SettingsDir })
            {
                EnsureFolder(dir);
            }
            var mats = BuildMaterials();
            AssetDatabase.StartAssetEditing();
            try
            {
                ConfigureModels(ArtChars, mats, ModelImporterAnimationType.Generic);
                ConfigureAnimations();
                ConfigureModels(ArtProps, mats, ModelImporterAnimationType.None);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.SaveAssets();

            var tuning = AssetDatabase.LoadAssetAtPath<SliceTuning>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<SliceTuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }
            var order = BuildController(AnimDir + "/Order.controller", "Idle_A", "Walking_A", "Running_A", "Hit_A", "Death_B");
            var blight = BuildController(AnimDir + "/Skeleton.controller", "Idle_B", "Walking_A", null, "Hit_B", "Death_A");
            var glow = mats["Glow"];
            var hero = BuildUnit("Hero", "Knight", order, UnitRole.Hero, tuning, "sword_1handed", "shield_badge", typeof(HeroBrain), glow);
            var barbarian = BuildUnit("SoldierBarbarian", "Barbarian", order, UnitRole.Soldier, tuning, "axe_1handed", "shield_round_barbarian", typeof(SoldierBrain), glow);
            var rogue = BuildUnit("SoldierRogue", "Rogue_Hooded", order, UnitRole.Soldier, tuning, "sword_1handed", null, typeof(SoldierBrain), glow);
            var skeleton = BuildUnit("Skeleton", "Skeleton_Minion", blight, UnitRole.Skeleton, tuning, "Skeleton_Blade", null, typeof(SkeletonBrain), glow);
            var profile = BuildProfile();
            var lighting = BuildLighting();
            var rendererIndex = RendererIndex();
            BuildScene(tuning, hero, barbarian, rogue, skeleton, profile, lighting, rendererIndex);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("SLICE| built scene " + ScenePath + " renderer index " + rendererIndex);
        }

        [MenuItem("Tools/Slice/Snapshot")]
        public static void Snapshot()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var idle = Clip(General, "Idle_A");
            foreach (var unit in Object.FindObjectsByType<Unit>(FindObjectsSortMode.None))
            {
                idle.SampleAnimation(unit.gameObject, 0.4f);
            }
            var camera = Camera.main;
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            image.Apply();
            var output = CommandLine.Value("-snapOut");
            if (string.IsNullOrEmpty(output))
            {
                output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../slice-snap.png"));
            }
            File.WriteAllBytes(output, image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(target);
            Debug.Log("SLICE| snapshot " + output);
        }

        private static Dictionary<string, Material> BuildMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var result = new Dictionary<string, Material>
            {
                ["knight"] = Mat("M_Knight", lit, ArtTex + "/knight_texture.png", Color.white, 0.22f),
                ["barbarian"] = Mat("M_Barbarian", lit, ArtTex + "/barbarian_texture.png", Color.white, 0.15f),
                ["rogue"] = Mat("M_Rogue", lit, ArtTex + "/rogue_texture.png", Color.white, 0.12f),
                ["skeleton"] = Mat("M_Skeleton", lit, ArtTex + "/skeleton_texture.png", new Color(0.86f, 0.84f, 0.8f), 0.18f),
                ["texture"] = Mat("M_Dungeon", lit, ArtTex + "/dungeon_texture.png", new Color(0.7f, 0.68f, 0.66f), 0.08f)
            };
            var glow = Mat("M_Glow", lit, null, new Color(0.08f, 0.02f, 0.01f), 0.3f);
            glow.SetColor("_EmissionColor", new Color(1f, 0.32f, 0.08f) * 1.6f);
            result["Glow"] = glow;
            AssetDatabase.SaveAssets();
            return result;
        }

        private static Material Mat(string name, Shader shader, string texture, Color tint, float smoothness)
        {
            var path = MatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            if (texture != null)
            {
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            }
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureModels(string folder, Dictionary<string, Material> mats, ModelImporterAnimationType rig)
        {
            foreach (var path in Models(folder))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = rig;
                if (rig == ModelImporterAnimationType.Generic)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                }
                importer.importAnimation = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                foreach (var pair in mats)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
                }
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureAnimations()
        {
            foreach (var path in Models(ArtAnims))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                var clips = importer.defaultClipAnimations;
                foreach (var clip in clips)
                {
                    clip.loopTime = Array.IndexOf(LoopClips, clip.name) >= 0;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }

        private static IEnumerable<string> Models(string folder)
        {
            return AssetDatabase.FindAssets("t:Model", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath);
        }

        private static AnimationClip Clip(string model, string name)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
            if (clip == null)
            {
                throw new InvalidOperationException("SliceSetup: no clip " + name + " in " + model);
            }
            return clip;
        }

        private static AnimatorController BuildController(string path, string idle, string walk, string run, string hit, string death)
        {
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var machine = controller.layers[0].stateMachine;
            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip(General, idle), 0f);
            if (run != null)
            {
                tree.AddChild(Clip(Movement, walk), 0.4f);
                tree.AddChild(Clip(Movement, run), 1f);
            }
            else
            {
                tree.AddChild(Clip(Movement, walk), 1f);
            }
            machine.defaultState = locomotion;
            AddAction(machine, "Attack0", Clip(Melee, "Melee_1H_Attack_Chop"), locomotion, true);
            AddAction(machine, "Attack1", Clip(Melee, "Melee_1H_Attack_Slice_Diagonal"), locomotion, true);
            AddAction(machine, "Hit", Clip(General, hit), locomotion, false);
            AddAction(machine, "Spawn", Clip(General, "Spawn_Ground"), locomotion, false);
            var dead = machine.AddState("Death");
            dead.motion = Clip(General, death);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddAction(AnimatorStateMachine machine, string name, AnimationClip clip, AnimatorState back, bool scaled)
        {
            var state = machine.AddState(name);
            state.motion = clip;
            if (scaled)
            {
                state.speedParameterActive = true;
                state.speedParameter = "AttackSpeed";
            }
            var exit = state.AddTransition(back);
            exit.hasExitTime = true;
            exit.exitTime = 0.9f;
            exit.duration = 0.1f;
            exit.hasFixedDuration = true;
        }

        private static GameObject BuildUnit(string name, string model, RuntimeAnimatorController controller, UnitRole role, SliceTuning tuning, string right, string left, Type brain, Material glow)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ArtChars + "/" + model + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            var animator = go.GetComponent<Animator>();
            if (animator == null)
            {
                animator = go.AddComponent<Animator>();
            }
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var body = go.AddComponent<CharacterController>();
            body.center = new Vector3(0f, 1f, 0f);
            body.height = 2f;
            body.radius = 0.42f;
            body.skinWidth = 0.03f;
            body.stepOffset = 0.3f;
            body.minMoveDistance = 0f;
            Attach(go, "handslot.r", right);
            Attach(go, "handslot.l", left);
            var renderers = go.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterial != glow).ToArray();
            var unit = go.AddComponent<Unit>();
            Assign(unit, ("_role", (int)role), ("_tuning", tuning), ("_animator", animator), ("_renderers", renderers), ("_attackClipLength", AttackClipLength));
            go.AddComponent(brain);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void Attach(GameObject go, string slotName, string weapon)
        {
            if (weapon == null)
            {
                return;
            }
            var slot = go.GetComponentsInChildren<Transform>(true).First(t => t.name == slotName);
            var item = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ArtProps + "/" + weapon + ".fbx"), slot);
            PrefabUtility.UnpackPrefabInstance(item, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
            item.transform.localScale = Vector3.one;
        }

        private static VolumeProfile BuildProfile()
        {
            var path = SettingsDir + "/SlicePost.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.6f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.45f);
            color.contrast.Override(12f);
            color.saturation.Override(-14f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.45f);
            foreach (var component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static LightingSettings BuildLighting()
        {
            var path = SettingsDir + "/SliceLighting.lighting";
            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (lighting == null)
            {
                lighting = new LightingSettings { name = "SliceLighting" };
                AssetDatabase.CreateAsset(lighting, path);
            }
            lighting.bakedGI = false;
            lighting.realtimeGI = false;
            EditorUtility.SetDirty(lighting);
            return lighting;
        }

        private static int RendererIndex()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            var list = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == renderer)
                {
                    return i;
                }
            }
            throw new InvalidOperationException("SliceSetup: " + RendererPath + " is not listed in " + PipelinePath);
        }

        private static void BuildScene(SliceTuning tuning, GameObject heroPrefab, GameObject barbarianPrefab, GameObject roguePrefab, GameObject skeletonPrefab, VolumeProfile profile, LightingSettings lighting, int rendererIndex)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            tuning = AssetDatabase.LoadAssetAtPath<SliceTuning>(TuningPath);
            heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Hero.prefab");
            barbarianPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/SoldierBarbarian.prefab");
            roguePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/SoldierRogue.prefab");
            skeletonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Skeleton.prefab");
            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SettingsDir + "/SlicePost.asset");
            lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsDir + "/SliceLighting.lighting");
            Lightmapping.lightingSettings = lighting;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.2f, 0.23f, 0.31f);
            RenderSettings.ambientEquatorColor = new Color(0.13f, 0.13f, 0.16f);
            RenderSettings.ambientGroundColor = new Color(0.05f, 0.05f, 0.05f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = NightFog;
            RenderSettings.fogDensity = 0.02f;

            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.7f, 0.95f);
            moon.intensity = 0.95f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;
            moon.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.sun = moon;

            var ground = new GameObject("GroundCollider").AddComponent<BoxCollider>();
            ground.size = new Vector3(160f, 1f, 160f);
            ground.center = new Vector3(0f, -0.5f, 0f);

            var world = new GameObject("World").transform;
            var rng = new System.Random(1207);
            var mouthCenter = new Vector3(0f, 0f, 18f);
            for (var x = -20; x <= 20; x += 4)
            {
                for (var z = -22; z <= 26; z += 4)
                {
                    if (x == 0 && z == 18)
                    {
                        continue;
                    }
                    var courtyard = Mathf.Abs(x) <= 8 && z >= -10 && z <= 14;
                    string tile;
                    if (courtyard)
                    {
                        tile = rng.NextDouble() < 0.78 ? "floor_tile_large" : "floor_dirt_large";
                    }
                    else
                    {
                        tile = rng.NextDouble() < 0.65 ? "floor_dirt_large" : "floor_dirt_large_rocky";
                    }
                    Place(tile, world, new Vector3(x, 0f, z), 90f * rng.Next(4), Fit.TopAtZero, false);
                }
            }

            for (var x = -18; x <= 18; x += 4)
            {
                Place(WallKind(rng), world, new Vector3(x, 0f, 28.5f), 0f, Fit.OnGround, true);
            }
            for (var z = -22; z <= 26; z += 4)
            {
                Place(WallKind(rng), world, new Vector3(-22.5f, 0f, z), 90f, Fit.OnGround, true);
                Place(WallKind(rng), world, new Vector3(22.5f, 0f, z), 90f, Fit.OnGround, true);
            }
            Place("pillar", world, new Vector3(-22.5f, 0f, 28.5f), 0f, Fit.OnGround, true);
            Place("pillar", world, new Vector3(22.5f, 0f, 28.5f), 0f, Fit.OnGround, true);
            for (var x = -20; x <= 20; x += 5)
            {
                var low = rng.NextDouble() < 0.5 ? "barrel_small" : "rubble_half";
                Place(low, world, new Vector3(x + (float)rng.NextDouble(), 0f, -25.5f), (float)rng.NextDouble() * 360f, Fit.OnGround, false);
            }
            Bound(world, new Vector3(0f, 2f, -26.5f), new Vector3(48f, 4f, 1f));
            Bound(world, new Vector3(0f, 2f, 29f), new Vector3(48f, 4f, 1f));
            Bound(world, new Vector3(-23f, 2f, 1f), new Vector3(1f, 4f, 60f));
            Bound(world, new Vector3(23f, 2f, 1f), new Vector3(1f, 4f, 60f));

            Place("crates_stacked", world, new Vector3(-10f, 0f, -21f), 15f, Fit.OnGround, true);
            Place("barrel_large", world, new Vector3(-13f, 0f, -18f), 0f, Fit.OnGround, true);
            Place("keg", world, new Vector3(10f, 0f, -20.5f), 80f, Fit.OnGround, true);
            Place("box_large", world, new Vector3(12.5f, 0f, -17f), 30f, Fit.OnGround, true);
            Place("trunk_large_A", world, new Vector3(-7f, 0f, -18.5f), 200f, Fit.OnGround, true);
            Place("table_medium_broken", world, new Vector3(6.5f, 0f, -16.5f), 25f, Fit.OnGround, true);
            Place("banner_shield_red", world, new Vector3(-21.6f, 0f, -14f), 90f, Fit.OnGround, false);
            Place("banner_patternA_red", world, new Vector3(21.6f, 0f, -14f), -90f, Fit.OnGround, false);
            Place("banner_shield_red", world, new Vector3(-21.6f, 0f, -2f), 90f, Fit.OnGround, false);

            Place("rubble_half", world, new Vector3(-12f, 0f, 3f), 30f, Fit.OnGround, true);
            Place("rubble_large", world, new Vector3(14f, 0f, 7f), -20f, Fit.OnGround, true);
            Place("column", world, new Vector3(-6f, 0f, -4f), 0f, Fit.OnGround, true);
            Place("column", world, new Vector3(7f, 0f, -2f), 45f, Fit.OnGround, true);
            Place("column", world, new Vector3(-8f, 0f, 9f), 10f, Fit.OnGround, true);
            Place("pillar", world, new Vector3(-15f, 0f, 13f), 0f, Fit.OnGround, true);
            Place("pillar", world, new Vector3(15f, 0f, -7f), 0f, Fit.OnGround, true);
            Place("sword_shield_broken", world, new Vector3(-3f, 0f, 3f), 40f, Fit.OnGround, false);
            Place("sword_shield_broken", world, new Vector3(5f, 0f, 7f), -70f, Fit.OnGround, false);
            Place("sword_shield_broken", world, new Vector3(2f, 0f, -7f), 160f, Fit.OnGround, false);
            Place("barrel_small", world, new Vector3(9f, 0f, 11f), 0f, Fit.OnGround, true);
            Place("trunk_medium_A", world, new Vector3(-11f, 0f, -6f), 70f, Fit.OnGround, true);

            Place("rubble_half", world, mouthCenter + new Vector3(-5.5f, 0f, 4f), 15f, Fit.OnGround, true);
            Place("rubble_half", world, mouthCenter + new Vector3(5.5f, 0f, 4.5f), -12f, Fit.OnGround, true);
            Place("pillar", world, mouthCenter + new Vector3(-6.5f, 0f, -1.5f), 0f, Fit.OnGround, true);
            Place("column", world, mouthCenter + new Vector3(6f, 0f, -2.5f), 20f, Fit.OnGround, true);

            var torches = new[] { new Vector3(-4f, 0f, -13f), new Vector3(4f, 0f, -13f), new Vector3(-11f, 0f, 0f), new Vector3(11f, 0f, 3f), new Vector3(-6f, 0f, 12f), new Vector3(7f, 0f, 13f) };
            for (var i = 0; i < torches.Length; i++)
            {
                var torch = Place("torch_lit", world, torches[i], 0f, Fit.OnGround, true);
                var flame = new GameObject("Flame").AddComponent<Light>();
                flame.transform.SetParent(torch.transform, false);
                flame.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                flame.type = LightType.Point;
                flame.color = new Color(1f, 0.58f, 0.28f);
                flame.range = 9f;
                flame.intensity = 6f;
                flame.shadows = LightShadows.None;
                Assign(flame.gameObject.AddComponent<TorchFlicker>(), ("_seed", i * 3.7f), ("_base", 6f));
            }

            var mouthGo = new GameObject("Mouth");
            mouthGo.transform.position = mouthCenter;
            Place("floor_tile_big_grate_open", mouthGo.transform, mouthCenter, 0f, Fit.TopAtZero, false);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(mouthGo.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            glow.type = LightType.Point;
            glow.color = new Color(0.85f, 0.16f, 0.08f);
            glow.range = 11f;
            glow.intensity = 5f;
            glow.shadows = LightShadows.None;
            var plug = mouthGo.AddComponent<BoxCollider>();
            plug.center = new Vector3(0f, 1f, 0f);
            plug.size = new Vector3(3.4f, 2f, 3.4f);
            var mouth = mouthGo.AddComponent<Mouth>();
            Assign(mouth, ("_tuning", tuning), ("_glow", glow));

            var units = new GameObject("Units").transform;
            var hero = Spawn(heroPrefab, units, new Vector3(0f, 0f, -15f));
            var soldierA = Spawn(barbarianPrefab, units, new Vector3(-2f, 0f, -17f));
            var soldierB = Spawn(barbarianPrefab, units, new Vector3(2f, 0f, -17f));
            var soldierC = Spawn(roguePrefab, units, new Vector3(0f, 0f, -18.5f));
            Assign(soldierA.GetComponent<SoldierBrain>(), ("_slot", new Vector3(-1.9f, 0f, -1.6f)));
            Assign(soldierB.GetComponent<SoldierBrain>(), ("_slot", new Vector3(1.9f, 0f, -1.6f)));
            Assign(soldierC.GetComponent<SoldierBrain>(), ("_slot", new Vector3(0f, 0f, -2.9f)));

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.fieldOfView = 40f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 140f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = NightFog;
            var cameraData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.SetRenderer(rendererIndex);
            cameraGo.AddComponent<AudioListener>();
            var offset = new Vector3(0f, 14f, -13.5f);
            cameraGo.transform.SetPositionAndRotation(hero.transform.position + Vector3.up + offset, Quaternion.LookRotation(-offset));
            var follow = cameraGo.AddComponent<FollowCamera>();
            Assign(follow, ("_target", hero.transform), ("_offset", offset));

            var volume = new GameObject("PostFx").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            var hud = BuildHud();

            var gameGo = new GameObject("SliceGame");
            var pool = new GameObject("SkeletonPool").transform;
            pool.SetParent(gameGo.transform, false);
            pool.gameObject.SetActive(false);
            var game = gameGo.AddComponent<SliceGame>();
            Assign(game, ("_tuning", tuning), ("_hero", hero.GetComponent<Unit>()), ("_mouth", mouth), ("_skeletonPrefab", skeletonPrefab.GetComponent<Unit>()), ("_poolRoot", pool), ("_unitRoot", units), ("_camera", follow), ("_hud", hud), ("_sun", moon));

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        }

        private static SliceHud BuildHud()
        {
            var canvasGo = new GameObject("Hud", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var parent = canvasGo.transform;

            var heroFill = Bar(parent, "HeroBar", new Vector2(0f, 0f), new Vector2(48f, 48f), new Vector2(440f, 16f), new Color(0.86f, 0.8f, 0.66f));
            Label(parent, font, "HeroLabel", "Comandante", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 70f), new Vector2(400f, 30f), 22, TextAnchor.LowerLeft);
            var soldiers = Label(parent, font, "Soldiers", "Soldados  3", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 104f), new Vector2(400f, 30f), 20, TextAnchor.LowerLeft);
            var mouthFill = Bar(parent, "MouthBar", new Vector2(0.5f, 1f), new Vector2(-310f, -58f), new Vector2(620f, 14f), new Color(0.55f, 0.08f, 0.06f));
            Label(parent, font, "MouthLabel", "A boca", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(400f, 32f), 24, TextAnchor.UpperCenter);
            var message = Label(parent, font, "Message", "", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1400f, 220f), 56, TextAnchor.MiddleCenter);
            message.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);
            var hint = Label(parent, font, "Hint", "WASD mover     Espaço ou clique atacar     Shift avançar     R recomeçar", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -40f), new Vector2(1200f, 40f), 20, TextAnchor.UpperLeft);
            var hintGroup = hint.gameObject.AddComponent<CanvasGroup>();

            var hud = canvasGo.AddComponent<SliceHud>();
            Assign(hud, ("_heroFill", heroFill), ("_mouthFill", mouthFill), ("_soldiers", soldiers), ("_message", message), ("_hint", hintGroup));
            return hud;
        }

        private static RectTransform Bar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fill)
        {
            var back = new GameObject(name, typeof(RectTransform), typeof(Image));
            back.transform.SetParent(parent, false);
            var rect = (RectTransform)back.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            back.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            var front = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            front.transform.SetParent(back.transform, false);
            var fillRect = (RectTransform)front.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            front.GetComponent<Image>().color = fill;
            return fillRect;
        }

        private static Text Label(Transform parent, Font font, string name, string text, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var label = go.GetComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = new Color(0.9f, 0.86f, 0.78f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private enum Fit
        {
            OnGround,
            TopAtZero
        }

        private static GameObject Place(string prop, Transform parent, Vector3 position, float yaw, Fit fit, bool solid)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ArtProps + "/" + prop + ".fbx");
            if (source == null)
            {
                throw new InvalidOperationException("SliceSetup: missing prop " + prop);
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var bounds = go.GetComponentInChildren<Renderer>().bounds;
            var lift = fit == Fit.TopAtZero ? position.y - bounds.max.y : position.y - bounds.min.y;
            go.transform.position += Vector3.up * lift;
            if (solid)
            {
                var filter = go.GetComponentInChildren<MeshFilter>();
                var box = go.AddComponent<BoxCollider>();
                box.center = filter.sharedMesh.bounds.center;
                box.size = filter.sharedMesh.bounds.size;
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        private static void Bound(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Bound");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        private static string WallKind(System.Random rng)
        {
            var roll = rng.NextDouble();
            if (roll < 0.3)
            {
                return "wall";
            }
            if (roll < 0.6)
            {
                return "wall_cracked";
            }
            return roll < 0.85 ? "wall_broken" : "wall_half";
        }

        private static GameObject Spawn(GameObject prefab, Transform parent, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.identity);
            return go;
        }

        private static void Assign(Object target, params (string name, object value)[] pairs)
        {
            var serialized = new SerializedObject(target);
            foreach (var (name, value) in pairs)
            {
                var property = serialized.FindProperty(name);
                if (property == null)
                {
                    throw new InvalidOperationException("SliceSetup: " + target.GetType().Name + " has no field " + name);
                }
                switch (value)
                {
                    case Object reference:
                        property.objectReferenceValue = reference;
                        break;
                    case Object[] references:
                        property.arraySize = references.Length;
                        for (var i = 0; i < references.Length; i++)
                        {
                            property.GetArrayElementAtIndex(i).objectReferenceValue = references[i];
                        }
                        break;
                    case float number:
                        property.floatValue = number;
                        break;
                    case int whole:
                        if (property.propertyType == SerializedPropertyType.Enum)
                        {
                            property.enumValueIndex = whole;
                        }
                        else
                        {
                            property.intValue = whole;
                        }
                        break;
                    case Vector3 vector:
                        property.vector3Value = vector;
                        break;
                    case Color color:
                        property.colorValue = color;
                        break;
                    default:
                        throw new InvalidOperationException("SliceSetup: cannot assign " + name);
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
