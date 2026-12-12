using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using PatrickGamedev.Core;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using UrpLitGUI = UnityEditor.Rendering.Universal.ShaderGUI.LitGUI;

namespace TechDemo.Editor
{
    public static class RustGroundAssets
    {
        public const string ShaderName = "TechDemo/RustGround";
        public const string ShaderPath = "Assets/TechDemo/Shaders/RustGround.shader";
        public const string BladeTexturePath = GroundFolder + "/grass_blades.png";

        private const string ResourcesRoot = "Assets/TechDemo/Resources/";
        private const string MaterialsFolder = "Assets/TechDemo/Resources/TechDemo/Materials";
        private const string TexturesFolder = "Assets/TechDemo/Resources/TechDemo/Textures";
        private const string GroundFolder = "Assets/TechDemo/Resources/TechDemo/Ground";
        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const string Tag = "RustGroundAssets: ";
        private const float BladeCutoff = 0.45f;
        private const int BladeWidth = 512;
        private const int BladeHeight = 256;
        private const int TuftSize = 256;
        private const float TickSeconds = 1f / 12f;
        private const float FrameSeconds = 1f / 60f;

        private static readonly string[] ForwardFull =
        {
            "_MAIN_LIGHT_SHADOWS_CASCADE", "_ADDITIONAL_LIGHTS", "_ADDITIONAL_LIGHT_SHADOWS", "_SHADOWS_SOFT_HIGH",
            "_SCREEN_SPACE_OCCLUSION", "_CLUSTER_LIGHT_LOOP", "FOG_EXP2", "_LIGHT_LAYERS", "_REFLECTION_PROBE_BLENDING",
            "_REFLECTION_PROBE_BOX_PROJECTION", "_LIGHT_COOKIES", "_DBUFFER_MRT3", "_WRITE_RENDERING_LAYERS"
        };

        private static readonly string[][] ForwardExtras =
        {
            new string[0],
            new[] { "DEBUG_DISPLAY" },
            new[] { "LIGHTMAP_ON", "DIRLIGHTMAP_COMBINED", "LIGHTMAP_SHADOW_MIXING", "SHADOWS_SHADOWMASK", "LIGHTMAP_BICUBIC_SAMPLING" },
            new[] { "DYNAMICLIGHTMAP_ON" },
            new[] { "PROBE_VOLUMES_L2" },
            new[] { "PROBE_VOLUMES_L1", "LOD_FADE_CROSSFADE", "INSTANCING_ON" }
        };

        private static readonly string[][] OtherSets =
        {
            new[] { "_MAIN_LIGHT_SHADOWS", "_ADDITIONAL_LIGHTS_VERTEX", "FOG_LINEAR", "EVALUATE_SH_VERTEX" },
            new[] { "_MAIN_LIGHT_SHADOWS_SCREEN", "_ADDITIONAL_LIGHTS", "_SHADOWS_SOFT", "FOG_EXP", "EVALUATE_SH_MIXED", "INSTANCING_ON", "LOD_FADE_CROSSFADE" },
            new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_CLUSTER_LIGHT_LOOP", "DOTS_INSTANCING_ON", "_SCREEN_SPACE_IRRADIANCE", "USE_LEGACY_LIGHTMAPS", "REFLECTION_PROBE_ROTATION", "_REFLECTION_PROBE_ATLAS" },
            new[] { "_CASTING_PUNCTUAL_LIGHT_SHADOW", "LOD_FADE_CROSSFADE", "INSTANCING_ON" },
            new[] { "_GBUFFER_NORMALS_OCT", "_WRITE_RENDERING_LAYERS", "LOD_FADE_CROSSFADE", "INSTANCING_ON" },
            new[] { "DOTS_INSTANCING_ON", "LOD_FADE_CROSSFADE" }
        };

        public static void Ensure()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(GroundFolder);
            var shader = LoadShader();
            if (shader == null)
            {
                throw new InvalidOperationException(Tag + "shader " + ShaderName + " not found at " + ShaderPath);
            }
            EnsureGroundMaterial(shader);
            var blades = EnsureBladeTexture();
            EnsureTuftMaterial(blades);
            EnsureThornMaterial();
            AssetDatabase.SaveAssets();
        }

        public static bool CheckShader()
        {
            var shader = LoadShader();
            if (shader == null)
            {
                Debug.LogError(Tag + "shader " + ShaderName + " not found");
                return false;
            }
            bool hasError = ShaderUtil.ShaderHasError(shader);
            int messageCount = ShaderUtil.GetShaderMessageCount(shader);
            var shaderData = ShaderUtil.GetShaderData(shader);
            int authoredPasses = shaderData != null && shaderData.SubshaderCount > 0 ? shaderData.GetSubshader(0).PassCount : 0;
            Debug.Log(Tag + "CheckShader " + ShaderName + ": ShaderHasError=" + hasError + ", message count=" + messageCount + ", supported=" + shader.isSupported + ", authored passes=" + authoredPasses + ", active passes=" + shader.passCount + " (1 means the fallback is active until URP renders a frame)");
            var messages = ShaderUtil.GetShaderMessages(shader);
            for (int i = 0; i < messages.Length; i++)
            {
                Debug.LogWarning(Tag + "shader message " + Describe(messages[i]));
            }
            int problems = (hasError ? 1 : 0) + messageCount + CompileVariants(shader);
            Debug.Log(Tag + "CheckShader result: " + (problems == 0 ? "CLEAN" : problems + " PROBLEMS"));
            return problems == 0;
        }

