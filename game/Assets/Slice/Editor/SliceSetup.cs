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
        private const string ArtProps = Root + "/Art/Props";
        private const string ArtTex = Root + "/Art/Textures";
        private const string MatDir = Root + "/Materials";
        private const string AnimDir = Root + "/Animation";
        private const string PrefabDir = Root + "/Prefabs";
        private const string SettingsDir = Root + "/Settings";
        private const string ScenePath = Root + "/Slice.unity";
        private const string TuningPath = Root + "/SliceTuning.asset";
        private const string PipelinePath = "Assets/Settings/UniversalRP.asset";
        private const string RendererPath = "Assets/TechDemo/Settings/TechDemoRenderer.asset";
        private const string OrderIdle = "CombatIdle1H01";
        private const string OrderFinisher = "Attack2H01";
        private const string OrderDash = "Sword_Dash";
        private const float DashTail = 0.12f;

        private const string CreditsText =
            "Créditos\n\n" +
            "Personagens de DJMaesen (sketchfab.com/bumstrum), sob a licença Creative Commons Attribution 4.0\n" +
            "(creativecommons.org/licenses/by/4.0). Modificados para o jogo: materiais refeitos e animações aplicadas.\n\n" +
            "Strong Knight   sketchfab.com/3d-models/strong-knight-9d912e0fedb44b619fbd2a083bbf174f\n" +
            "Paladin   sketchfab.com/3d-models/paladin-4f1c320f2cec49dc9bf38c6aad2d8ea9\n" +
            "knight of the blood order   sketchfab.com/3d-models/knight-of-the-blood-order-98a655cb943d41d68974848ac2409559\n" +
            "Skeleton Lord   sketchfab.com/3d-models/skeleton-lord-a3f7b44275cf4c489ad62c535268ac16\n" +
            "Zombie   sketchfab.com/3d-models/zombie-25c230a1e2f2462fa3de298fc8bca30a\n" +
            "Ghoul   sketchfab.com/3d-models/ghoul-f37f43b23fd541df8a2926571acfce70\n\n" +
            "Animações: Human Melee Animations FREE, de Kevin Iglesias. Universal Animation Library 2, de Quaternius (CC0).\n" +
            "Cenário: escaneamentos da Poly Haven (CC0). Tocha do KayKit, de Kay Lousberg (CC0).\n\n" +
            "C ou Select para fechar";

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
                ConfigureModels(ArtProps, mats);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            BodySetup.Configure();
            AssetDatabase.SaveAssets();

            var tuning = AssetDatabase.LoadAssetAtPath<SliceTuning>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<SliceTuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }
            EditorUtility.SetDirty(tuning);
            AssetDatabase.SaveAssets();
            var rise = tuning.SpawnRiseTime;
            var order = BuildController(AnimDir + "/Order.controller", OrderIdle, "Run01_Forward", ("Attack1H01_R", null), ("Attack1H01_L", null), "CombatDamage01", rise);
            AddAttack(order.layers[0].stateMachine, "Attack2", (OrderFinisher, null), order.layers[0].stateMachine.defaultState);
            AddDash(order, OrderDash, tuning.DashTime);
            var undead = BuildController(AnimDir + "/Undead.controller", "Zombie_Idle_Loop", "Zombie_Walk_Fwd_Loop", ("Zombie_Scratch", null), ("Melee_Hook", "Melee_Hook_Rec"), "Hit_Knockback", rise);
            var lord = BuildController(AnimDir + "/Lord.controller", "Zombie_Idle_Loop", "Zombie_Walk_Fwd_Loop", ("Sword_Regular_A", "Sword_Regular_A_Rec"), ("Sword_Regular_B", "Sword_Regular_B_Rec"), "Hit_Knockback", rise);
            var hero = BuildUnit("Hero", "StrongKnight", order, UnitRole.Hero, tuning, typeof(HeroBrain));
            var paladin = BuildUnit("SoldierPaladin", "Paladin", order, UnitRole.Soldier, tuning, typeof(SoldierBrain));
            var blood = BuildUnit("SoldierBlood", "BloodKnight", order, UnitRole.Soldier, tuning, typeof(SoldierBrain));
            var zombie = BuildUnit("Zombie", "Zombie", undead, UnitRole.Skeleton, tuning, typeof(SkeletonBrain)).GetComponent<Unit>();
            var ghoul = BuildUnit("Ghoul", "Ghoul", undead, UnitRole.Skeleton, tuning, typeof(SkeletonBrain)).GetComponent<Unit>();
            var skeletonLord = BuildUnit("SkeletonLord", "SkeletonLord", lord, UnitRole.Skeleton, tuning, typeof(SkeletonBrain)).GetComponent<Unit>();
            var mix = tuning.BlightMix;
            if (mix == null || mix.Length == 0 || mix.Any(u => u == null))
            {
                Assign(tuning, ("_blightMix", new Object[] { zombie, ghoul, zombie, skeletonLord }));
                EditorUtility.SetDirty(tuning);
                AssetDatabase.SaveAssets();
            }
            var profile = BuildProfile();
            var lighting = BuildLighting();
            var rendererIndex = RendererIndex();
            var scans = PolyHavenSetup.Configure();
            BuildScene(tuning, hero, paladin, blood, profile, lighting, rendererIndex, scans);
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
            var idle = BodySetup.Clip(OrderIdle);
            foreach (var unit in Object.FindObjectsByType<Unit>(FindObjectsSortMode.None))
            {
                idle.SampleAnimation(unit.gameObject, 0.4f);
            }
            var camera = Camera.main;
            var tuning = AssetDatabase.LoadAssetAtPath<SliceTuning>(TuningPath);
            camera.fieldOfView = tuning.CameraFov;
            var focus = CommandLine.Value("-snapFocus");
            if (!string.IsNullOrEmpty(focus))
            {
                var parts = focus.Split(',');
                var at = new Vector3(float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), tuning.CameraLookHeight, float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
                var offset = tuning.CameraOffset;
                camera.transform.SetPositionAndRotation(at + offset, Quaternion.LookRotation(-offset));
            }
            var output = CommandLine.Value("-snapOut");
            if (string.IsNullOrEmpty(output))
            {
                output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../slice-snap.png"));
            }
            var previous = RenderTexture.active;
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                image.Apply();
                File.WriteAllBytes(output, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(image);
            }
            Debug.Log("SLICE| snapshot " + output);
        }

        [MenuItem("Tools/Slice/Clip Strip")]
        public static void ClipStrip()
        {
            const int cell = 360;
            const int frames = 8;
            var names = (CommandLine.Value("-clips") ?? OrderFinisher + "," + OrderDash).Split(',');
            var output = CommandLine.Value("-snapOut");
            if (string.IsNullOrEmpty(output))
            {
                output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../clip-strip.png"));
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var body = (GameObject)PrefabUtility.InstantiatePrefab(BodySetup.Body(CommandLine.Value("-body") ?? "StrongKnight"));
            var key = new GameObject("Key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.6f;
            key.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.48f);
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.22f, 0.22f, 0.24f);
            camera.fieldOfView = 32f;
            camera.transform.position = new Vector3(3.2f, 2.4f, 4.2f);
            camera.transform.LookAt(new Vector3(0f, 1f, 0f));
            var previous = RenderTexture.active;
            var target = new RenderTexture(cell, cell, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var sheet = new Texture2D(cell * frames, cell * names.Length, TextureFormat.RGB24, false);
            var shot = new Texture2D(cell, cell, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                for (var row = 0; row < names.Length; row++)
                {
                    var clip = BodySetup.Clip(names[row].Trim());
                    Debug.Log("SLICE| strip " + clip.name + " length " + clip.length.ToString("0.000"));
                    for (var i = 0; i < frames; i++)
                    {
                        clip.SampleAnimation(body, clip.length * i / (frames - 1));
                        camera.Render();
                        RenderTexture.active = target;
                        shot.ReadPixels(new Rect(0, 0, cell, cell), 0, 0);
                        shot.Apply();
                        sheet.SetPixels(i * cell, (names.Length - 1 - row) * cell, cell, cell, shot.GetPixels());
                    }
                }
                sheet.Apply();
                File.WriteAllBytes(output, sheet.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(shot);
                Object.DestroyImmediate(sheet);
            }
            Debug.Log("SLICE| strip " + output);
        }

        private static Dictionary<string, Material> BuildMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var result = new Dictionary<string, Material>
            {
                ["texture"] = Mat("M_Dungeon", lit, ArtTex + "/dungeon_texture.png", new Color(0.7f, 0.68f, 0.66f), 0.08f)
            };
            AssetDatabase.DeleteAsset(MatDir + "/M_Glow.mat");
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

        private static void ConfigureModels(string folder, Dictionary<string, Material> mats)
        {
            foreach (var path in Models(folder))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                foreach (var stale in importer.GetExternalObjectMap().Keys.ToArray())
                {
                    importer.RemoveRemap(stale);
                }
                foreach (var pair in mats)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
                }
                importer.SaveAndReimport();
            }
        }

        private static IEnumerable<string> Models(string folder)
        {
            return AssetDatabase.FindAssets("t:Model", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath);
        }

        private static AnimatorController BuildController(string path, string idle, string move, (string strike, string recover) attack0, (string strike, string recover) attack1, string hit, float riseTime)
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
            tree.AddChild(BodySetup.Clip(idle), 0f);
            tree.AddChild(BodySetup.Clip(move), 1f);
            machine.defaultState = locomotion;
            AddAttack(machine, "Attack0", attack0, locomotion);
            AddAttack(machine, "Attack1", attack1, locomotion);
            var hurt = AddState(machine, "Hit", BodySetup.Clip(hit), locomotion);
            var recovered = hurt.AddTransition(locomotion);
            recovered.hasExitTime = false;
            recovered.duration = 0.12f;
            recovered.hasFixedDuration = true;
            recovered.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            var rise = BodySetup.Clip("LayToIdle");
            AddState(machine, "Spawn", rise, locomotion).speed = rise.length / riseTime;
            var dead = machine.AddState("Death");
            dead.motion = BodySetup.Clip("Death01");
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddAttack(AnimatorStateMachine machine, string name, (string strike, string recover) clips, AnimatorState back)
        {
            var strike = BodySetup.Clip(clips.strike);
            var recover = clips.recover == null ? null : BodySetup.Clip(clips.recover);
            var total = strike.length + (recover == null ? 0f : recover.length);
            var state = AddState(machine, name, strike, recover == null ? back : null);
            ScaleToAttack(state, total);
            if (recover == null)
            {
                return;
            }
            var tail = AddState(machine, name + "Recover", recover, back);
            ScaleToAttack(tail, total);
            var link = state.AddTransition(tail);
            link.hasExitTime = true;
            link.exitTime = 1f;
            link.duration = 0f;
            link.hasFixedDuration = true;
        }

        private static void AddDash(AnimatorController controller, string clipName, float dashTime)
        {
            var machine = controller.layers[0].stateMachine;
            var clip = BodySetup.Clip(clipName);
            var state = AddState(machine, "Dash", clip, machine.defaultState);
            state.speed = clip.length / (dashTime + DashTail);
            Debug.Log("SLICE| dash clip " + clipName + " length " + clip.length.ToString("0.00") + " speed " + state.speed.ToString("0.00"));
            EditorUtility.SetDirty(controller);
        }

        private static void ScaleToAttack(AnimatorState state, float total)
        {
            state.speed = total;
            state.speedParameterActive = true;
            state.speedParameter = "AttackSpeed";
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string name, AnimationClip clip, AnimatorState back)
        {
            var state = machine.AddState(name);
            state.motion = clip;
            if (back != null)
            {
                var exit = state.AddTransition(back);
                exit.hasExitTime = true;
                exit.exitTime = 0.9f;
                exit.duration = 0.1f;
                exit.hasFixedDuration = true;
            }
            return state;
        }

        private static GameObject BuildUnit(string name, string body, RuntimeAnimatorController controller, UnitRole role, SliceTuning tuning, Type brain)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(BodySetup.Body(body));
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
            var capsule = go.AddComponent<CharacterController>();
            capsule.center = new Vector3(0f, 1f, 0f);
            capsule.height = 2f;
            capsule.radius = 0.42f;
            capsule.skinWidth = 0.03f;
            capsule.stepOffset = 0.3f;
            capsule.minMoveDistance = 0f;
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            var unit = go.AddComponent<Unit>();
            Assign(unit, ("_role", (int)role), ("_tuning", tuning), ("_animator", animator), ("_renderers", renderers));
            if (role != UnitRole.Skeleton)
            {
                Assign(unit, ("_ring", Ring(go.transform, role == UnitRole.Hero ? "Hero" : "Soldier", role == UnitRole.Hero ? tuning.HeroRing : tuning.SoldierRing, tuning)));
            }
            go.AddComponent(brain);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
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

        private static void BuildScene(SliceTuning tuning, GameObject heroPrefab, GameObject paladinPrefab, GameObject bloodPrefab, VolumeProfile profile, LightingSettings lighting, int rendererIndex, Dictionary<string, Material> scans)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            tuning = AssetDatabase.LoadAssetAtPath<SliceTuning>(TuningPath);
            heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Hero.prefab");
            paladinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/SoldierPaladin.prefab");
            bloodPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/SoldierBlood.prefab");
            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SettingsDir + "/SlicePost.asset");
            lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsDir + "/SliceLighting.lighting");
            Lightmapping.lightingSettings = lighting;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = tuning.NightSky;
            RenderSettings.ambientEquatorColor = tuning.NightEquator;
            RenderSettings.ambientGroundColor = tuning.NightGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = tuning.NightFog;
            RenderSettings.fogDensity = tuning.NightFogDensity;

            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = tuning.NightSunColor;
            moon.intensity = tuning.NightSunIntensity;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;
            moon.transform.rotation = Quaternion.Euler(tuning.NightSunEuler);
            RenderSettings.sun = moon;

            var ground = new GameObject("GroundCollider").AddComponent<BoxCollider>();
            ground.size = new Vector3(160f, 1f, 160f);
            ground.center = new Vector3(0f, -0.5f, 0f);

            var world = new GameObject("World").transform;
            var rng = new System.Random(1207);
            var mouthCenter = new Vector3(0f, 0f, 18f);
            var mud = PolyHavenSetup.Load("brown_mud_leaves_01");
            Flat(world, "Ground", new Vector3(0f, 0f, 2f), new Vector2(84f, 84f), 0f, Tiled(mud, "Ground", 84f / 2.5f, 84f / 2.5f));

            for (var x = -22f; x <= 22f; x += 3.1f)
            {
                var big = rng.NextDouble() < 0.75;
                if (big)
                {
                    Scan("boulder_01", world, new Vector3(x + Jitter(rng, 0.8f), 0f, 28.2f + Jitter(rng, 0.8f)), (float)rng.NextDouble() * 360f, 2.4f + (float)rng.NextDouble() * 1.2f, 0.12f, true, 2);
                }
                else
                {
                    Scan("dead_tree_trunk_02", world, new Vector3(x, 0f, 27.4f + Jitter(rng, 0.6f)), Jitter(rng, 25f), 1.5f, 0.1f, true, 2);
                }
            }
            for (var z = -24f; z <= 26f; z += 3.3f)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    var roll = rng.NextDouble();
                    var at = new Vector3(side * (23.2f + Jitter(rng, 0.7f)), 0f, z + Jitter(rng, 0.8f));
                    if (roll < 0.6)
                    {
                        Scan("boulder_01", world, at, (float)rng.NextDouble() * 360f, 2.2f + (float)rng.NextDouble() * 1.3f, 0.12f, true, 2);
                    }
                    else if (roll < 0.85)
                    {
                        Scan("dead_tree_trunk_02", world, at, 90f + Jitter(rng, 20f), 1.4f, 0.1f, true, 2);
                    }
                    else
                    {
                        Scan("root_cluster_01", world, at, side < 0f ? 90f : -90f, 1.3f, 0.05f, true, 0);
                    }
                }
            }
            for (var x = -20f; x <= 20f; x += 4.4f)
            {
                var roll = rng.NextDouble();
                var at = new Vector3(x + Jitter(rng, 0.8f), 0f, -26.4f + Jitter(rng, 0.5f));
                if (roll < 0.45)
                {
                    Scan("dead_tree_trunk", world, at, Jitter(rng, 15f), 1.6f, 0.05f, true, 0);
                }
                else if (roll < 0.75)
                {
                    Scan("tree_stump_01", world, at, (float)rng.NextDouble() * 360f, 1.3f, 0.05f, true, 0);
                }
                else
                {
                    Scan("boulder_01", world, at, (float)rng.NextDouble() * 360f, 1.6f, 0.12f, true, 2);
                }
            }
            Bound(world, new Vector3(0f, 2f, -26.5f), new Vector3(48f, 4f, 1f));
            Bound(world, new Vector3(0f, 2f, 29f), new Vector3(48f, 4f, 1f));
            Bound(world, new Vector3(-23f, 2f, 1f), new Vector3(1f, 4f, 60f));
            Bound(world, new Vector3(23f, 2f, 1f), new Vector3(1f, 4f, 60f));

            Scan("tree_stump_01", world, new Vector3(-9f, 0f, -4f), 40f, 1.1f, 0.05f, true, 0);
            Scan("tree_stump_01", world, new Vector3(11f, 0f, -9f), 200f, 1.2f, 0.05f, true, 0);
            Scan("tree_stump_01", world, new Vector3(-14f, 0f, 10f), 120f, 1f, 0.05f, true, 0);
            Scan("tree_stump_01", world, new Vector3(15f, 0f, 14f), 300f, 1.3f, 0.05f, true, 0);
            Scan("boulder_01", world, new Vector3(-6f, 0f, -14f), 30f, 1.3f, 0.12f, true, 1);
            Scan("boulder_01", world, new Vector3(8f, 0f, -1f), 140f, 1.6f, 0.12f, true, 1);
            Scan("boulder_01", world, new Vector3(-10f, 0f, 9f), 260f, 1.2f, 0.12f, true, 1);
            Scan("boulder_01", world, new Vector3(13f, 0f, 4f), 75f, 1.8f, 0.12f, true, 1);
            Scan("boulder_01", world, new Vector3(-16f, 0f, -12f), 10f, 1.5f, 0.12f, true, 1);
            Scan("dead_tree_trunk_02", world, new Vector3(-12f, 0f, 2f), 30f, 1.2f, 0.1f, true, 1);
            Scan("dead_tree_trunk_02", world, new Vector3(9f, 0f, 9f), -50f, 1.1f, 0.1f, true, 1);
            Scan("dead_tree_trunk_02", world, new Vector3(14f, 0f, -16f), 80f, 1.2f, 0.1f, true, 1);
            Scan("dead_tree_trunk", world, new Vector3(-4f, 0f, 7f), 70f, 1.3f, 0.05f, true, 0);
            Scan("dead_tree_trunk", world, new Vector3(6f, 0f, -13f), 20f, 1.2f, 0.05f, true, 0);
            Scan("dead_tree_trunk", world, new Vector3(-15f, 0f, -19f), -30f, 1.4f, 0.05f, true, 0);

            for (var i = 0; i < 8; i++)
            {
                var angle = i * 45f + Jitter(rng, 14f);
                var radius = 4.6f + (float)rng.NextDouble() * 4.5f;
                var at = mouthCenter + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                Scan("root_cluster_01", world, at, angle + 90f + Jitter(rng, 30f), 0.55f + (float)rng.NextDouble() * 0.35f, 0.15f, false, 0);
            }
            for (var i = 0; i < 14; i++)
            {
                var angle = (float)rng.NextDouble() * 360f;
                var radius = 3.4f + (float)rng.NextDouble() * 11f;
                var at = mouthCenter + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                Scan("single_root", world, at, angle + 180f + Jitter(rng, 35f), 1.2f + (float)rng.NextDouble() * 0.8f, 0f, false, 1);
            }

            var torches = new[] { new Vector3(-4f, 0f, -13f), new Vector3(4f, 0f, -13f), new Vector3(-11f, 0f, 0f), new Vector3(11f, 0f, 3f), new Vector3(-6f, 0f, 12f), new Vector3(7f, 0f, 13f) };
            var flames = new List<Transform>(torches.Length);
            for (var i = 0; i < torches.Length; i++)
            {
                var torch = Place("torch_lit", world, torches[i], 0f, Fit.OnGround, true);
                var flame = new GameObject("Flame").AddComponent<Light>();
                flames.Add(flame.transform);
                flame.transform.SetParent(torch.transform, false);
                flame.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                flame.type = LightType.Point;
                flame.color = new Color(1f, 0.58f, 0.28f);
                flame.range = 9f;
                flame.intensity = tuning.TorchIntensity;
                flame.shadows = LightShadows.None;
                Assign(flame.gameObject.AddComponent<TorchFlicker>(), ("_seed", i * 3.7f), ("_tuning", tuning));
            }

            var mouthGo = new GameObject("Mouth");
            mouthGo.transform.position = mouthCenter;
            var pit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(pit.GetComponent<Collider>());
            pit.name = "Pit";
            pit.transform.SetParent(mouthGo.transform, false);
            pit.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            pit.transform.localScale = new Vector3(3.6f, 0.01f, 3.6f);
            pit.GetComponent<Renderer>().sharedMaterial = Mat("M_Pit", Shader.Find("Universal Render Pipeline/Lit"), null, new Color(0.012f, 0.008f, 0.008f), 0.55f);
            for (var i = 0; i < 3; i++)
            {
                var angle = 25f + i * 120f;
                var at = mouthCenter + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 1.6f;
                Scan("root_cluster_01", mouthGo.transform, at, angle, 1.15f, 0.08f, false, 0);
            }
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
            var soldierA = Spawn(paladinPrefab, units, new Vector3(-2f, 0f, -17f));
            var soldierB = Spawn(paladinPrefab, units, new Vector3(2f, 0f, -17f));
            var soldierC = Spawn(bloodPrefab, units, new Vector3(0f, 0f, -18.5f));
            Assign(soldierA.GetComponent<SoldierBrain>(), ("_formationIndex", 0));
            Assign(soldierB.GetComponent<SoldierBrain>(), ("_formationIndex", 1));
            Assign(soldierC.GetComponent<SoldierBrain>(), ("_formationIndex", 2));

            var lantern = new GameObject("Lantern").AddComponent<Light>();
            lantern.transform.SetParent(hero.transform, false);
            lantern.transform.localPosition = Vector3.up * tuning.LanternHeight;
            lantern.type = LightType.Point;
            lantern.color = tuning.LanternColor;
            lantern.intensity = tuning.LanternIntensity;
            lantern.range = tuning.LanternRange;
            lantern.shadows = LightShadows.None;

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.fieldOfView = tuning.CameraFov;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 140f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = tuning.NightFog;
            var cameraData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.SetRenderer(rendererIndex);
            cameraGo.AddComponent<AudioListener>();
            var offset = tuning.CameraOffset;
            cameraGo.transform.SetPositionAndRotation(hero.transform.position + Vector3.up * tuning.CameraLookHeight + offset, Quaternion.LookRotation(-offset));
            var follow = cameraGo.AddComponent<FollowCamera>();
            Assign(follow, ("_target", hero.transform), ("_tuning", tuning));

            var volume = new GameObject("PostFx").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            var hud = BuildHud();

            var gameGo = new GameObject("SliceGame");
            var pool = new GameObject("SkeletonPool").transform;
            pool.SetParent(gameGo.transform, false);
            pool.gameObject.SetActive(false);
            var fx = FxSetup.Build(gameGo.transform);
            var sound = SoundSetup.Build(gameGo.transform, camera, flames.ToArray());
            var game = gameGo.AddComponent<SliceGame>();
            Assign(game, ("_tuning", tuning), ("_hero", hero.GetComponent<Unit>()), ("_mouth", mouth), ("_poolRoot", pool), ("_unitRoot", units), ("_camera", follow), ("_hud", hud), ("_sun", moon), ("_lantern", lantern), ("_fx", fx), ("_sound", sound));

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
            var hint = Label(parent, font, "Hint", "WASD mover     Espaço ou clique golpear, o terceiro golpe é pesado     Shift avançar     R recomeçar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(1100f, 32f), 20, TextAnchor.LowerCenter);
            var hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            var creditsHint = Label(parent, font, "CreditsHint", "C ou Select  créditos", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 48f), new Vector2(300f, 30f), 18, TextAnchor.LowerRight);
            creditsHint.color = new Color(0.9f, 0.86f, 0.78f, 0.55f);

            var credits = new GameObject("Credits", typeof(RectTransform), typeof(Image));
            credits.transform.SetParent(parent, false);
            var cover = (RectTransform)credits.transform;
            cover.anchorMin = Vector2.zero;
            cover.anchorMax = Vector2.one;
            cover.offsetMin = Vector2.zero;
            cover.offsetMax = Vector2.zero;
            credits.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.025f, 0.94f);
            Label(credits.transform, font, "CreditsText", CreditsText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700f, 900f), 22, TextAnchor.MiddleCenter);
            credits.SetActive(false);

            var hud = canvasGo.AddComponent<SliceHud>();
            Assign(hud, ("_heroFill", heroFill), ("_mouthFill", mouthFill), ("_soldiers", soldiers), ("_message", message), ("_hint", hintGroup), ("_credits", credits));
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

        private static float Jitter(System.Random rng, float amount)
        {
            return ((float)rng.NextDouble() * 2f - 1f) * amount;
        }

        private static Material Tiled(Material source, string name, float tileX, float tileY)
        {
            var path = MatDir + "/PolyHaven/Tiled_" + name + ".mat";
            AssetDatabase.DeleteAsset(path);
            var mat = new Material(source);
            mat.SetTextureScale("_BaseMap", new Vector2(tileX, tileY));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void Flat(Transform parent, string name, Vector3 center, Vector2 size, float yaw, Material mat)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.SetPositionAndRotation(center, Quaternion.Euler(90f, yaw, 0f));
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(quad, StaticEditorFlags.BatchingStatic);
        }

        private static GameObject Scan(string name, Transform parent, Vector3 position, float yaw, float scale, float sink, bool solid, int lod)
        {
            var mat = PolyHavenSetup.Load(name);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PolyHavenSetup.Model(name), parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale *= scale;
            var hasGroup = go.GetComponentInChildren<LODGroup>() != null;
            var lodCount = LodCount(go);
            var chosen = Mathf.Min(lod, Mathf.Max(0, lodCount - 1));
            var shown = new List<MeshFilter>();
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                var materials = new Material[Mathf.Max(1, filter.sharedMesh.subMeshCount)];
                for (var i = 0; i < materials.Length; i++)
                {
                    materials[i] = mat;
                }
                renderer.sharedMaterials = materials;
                var index = LodIndex(filter.name);
                var visible = hasGroup || index < 0 || index == chosen;
                renderer.enabled = visible;
                if (index < 0 || index == (hasGroup ? 0 : chosen))
                {
                    shown.Add(filter);
                }
            }
            if (shown.Count == 0)
            {
                throw new InvalidOperationException("SliceSetup: no visible mesh for " + name + " at LOD " + lod);
            }
            var local = LocalBounds(go.transform, shown);
            var world = go.transform.TransformPoint(local.min).y;
            var top = go.transform.TransformPoint(local.max).y;
            var lift = position.y - Mathf.Min(world, top) - Mathf.Abs(top - world) * sink;
            go.transform.position += Vector3.up * lift;
            if (solid)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = local.center;
                box.size = local.size;
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        private static int LodIndex(string name)
        {
            var at = name.LastIndexOf("_LOD", StringComparison.Ordinal);
            if (at < 0 || at + 4 >= name.Length)
            {
                return -1;
            }
            return int.TryParse(name.Substring(at + 4), out var index) ? index : -1;
        }

        private static int LodCount(GameObject go)
        {
            return go.GetComponentsInChildren<MeshFilter>(true).Count(f => LodIndex(f.name) >= 0);
        }

        private static Bounds LocalBounds(Transform root, List<MeshFilter> filters)
        {
            var first = true;
            var bounds = new Bounds();
            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh.bounds;
                for (var c = 0; c < 8; c++)
                {
                    var corner = mesh.center + Vector3.Scale(mesh.extents, new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f));
                    var point = root.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (first)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }
            return bounds;
        }

        private static void Bound(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Bound");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        private static GameObject Ring(Transform parent, string kind, Color color, SliceTuning tuning)
        {
            var go = new GameObject("Ring");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, tuning.RingLift, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = RingMesh(tuning);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var material = FxSetup.Mat("M_Ring" + kind, Shader.Find("Universal Render Pipeline/Particles/Unlit"), FxSetup.BaseMap(), false, 0f);
            material.SetColor("_BaseColor", color);
            renderer.sharedMaterial = material;
            return go;
        }

        private static Mesh RingMesh(SliceTuning tuning)
        {
            const int segments = 64;
            var path = PrefabDir + "/RingMesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Ring" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            var radii = new[] { tuning.RingRadius - tuning.RingWidth, tuning.RingRadius, tuning.RingRadius + tuning.RingWidth };
            var alphas = new[] { 0f, 1f, 0f };
            var vertices = new Vector3[segments * 3];
            var colors = new Color[segments * 3];
            var uvs = new Vector2[segments * 3];
            var triangles = new int[segments * 12];
            for (var i = 0; i < segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                for (var r = 0; r < 3; r++)
                {
                    vertices[i * 3 + r] = side * radii[r];
                    colors[i * 3 + r] = new Color(1f, 1f, 1f, alphas[r]);
                    uvs[i * 3 + r] = new Vector2(0.5f, 0.5f);
                }
                var next = (i + 1) % segments;
                for (var r = 0; r < 2; r++)
                {
                    var t = i * 12 + r * 6;
                    var a = i * 3 + r;
                    var b = next * 3 + r;
                    triangles[t] = a;
                    triangles[t + 1] = b;
                    triangles[t + 2] = a + 1;
                    triangles[t + 3] = a + 1;
                    triangles[t + 4] = b;
                    triangles[t + 5] = b + 1;
                }
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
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