        public static bool SpreadSelfTest()
        {
            var area = new Bounds(Vector3.zero, new Vector3(64f, 12f, 64f));
            var settings = RustGrowthSettings.Default;
            bool ok = true;
            float time = 0f;

            var grid = new RustGrid(area, 256, settings);
            var mouth = new Vector2(8f, 10f);
            int firstSlot = grid.AddMouth(mouth.x, mouth.y, 3f);
            int repeatSlot = grid.AddMouth(mouth.x + 0.2f, mouth.y, 3f);
            bool repeatOk = firstSlot >= 0 && repeatSlot == firstSlot;
            Debug.Log(Tag + "repeated AddMouth at the same spot: slots " + firstSlot + " and " + repeatSlot + " " + (repeatOk ? "OK" : "FAIL"));
            ok &= repeatOk;
            var watch = Stopwatch.StartNew();
            int ticks = 0;
            while (time < 60f)
            {
                time += TickSeconds;
                grid.Tick(TickSeconds, time);
                ticks++;
            }
            double tickMs = watch.Elapsed.TotalMilliseconds / ticks;
            Reach(grid, mouth, 30f, out float meanRadius, out float maxReach, out int solid);
            bool claimOk = meanRadius >= 6f && meanRadius <= 11.5f && maxReach >= 8f && maxReach <= 17f;
            Debug.Log(Tag + "spread after 60 s: equivalent radius " + meanRadius.ToString("F2") + " m, furthest rust " + maxReach.ToString("F2") + " m, cells " + solid + ", frontier " + grid.FrontierCount + ", coverage " + grid.Coverage.ToString("P2") + ", " + tickMs.ToString("F3") + " ms per tick " + (claimOk ? "OK" : "FAIL"));
            ok &= claimOk;

            float centerRust = grid.Sample(mouth.x, mouth.y);
            float farRust = grid.Sample(-25f, -25f);
            bool sampleOk = centerRust > 0.9f && farRust < 0.01f;
            Debug.Log(Tag + "sample at mouth " + centerRust.ToString("F3") + ", far grass " + farRust.ToString("F3") + " " + (sampleOk ? "OK" : "FAIL"));
            ok &= sampleOk;

            grid.Cleanse(mouth.x, mouth.y, 12f, 1.2f);
            time = Advance(grid, time, 1.3f);
            Reach(grid, mouth, 11.5f, out _, out _, out int left);
            int burn = grid.BurnByte(grid.CellIndex(mouth.x + 3f, mouth.y));
            bool cleanseOk = left == 0 && burn > 100;
            Debug.Log(Tag + "cleanse r=12 over 1.2 s: rust cells left inside 11.5 m " + left + ", burn at 3 m " + burn + " " + (cleanseOk ? "OK" : "FAIL"));
            ok &= cleanseOk;

            time = Advance(grid, time, 20f);
            Reach(grid, mouth, 11.5f, out float regrowRadius, out _, out int regrown);
            bool regrowOk = regrown > 0;
            Debug.Log(Tag + "regrowth 20 s after cleanse with the mouth open: cells " + regrown + ", radius " + regrowRadius.ToString("F2") + " m " + (regrowOk ? "OK" : "FAIL"));
            ok &= regrowOk;

            bool removed = grid.RemoveMouth(mouth.x + 0.4f, mouth.y - 0.3f);
            time = Advance(grid, time, 3f);
            float before = grid.Coverage;
            time = Advance(grid, time, 30f);
            float after = grid.Coverage;
            bool removeOk = removed && after - before < 0.0005f;
            Debug.Log(Tag + "remove mouth: removed " + removed + ", coverage " + before.ToString("P3") + " 3 s after removal, " + after.ToString("P3") + " 30 s later " + (removeOk ? "OK" : "FAIL"));
            ok &= removeOk;

            var load = new RustGrid(area, 256, settings);
            load.StampPatches(5, settings.Seed, new Vector2(0f, -3f), 12f);
            load.AddMouth(-20f, 18f, 3f);
            load.AddMouth(18f, 20f, 3f);
            load.AddMouth(-22f, -16f, 3f);
            load.AddMouth(21f, -18f, 3f);
            load.AddMouth(0f, 26f, 3f);
            load.AddMouth(-4f, 10f, 3f);
            double worst = 0.0;
            watch.Restart();
            ticks = 0;
            float loadTime = 0f;
            var single = new Stopwatch();
            while (loadTime < 150f)
            {
                loadTime += TickSeconds;
                single.Restart();
                load.AdvanceRings(TickSeconds);
                if (ticks % 240 == 120)
                {
                    load.Cleanse(-20f, 18f, 9f, 1.2f);
                }
                load.Tick(TickSeconds, loadTime);
                load.ClearFlakes();
                worst = Math.Max(worst, single.Elapsed.TotalMilliseconds);
                ticks++;
            }
            double loadMs = watch.Elapsed.TotalMilliseconds / ticks;
            bool loadOk = loadMs < 4.0;
            Debug.Log(Tag + "six mouths for 150 s with cleanses: coverage " + load.Coverage.ToString("P1") + ", frontier " + load.FrontierCount + ", " + loadMs.ToString("F3") + " ms per tick, worst " + worst.ToString("F2") + " ms " + (loadOk ? "OK" : "FAIL"));
            ok &= loadOk;

            Debug.Log(Tag + "SpreadSelfTest " + (ok ? "PASS" : "FAIL"));
            return ok;
        }

        public static void PreviewRender()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "td-runs", "ground-preview"));
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sunObject = new GameObject("Sun");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.74f, 0.5f);
            sun.intensity = 2.4f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sunObject.transform.rotation = Quaternion.Euler(24f, 58f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.37f, 0.44f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.29f, 0.23f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.1f, 0.08f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.011f;
            var haze = new Color(0.42f, 0.35f, 0.3f);
            RenderSettings.fogColor = haze;

            var host = new GameObject("Rust Field");
            var field = host.AddComponent<RustField>();
            field.Build(new DemoContext());
            var grid = (RustGrid)ReadField(field, "_grid");
            var tufts = ReadField(field, "_tufts");
            var thorns = ReadField(field, "_thorns");
            Debug.Log(Tag + "preview: ground material " + DescribeMaterial(ReadField(field, "_material") as Material) + ", tufts " + (tufts != null ? tufts.GetType().GetProperty("Count").GetValue(tufts) : "off") + ", thorns " + (thorns != null ? thorns.GetType().GetProperty("Count").GetValue(thorns) : "off") + " with " + DescribeMaterial(ReadField(field, "_thornMaterial") as Material));

            var mouthA = new Vector2(-11f, 15f);
            var mouthB = new Vector2(14f, 11f);
            var mouthC = new Vector2(2f, 25f);
            field.AddMouth(new Vector3(mouthA.x, 0f, mouthA.y), 2.5f);
            field.AddMouth(new Vector3(mouthB.x, 0f, mouthB.y), 2.5f);
            field.AddMouth(new Vector3(mouthC.x, 0f, mouthC.y), 2.5f);
            float time = Advance(grid, 0f, 75f);

            AddCard(UnitKind.Templar, new Vector3(-1.5f, 0f, 6f), 2f);
            AddCard(UnitKind.Commander, new Vector3(0.6f, 0f, 5.2f), 2.1f);
            AddCard(UnitKind.Enferrujado, new Vector3(-8f, 0f, 12.5f), 1.9f);
            AddCard(UnitKind.Enferrujado, new Vector3(-6.5f, 0f, 14f), 1.9f);
            AddCard(UnitKind.Bigorna, new Vector3(11f, 0f, 9f), 2.6f);
            AddBlock(new Vector3(5f, 0f, 3f), new Vector3(1.4f, 1.1f, 1.2f));
            AddBlock(new Vector3(-4f, 0f, 2f), new Vector3(0.8f, 2.4f, 0.8f));
            AddFire(new Vector3(-10f, 1.2f, 13f), 7f, 10f);
            AddFire(new Vector3(3f, 1.2f, 8f), 5f, 8f);

            var cameraObject = new GameObject("Preview Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 28f;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 400f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = haze;
            camera.allowHDR = true;
            TargetCamera(tufts, camera);
            TargetCamera(thorns, camera);
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.renderShadows = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            int renderers = RendererCount();
            if (renderers > DemoPaths.Renderer3DIndex)
            {
                cameraData.SetRenderer(DemoPaths.Renderer3DIndex);
            }
            else
            {
                Debug.LogWarning(Tag + "preview: the pipeline lists " + renderers + " renderers, the 3D renderer at index " + DemoPaths.Renderer3DIndex + " is missing; run DemoSetup.Run first");
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.9f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.65f);
            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);
            var volume = new GameObject("Preview Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;

            Place(camera, new Vector3(2f, 0f, 11f), 42f);
            Shot(field, grid, tufts, camera, time, Path.Combine(folder, "1-dusk-overview.png"));

            Place(camera, new Vector3(mouthB.x - 5f, 0f, mouthB.y - 6f), 22f);
            Shot(field, grid, tufts, camera, time, Path.Combine(folder, "2-dusk-close.png"));

            grid.Cleanse(mouthA.x, mouthA.y, 9f, 1.4f);
            time = Advance(grid, time, 0.75f);
            Place(camera, new Vector3(mouthA.x + 1f, 0f, mouthA.y - 1f), 27f);
            Shot(field, grid, tufts, camera, time, Path.Combine(folder, "3-cleanse-ring.png"));

            time = Advance(grid, time, 2.5f);
            Shot(field, grid, tufts, camera, time, Path.Combine(folder, "4-after-cleanse.png"));

            time = Advance(grid, time, 12f);
            Shot(field, grid, tufts, camera, time, Path.Combine(folder, "5-ash-fading.png"));

            sun.color = new Color(0.62f, 0.7f, 0.82f);
            sun.intensity = 0.35f;
            sunObject.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
            RenderSettings.ambientSkyColor = new Color(0.07f, 0.085f, 0.11f);
            RenderSettings.ambientEquatorColor = new Color(0.06f, 0.06f, 0.07f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.02f);
            var night = new Color(0.05f, 0.06f, 0.075f);
            RenderSettings.fogColor = night;
            camera.backgroundColor = night;
            Place(camera, new Vector3(2f, 0f, 13f), 42f);
            Shot(field, grid, tufts, camera, time, Path.Combine(folder, "6-night.png"));

            Object.DestroyImmediate(profile);
            Debug.Log(Tag + "preview images written to " + folder);
        }

        public static void Verify()
        {
            bool ok = true;
            try
            {
                Ensure();
                Debug.Log(Tag + "Ensure ok");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                ok = false;
            }
            ok &= CheckShader();
            ok &= SpreadSelfTest();
            try
            {
                ProbeColorSpace();
                PreviewRender();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                ok = false;
            }
            Debug.Log(Tag + "Verify " + (ok ? "PASS" : "FAIL"));
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        public static void ProbeColorSpace()
        {
            var unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            var litShader = Shader.Find(LitShaderName);
            if (unlitShader == null || litShader == null)
            {
                Debug.LogWarning(Tag + "color probe skipped, URP shaders not found");
                return;
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            var unlit = new Material(unlitShader);
            unlit.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.5f, 1f));
            var materials = new[] { unlit, ProbeEmission(litShader, 0.5f), ProbeEmission(litShader, 2f) };
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            var quadRenderer = quad.GetComponent<MeshRenderer>();
            var camera = new GameObject("Probe Camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0f, -5f);
            camera.orthographic = true;
            camera.orthographicSize = 1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.allowHDR = true;
            camera.allowMSAA = false;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
            cameraData.antialiasing = AntialiasingMode.None;
            if (RendererCount() > DemoPaths.Renderer3DIndex)
            {
                cameraData.SetRenderer(DemoPaths.Renderer3DIndex);
            }
            var target = new RenderTexture(32, 32, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            camera.targetTexture = target;
            var readback = new Texture2D(32, 32, TextureFormat.RGBAHalf, false, true);
            var values = new float[materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                quadRenderer.sharedMaterial = materials[i];
                camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0f, 0f, 32f, 32f), 0, 0);
                readback.Apply(false);
                RenderTexture.active = previous;
                values[i] = readback.GetPixel(16, 16).r;
            }
            Debug.Log(Tag + "color probe: Color 0.5 renders " + values[0].ToString("F3") + ", [HDR] emission 0.5 renders " + values[1].ToString("F3") + ", [HDR] emission 2 renders " + values[2].ToString("F3") + " (0.214 and 4.59 mean sRGB to linear conversion)");
            camera.targetTexture = null;
            Object.DestroyImmediate(readback);
            Object.DestroyImmediate(target);
            for (int i = 0; i < materials.Length; i++)
            {
                Object.DestroyImmediate(materials[i]);
            }
        }

        private static Material ProbeEmission(Shader litShader, float value)
        {
            var material = new Material(litShader);
            material.SetColor("_BaseColor", Color.black);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(value, value, value, 1f));
            return material;
        }

        private static Shader LoadShader()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            return shader != null ? shader : Shader.Find(ShaderName);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void EnsureGroundMaterial(Shader shader)
        {
            string path = ResourcesRoot + DemoPaths.RustGroundMaterial + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                material.name = "RustGround";
                AssetDatabase.CreateAsset(material, path);
                material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Debug.Log(Tag + "created " + path);
            }
            string before = EditorJsonUtility.ToJson(material);
            if (material.shader != shader)
            {
                material.shader = shader;
            }
            ApplyShaderDefaults(material, shader);
            var grassAlbedo = FindTexture("grass_albedo");
            var grassHeight = FindTexture("grass_height");
            var rustAlbedo = FindTexture("rust_albedo");
            var rustHeight = FindTexture("rust_height");
            var rustEmbers = FindTexture("rust_embers");
            material.SetTexture("_GrassAlbedo", grassAlbedo);
            material.SetTexture("_GrassHeight", grassHeight);
            material.SetFloat("_GrassHeightMode", HeightMode(grassHeight));
            material.SetTexture("_RustAlbedo", rustAlbedo);
            material.SetTexture("_RustHeight", rustHeight);
            material.SetFloat("_RustHeightMode", HeightMode(rustHeight));
            material.SetTexture("_RustEmbers", rustEmbers);
            material.SetTexture("_RustMask", null);
            material.enableInstancing = false;
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (EditorJsonUtility.ToJson(material) != before)
            {
                EditorUtility.SetDirty(material);
                Debug.Log(Tag + "RustGround material configured: grass " + Name(grassAlbedo) + "/" + Name(grassHeight) + " mode " + HeightMode(grassHeight) + ", rust " + Name(rustAlbedo) + "/" + Name(rustHeight) + " mode " + HeightMode(rustHeight) + ", embers " + Name(rustEmbers));
            }
            else
            {
                Debug.Log(Tag + "RustGround material unchanged");
            }
        }

        private static void ApplyShaderDefaults(Material material, Shader shader)
        {
            int count = shader.GetPropertyCount();
            for (int i = 0; i < count; i++)
            {
                string name = shader.GetPropertyName(i);
                switch (shader.GetPropertyType(i))
                {
                    case ShaderPropertyType.Float:
                    case ShaderPropertyType.Range:
                        material.SetFloat(name, shader.GetPropertyDefaultFloatValue(i));
                        break;
                    case ShaderPropertyType.Color:
                        material.SetColor(name, shader.GetPropertyDefaultVectorValue(i));
                        break;
                    case ShaderPropertyType.Vector:
                        material.SetVector(name, shader.GetPropertyDefaultVectorValue(i));
                        break;
                }
            }
        }

        private static Texture2D FindTexture(string fileName)
        {
            if (!AssetDatabase.IsValidFolder(TexturesFolder))
            {
                return null;
            }
            string[] guids = AssetDatabase.FindAssets(fileName + " t:Texture2D", new[] { TexturesFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (Path.GetFileNameWithoutExtension(path) == fileName && Path.GetDirectoryName(path).Replace('\\', '/') == TexturesFolder)
                {
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }
            }
            return null;
        }

        private static float HeightMode(Texture2D texture)
        {
            if (texture == null)
            {
                return 0f;
            }
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
            if (importer == null)
            {
                return 0f;
            }
            if (importer.textureType == TextureImporterType.NormalMap)
            {
                return 2f;
            }
            return importer.sRGBTexture ? 1f : 0f;
        }

        private static Texture2D EnsureBladeTexture()
        {
            byte[] png = BuildBladePng();
            string fullPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, BladeTexturePath);
            bool exists = File.Exists(fullPath);
            if (!exists || !SameBytes(File.ReadAllBytes(fullPath), png))
            {
                File.WriteAllBytes(fullPath, png);
                AssetDatabase.ImportAsset(BladeTexturePath, ImportAssetOptions.ForceSynchronousImport);
                Debug.Log(Tag + (exists ? "updated " : "created ") + BladeTexturePath);
            }
            var importer = AssetImporter.GetAtPath(BladeTexturePath) as TextureImporter;
            if (importer != null && ConfigureBladeImporter(importer))
            {
                importer.SaveAndReimport();
                Debug.Log(Tag + "configured import settings of " + BladeTexturePath);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(BladeTexturePath);
        }

        private static bool ConfigureBladeImporter(TextureImporter importer)
        {
            bool changed = false;
            if (importer.textureType != TextureImporterType.Default)
            {
                importer.textureType = TextureImporterType.Default;
                changed = true;
            }
            if (importer.textureShape != TextureImporterShape.Texture2D)
            {
                importer.textureShape = TextureImporterShape.Texture2D;
                changed = true;
            }
            if (!importer.sRGBTexture)
            {
                importer.sRGBTexture = true;
                changed = true;
            }
            if (importer.alphaSource != TextureImporterAlphaSource.FromInput)
            {
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                changed = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }
            if (!importer.mipmapEnabled)
            {
                importer.mipmapEnabled = true;
                changed = true;
            }
            if (!importer.mipMapsPreserveCoverage)
            {
                importer.mipMapsPreserveCoverage = true;
                changed = true;
            }
            if (!Mathf.Approximately(importer.alphaTestReferenceValue, BladeCutoff))
            {
                importer.alphaTestReferenceValue = BladeCutoff;
                changed = true;
            }
            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Trilinear)
            {
                importer.filterMode = FilterMode.Trilinear;
                changed = true;
            }
            if (importer.maxTextureSize != BladeWidth)
            {
                importer.maxTextureSize = BladeWidth;
                changed = true;
            }
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                changed = true;
            }
            return changed;
        }

        private static void EnsureTuftMaterial(Texture2D blades)
        {
            var lit = Shader.Find(LitShaderName);
            if (lit == null)
            {
                Debug.LogWarning(Tag + "shader " + LitShaderName + " not found, grass tuft material skipped");
                return;
            }
            string path = ResourcesRoot + RustField.TuftMaterialPath + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(lit);
                material.name = "GrassTuft";
                AssetDatabase.CreateAsset(material, path);
                material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Debug.Log(Tag + "created " + path);
            }
            string before = EditorJsonUtility.ToJson(material);
            if (material.shader != lit)
            {
                material.shader = lit;
            }
            material.SetFloat("_WorkflowMode", 1f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", BladeCutoff);
            material.SetFloat("_Cull", 0f);
            material.SetFloat("_ReceiveShadows", 1f);
            material.SetFloat("_QueueOffset", 0f);
            material.SetTexture("_BaseMap", blades);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BumpMap", null);
            material.SetFloat("_Smoothness", 0.08f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            material.enableInstancing = true;
            BaseShaderGUI.SetMaterialKeywords(material, UrpLitGUI.SetMaterialKeywords);
            if (EditorJsonUtility.ToJson(material) != before)
            {
                EditorUtility.SetDirty(material);
                Debug.Log(Tag + "GrassTuft material configured (blades " + Name(blades) + ", keywords " + string.Join(" ", material.shaderKeywords) + ", queue " + material.renderQueue + ")");
            }
            else
            {
                Debug.Log(Tag + "GrassTuft material unchanged");
            }
        }

        private static void EnsureThornMaterial()
        {
            var lit = Shader.Find(LitShaderName);
            if (lit == null)
            {
                Debug.LogWarning(Tag + "shader " + LitShaderName + " not found, thorn material skipped");
                return;
            }
            string path = ResourcesRoot + RustField.ThornMaterialPath + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(lit);
                material.name = "RustThorn";
                AssetDatabase.CreateAsset(material, path);
                material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Debug.Log(Tag + "created " + path);
            }
            string before = EditorJsonUtility.ToJson(material);
            if (material.shader != lit)
            {
                material.shader = lit;
            }
            var albedo = FindTexture("rust_albedo");
            var normal = FindTexture("rust_height");
            bool normalMap = normal != null && HeightMode(normal) > 1.5f;
            material.SetFloat("_WorkflowMode", 1f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_Cull", 0f);
            material.SetFloat("_ReceiveShadows", 1f);
            material.SetFloat("_QueueOffset", 0f);
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", new Vector2(1f, 0.6f));
            material.SetTextureOffset("_BaseMap", Vector2.zero);
            material.SetColor("_BaseColor", albedo != null ? new Color(0.72f, 0.6f, 0.52f, 1f) : new Color(0.18f, 0.1f, 0.075f, 1f));
            material.SetTexture("_BumpMap", normalMap ? normal : null);
            material.SetFloat("_BumpScale", 0.7f);
            material.SetFloat("_Metallic", 0.5f);
            material.SetFloat("_Smoothness", 0.4f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetFloat("_SpecularHighlights", 1f);
            material.SetFloat("_EnvironmentReflections", 1f);
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            material.enableInstancing = true;
            BaseShaderGUI.SetMaterialKeywords(material, UrpLitGUI.SetMaterialKeywords);
            if (EditorJsonUtility.ToJson(material) != before)
            {
                EditorUtility.SetDirty(material);
                Debug.Log(Tag + "RustThorn material configured (albedo " + Name(albedo) + ", normal " + (normalMap ? Name(normal) : "none") + ", keywords " + string.Join(" ", material.shaderKeywords) + ")");
            }
            else
            {
                Debug.Log(Tag + "RustThorn material unchanged");
            }
        }

        private static byte[] BuildBladePng()
        {
            var pixels = new Color[BladeWidth * BladeHeight];
            var random = new SeededRandom(4127);
            DrawTuft(pixels, 0, random, 17, 0.1f);
            DrawTuft(pixels, TuftSize, random, 14, 0.45f);
            var colors = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                colors[i] = pixels[i];
            }
            var texture = new Texture2D(BladeWidth, BladeHeight, TextureFormat.RGBA32, false);
            texture.SetPixels32(colors);
            texture.Apply(false);
            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            return png;
        }

        private static void DrawTuft(Color[] pixels, int offsetX, SeededRandom random, int blades, float dryChance)
        {
            var greenBase = new Color(0.19f, 0.26f, 0.085f);
            var greenTip = new Color(0.6f, 0.67f, 0.26f);
            var dryBase = new Color(0.33f, 0.29f, 0.13f);
            var dryTip = new Color(0.78f, 0.68f, 0.4f);
            float center = TuftSize * 0.5f;
            for (int b = 0; b < blades; b++)
            {
                float spread = (random.Value() + random.Value() + random.Value() - 1.5f) * 62f;
                var root = new Vector2(center + spread, 1f);
                float height = random.Range(105f, 246f);
                float lean = spread * 0.85f + random.Range(-42f, 42f);
                var tip = new Vector2(Mathf.Clamp(root.x + lean, 10f, TuftSize - 10f), height);
                var direction = (tip - root).normalized;
                var side = new Vector2(-direction.y, direction.x);
                var control = (root + tip) * 0.5f + side * random.Range(-26f, 26f) + new Vector2(0f, height * 0.1f);
                float width = random.Range(7f, 12f);
                bool dry = random.Value() < dryChance;
                Color baseColor = dry ? dryBase : greenBase;
                Color tipColor = dry ? dryTip : greenTip;
                float shade = random.Range(0.85f, 1.12f);
                float length = Vector2.Distance(root, control) + Vector2.Distance(control, tip);
                int steps = Mathf.CeilToInt(length / 0.6f);
                for (int s = 0; s <= steps; s++)
                {
                    float t = (float)s / steps;
                    float u = 1f - t;
                    var point = u * u * root + 2f * u * t * control + t * t * tip;
                    float radius = Mathf.Lerp(width, 0.7f, t * (0.55f + 0.45f * t)) * 0.5f;
                    Color color = Color.Lerp(baseColor, tipColor, Mathf.SmoothStep(0f, 1f, t)) * (shade * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(t * 3f)));
                    Stamp(pixels, offsetX, point, radius, color);
                }
            }
        }

        private static void Stamp(Color[] pixels, int offsetX, Vector2 center, float radius, Color color)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - radius - 1f));
            int x1 = Mathf.Min(TuftSize - 1, Mathf.CeilToInt(center.x + radius + 1f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(center.y - radius - 1f));
            int y1 = Mathf.Min(BladeHeight - 1, Mathf.CeilToInt(center.y + radius + 1f));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - center.x;
                    float dy = y + 0.5f - center.y;
                    float coverage = Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    if (coverage <= 0f)
                    {
                        continue;
                    }
                    int index = y * BladeWidth + offsetX + x;
                    Color current = pixels[index];
                    Color mixed = current.a <= 0f ? color : Color.Lerp(current, color, coverage);
                    mixed.a = Mathf.Max(current.a, coverage);
                    pixels[index] = mixed;
                }
            }
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static int CompileVariants(Shader shader)
        {
            var data = ShaderUtil.GetShaderData(shader);
            if (data == null || data.SubshaderCount == 0)
            {
                Debug.LogError(Tag + "no shader data for " + ShaderName);
                return 1;
            }
            var subshader = data.GetSubshader(0);
            var stages = new[] { ShaderType.Vertex, ShaderType.Fragment };
            var seen = new HashSet<string>();
            int problems = 0;
            int compiled = 0;
            var watch = Stopwatch.StartNew();
            for (int p = 0; p < subshader.PassCount; p++)
            {
                var pass = subshader.GetPass(p);
                var passId = new PassIdentifier(0, (uint)p);
                var keywords = ShaderUtil.GetPassKeywords(shader, in passId);
                var names = new HashSet<string>();
                for (int k = 0; k < keywords.Length; k++)
                {
                    names.Add(keywords[k].name);
                }
                var sets = new List<string[]>();
                sets.Add(new string[0]);
                foreach (string name in names)
                {
                    sets.Add(new[] { name });
                }
                for (int e = 0; e < ForwardExtras.Length; e++)
                {
                    sets.Add(Filter(Concat(ForwardFull, ForwardExtras[e]), names));
                }
                for (int o = 0; o < OtherSets.Length; o++)
                {
                    sets.Add(Filter(OtherSets[o], names));
                }
                int passProblems = 0;
                for (int s = 0; s < sets.Count; s++)
                {
                    for (int st = 0; st < stages.Length; st++)
                    {
                        if (!pass.HasShaderStage(stages[st]))
                        {
                            continue;
                        }
                        var info = pass.CompileVariant(stages[st], sets[s], ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64);
                        compiled++;
                        bool bad = !info.Success;
                        var messages = info.Messages;
                        if (messages != null)
                        {
                            for (int m = 0; m < messages.Length; m++)
                            {
                                if (messages[m].severity != ShaderCompilerMessageSeverity.Error && messages[m].severity != ShaderCompilerMessageSeverity.Warning)
                                {
                                    continue;
                                }
                                bad = true;
                                string text = pass.Name + " " + stages[st] + ": " + Describe(messages[m]);
                                if (seen.Add(text))
                                {
                                    Debug.LogWarning(Tag + text + " [" + string.Join(" ", sets[s]) + "]");
                                }
                            }
                        }
                        if (bad)
                        {
                            passProblems++;
                        }
                    }
                }
                Debug.Log(Tag + "pass " + p + " '" + pass.Name + "': " + names.Count + " keywords, " + sets.Count + " keyword sets, " + passProblems + " variants with errors or warnings");
                problems += passProblems;
            }
            Debug.Log(Tag + "compiled " + compiled + " D3D variants (D3D11 and D3D12 share DXBC) in " + (watch.ElapsedMilliseconds / 1000.0).ToString("F1") + " s, " + problems + " with errors or warnings");
            return problems;
        }

        private static string[] Concat(string[] a, string[] b)
        {
            var result = new string[a.Length + b.Length];
            a.CopyTo(result, 0);
            b.CopyTo(result, a.Length);
            return result;
        }

        private static string[] Filter(string[] keywords, HashSet<string> valid)
        {
            var result = new List<string>();
            for (int i = 0; i < keywords.Length; i++)
            {
                if (valid.Contains(keywords[i]))
                {
                    result.Add(keywords[i]);
                }
            }
            return result.ToArray();
        }

        private static string Describe(ShaderMessage message)
        {
            return message.severity + " [" + message.platform + "] " + message.message + " (" + message.file + ":" + message.line + ") " + message.messageDetails;
        }

        private static string Name(Object asset)
        {
            return asset != null ? asset.name : "none";
        }

        private static string DescribeMaterial(Material material)
        {
            if (material == null)
            {
                return "none";
            }
            return material.name + " (" + (material.shader != null ? material.shader.name : "no shader") + ")";
        }

        private static float Advance(RustGrid grid, float time, float seconds)
        {
            float end = time + seconds;
            float sinceTick = 0f;
            while (time < end)
            {
                time += FrameSeconds;
                grid.AdvanceRings(FrameSeconds);
                sinceTick += FrameSeconds;
                if (sinceTick >= TickSeconds)
                {
                    grid.Tick(sinceTick, time);
                    grid.ClearFlakes();
                    sinceTick = 0f;
                }
            }
            return time;
        }

        private static void Reach(RustGrid grid, Vector2 center, float limit, out float equivalentRadius, out float furthest, out int cells)
        {
            cells = 0;
            furthest = 0f;
            float limitSquared = limit * limit;
            for (int z = 0; z < grid.Height; z++)
            {
                float wz = grid.MinZ + (z + 0.5f) * grid.CellSize - center.y;
                for (int x = 0; x < grid.Width; x++)
                {
                    float wx = grid.MinX + (x + 0.5f) * grid.CellSize - center.x;
                    float squared = wx * wx + wz * wz;
                    if (squared > limitSquared || grid.RustByte(z * grid.Width + x) < RustGrid.SolidValue)
                    {
                        continue;
                    }
                    cells++;
                    furthest = Mathf.Max(furthest, Mathf.Sqrt(squared));
                }
            }
            equivalentRadius = Mathf.Sqrt(cells * grid.CellSize * grid.CellSize / Mathf.PI);
        }

        private static object ReadField(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(target) : null;
        }

        private static void Call(object target, string name, params object[] arguments)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (method == null)
            {
                Debug.LogWarning(Tag + "method " + name + " not found on " + target.GetType().Name);
                return;
            }
            method.Invoke(target, arguments);
        }

        private static void TargetCamera(object instanced, Camera camera)
        {
            if (instanced == null || !(ReadField(instanced, "_params") is RenderParams[] renderParams))
            {
                return;
            }
            for (int i = 0; i < renderParams.Length; i++)
            {
                renderParams[i].camera = camera;
            }
        }

        private static int RendererCount()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null)
            {
                return 0;
            }
            var list = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
            return list != null && list.isArray ? list.arraySize : 0;
        }

        private static void Place(Camera camera, Vector3 target, float distance)
        {
            var rotation = Quaternion.Euler(40f, 0f, 0f);
            camera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
        }

        private static void Shot(RustField field, RustGrid grid, object tufts, Camera camera, float time, string path)
        {
            Call(field, "Upload");
            Call(field, "PushRings");
            var thorns = ReadField(field, "_thorns");
            if (tufts != null)
            {
                Call(tufts, "UpdateTargets", grid);
                Call(tufts, "Render", time, 30f);
            }
            if (thorns != null)
            {
                Call(thorns, "UpdateTargets", grid);
                Call(thorns, "Render", 30f);
            }
            const int Width = 1600;
            const int Height = 900;
            var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            camera.Render();
            if (tufts != null)
            {
                Call(tufts, "Render", time, 30f);
            }
            if (thorns != null)
            {
                Call(thorns, "Render", 30f);
            }
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
            image.Apply(false);
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            Debug.Log(Tag + "wrote " + path + " (coverage " + grid.Coverage.ToString("P1") + ")");
        }

        private static void AddCard(UnitKind kind, Vector3 feet, float height)
        {
            var template = Resources.Load<Material>(DemoPaths.CardMaterial);
            var texture = Resources.Load<Texture2D>(DemoPaths.CharacterTexture(kind));
            if (template == null || texture == null)
            {
                return;
            }
            var card = GameObject.CreatePrimitive(PrimitiveType.Quad);
            card.name = kind.ToString();
            Object.DestroyImmediate(card.GetComponent<Collider>());
            float width = height * texture.width / texture.height;
            card.transform.position = feet + new Vector3(0f, height * 0.5f, 0f);
            card.transform.localScale = new Vector3(width, height, 1f);
            var material = new Material(template);
            material.SetTexture("_BaseMap", texture);
            var meshRenderer = card.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.On;
        }

        private static void AddBlock(Vector3 feet, Vector3 size)
        {
            var template = Resources.Load<Material>(DemoPaths.StoneMaterial);
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.position = feet + new Vector3(0f, size.y * 0.5f, 0f);
            block.transform.localScale = size;
            if (template != null)
            {
                block.GetComponent<MeshRenderer>().sharedMaterial = template;
            }
        }

        private static void AddFire(Vector3 position, float intensity, float range)
        {
            var fire = new GameObject("Fire").AddComponent<Light>();
            fire.type = LightType.Point;
            fire.color = new Color(1f, 0.52f, 0.18f);
            fire.intensity = intensity;
            fire.range = range;
            fire.shadows = LightShadows.Soft;
            fire.transform.position = position;
        }
    }
}
