using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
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
        private const string PreviewFolderName = "taken-ground-preview";
        private const string Tag = "RustGroundAssets: ";
        private const float BladeCutoff = 0.45f;
        private const int BladeWidth = 512;
        private const int BladeHeight = 256;
        private const int TuftSize = 256;
        private const int GridResolution = 256;
        private const int CookieResolution = 256;
        private const float CookieMargin = 18f;
        private const float TickSeconds = 1f / 12f;
        private const float FrameSeconds = 1f / 60f;
        private const float PulseCrest = 1.76f;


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
            new[] { "_MAIN_LIGHT_SHADOWS", "_ADDITIONAL_LIGHTS_VERTEX", "FOG_LINEAR", "EVALUATE_SH_VERTEX", "_LIGHT_COOKIES" },
            new[] { "_MAIN_LIGHT_SHADOWS_SCREEN", "_ADDITIONAL_LIGHTS", "_SHADOWS_SOFT", "FOG_EXP", "EVALUATE_SH_MIXED", "INSTANCING_ON", "LOD_FADE_CROSSFADE", "_LIGHT_COOKIES" },
            new[] { "_MAIN_LIGHT_SHADOWS_CASCADE", "_CLUSTER_LIGHT_LOOP", "DOTS_INSTANCING_ON", "_SCREEN_SPACE_IRRADIANCE", "USE_LEGACY_LIGHTMAPS", "REFLECTION_PROBE_ROTATION", "_REFLECTION_PROBE_ATLAS", "FOG_LINEAR", "_LIGHT_COOKIES" },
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
            if (ShaderUtil.ShaderHasError(shader))
            {
                throw new InvalidOperationException(Tag + "shader " + ShaderName + " has compile errors, so no material is written");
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
            var settings = RustGrowthSettings.Default;
            bool ok = true;
            var watch = Stopwatch.StartNew();
            var grid = TakenValley(settings);
            double takeMs = watch.Elapsed.TotalMilliseconds;
            float half = WorldLayout.Width * 0.5f;
            float maxX = grid.MinX + grid.Width * grid.CellSize;
            float maxZ = grid.MinZ + grid.Height * grid.CellSize;
            bool layoutOk = grid.CellSize >= 0.24f && grid.CellSize <= 0.34f && grid.MinX <= -half + 0.01f && maxX >= half - 0.01f && grid.MinZ <= WorldLayout.SouthZ + 0.01f && maxZ >= WorldLayout.NorthZ - 0.01f;
            Report(ref ok, "valley grid " + grid.Width + " x " + grid.Height + " cells of " + grid.CellSize.ToString("F3") + " m, x " + grid.MinX.ToString("F1") + " to " + maxX.ToString("F1") + ", z " + grid.MinZ.ToString("F1") + " to " + maxZ.ToString("F1") + ", taken in " + takeMs.ToString("F1") + " ms", layoutOk);

            float startClean = 1f - grid.Coverage;
            bool takenOk = startClean > 0.02f && startClean < 0.06f && grid.RegionCoverage(0) > 0.86f && grid.RegionCoverage(1) > 0.999f && grid.RegionCoverage(2) > 0.999f;
            Report(ref ok, "taken start: clean share " + startClean.ToString("P2") + ", rust per region " + grid.RegionCoverage(0).ToString("P1") + ", " + grid.RegionCoverage(1).ToString("P1") + ", " + grid.RegionCoverage(2).ToString("P1"), takenOk);

            var camp = WorldLayout.Camp;
            int campCell = grid.CellIndex(camp.x, camp.z);
            int bandCell = grid.CellIndex(camp.x + WorldLayout.CampRadius - 1f, camp.z);
            int outsideCell = grid.CellIndex(camp.x, camp.z + WorldLayout.CampRadius + 3f);
            bool campOk = grid.RustByte(campCell) == 0 && grid.LifeByte(campCell) > 250 && grid.RustByte(bandCell) == 0 && grid.LifeByte(bandCell) < 60 && grid.RustByte(outsideCell) >= RustGrid.SolidValue;
            Report(ref ok, "camp: centre rust " + grid.RustByte(campCell) + " life " + grid.LifeByte(campCell) + ", scorched band rust " + grid.RustByte(bandCell) + " life " + grid.LifeByte(bandCell) + ", 3 m outside rust " + grid.RustByte(outsideCell), campOk);

            CrustStats(grid, out float thinShare, out int thinnest, out float nearMean, out float farMean);
            bool crustOk = thinShare > 0.12f && thinShare < 0.6f && thinnest >= 130 && nearMean > farMean + 10f;
            Report(ref ok, "crust: thin share " + thinShare.ToString("P1") + ", thinnest " + thinnest + ", mean within 10 m of a mouth " + nearMean.ToString("F0") + ", mean beyond 25 m " + farMean.ToString("F0"), crustOk);

            float time = Advance(grid, 0f, 2f);
            float drift = Mathf.Abs(grid.Coverage - (1f - startClean));
            Report(ref ok, "taken land holds still for 2 s: coverage drift " + drift.ToString("F5"), drift < 0.0005f);

            var patch = new Vector2(-6f, 24f);
            grid.BurnPatch(patch.x, patch.y, 3f);
            float burned = Fraction(grid, patch, 2.4f);
            var line = new StringBuilder();
            float at8 = 0f;
            float at20 = 0f;
            float at40 = 0f;
            float tendrilAt = -1f;
            float tendrilDepth = -1f;
            for (int second = 1; second <= 40; second++)
            {
                time = Advance(grid, time, 1f);
                float share = Fraction(grid, patch, 2.4f);
                if (tendrilAt < 0f && share >= 0.08f)
                {
                    tendrilAt = second;
                    tendrilDepth = Deepest(grid, patch, 2.4f);
                }
                if (second % 4 == 0)
                {
                    line.Append(second).Append(" s ").Append(share.ToString("P0")).Append(", ");
                }
                if (second == 8)
                {
                    at8 = share;
                }
                else if (second == 20)
                {
                    at20 = share;
                }
                else if (second == 40)
                {
                    at40 = share;
                }
            }
            Report(ref ok, "regrowth of a 3 m burn while its mouth lives: " + line + "burned at once " + (1f - burned).ToString("P0"), burned < 0.001f && at8 < 0.3f && at20 > 0.15f && at40 > 0.85f);
            Report(ref ok, "tendrils first: when 8% of the core had regrown (" + tendrilAt + " s) rust already reached " + tendrilDepth.ToString("F2") + " m from the centre of the 2.4 m core", tendrilAt > 0f && tendrilDepth >= 0f && tendrilDepth < 1.6f);

            grid.BurnPatch(camp.x + WorldLayout.CampRadius - 1f, camp.z, 3f);
            time = Advance(grid, time, 45f);
            int campRust = CountRust(grid, new Vector2(camp.x, camp.z), WorldLayout.CampRadius - 0.3f);
            Report(ref ok, "a burn at the camp edge regrows outside but never enters the camp: rust cells inside " + campRust, campRust == 0);

            float rust0 = grid.RegionCoverage(0);
            float rust2 = grid.RegionCoverage(2);
            Vector3 mouth1 = WorldLayout.MouthPosition(1);
            grid.CleanseRegion(1, mouth1.x, mouth1.z, 5f);
            float waveWorst = AdvanceTimed(grid, ref time, 6f);
            int southOfWall = grid.RustByte(grid.CellIndex(0f, WorldLayout.WallZ(0) - 0.4f));
            int northOfWall = grid.RustByte(grid.CellIndex(0f, WorldLayout.WallZ(1) + 0.4f));
            bool cleanseOk = grid.RegionCoverage(1) == 0f && grid.IsRegionCleansed(1) && !grid.IsRegionAlive(1) && Mathf.Abs(grid.RegionCoverage(0) - rust0) < 0.002f && grid.RegionCoverage(2) >= rust2 - 0.0001f && southOfWall >= RustGrid.SolidValue && northOfWall >= RustGrid.SolidValue;
            Report(ref ok, "cleanse region 1 over 5 s: rust left " + grid.RegionCoverage(1).ToString("P2") + ", region 0 " + rust0.ToString("P2") + " to " + grid.RegionCoverage(0).ToString("P2") + ", region 2 " + grid.RegionCoverage(2).ToString("P2") + ", rust beside the walls " + southOfWall + " and " + northOfWall + ", worst tick " + waveWorst.ToString("F2") + " ms", cleanseOk);

            time = Advance(grid, time, 8f);
            float grass = LifeShare(grid, 1, 200);
            Report(ref ok, "region 1 greens behind the wave: grass on " + grass.ToString("P1") + " of it 8 s after the wave", grass > 0.95f);

            time = Advance(grid, time, 60f);
            grid.BurnPatch(mouth1.x - 9f, mouth1.z - 2f, 3f);
            time = Advance(grid, time, 40f);
            Report(ref ok, "a cleansed region never regrows: rust " + grid.RegionCoverage(1).ToString("P2") + " after 100 s and a fresh burn", grid.RegionCoverage(1) == 0f);

            Vector3 mouth0 = WorldLayout.MouthPosition(0);
            grid.CleanseRegion(0, mouth0.x, mouth0.z, 0f);
            time = Advance(grid, time, 1.2f);
            bool instantOk = grid.RegionCoverage(0) == 0f && grid.LifeByte(campCell) > 250 && !grid.IsRegionAlive(0) && grid.IsRegionAlive(2);
            Report(ref ok, "instant cleanse of region 0: rust " + grid.RegionCoverage(0).ToString("P2") + ", camp life " + grid.LifeByte(campCell) + ", living regions " + Alive(grid), instantOk);
            float twoThirds = 1f - grid.Coverage;
            Report(ref ok, "clean share with two regions cleansed " + twoThirds.ToString("P1"), twoThirds > 0.6f && twoThirds < 0.72f);

            var load = TakenValley(settings);
            var random = new SeededRandom(77);
            for (int i = 0; i < 40; i++)
            {
                load.BurnPatch(random.Range(-28f, 28f), random.Range(-12f, 84f), random.Range(1.8f, 3f));
            }
            var single = new Stopwatch();
            double total = 0.0;
            double worst = 0.0;
            int ticks = 0;
            float loadTime = 0f;
            bool cleansed = false;
            bool ringed = false;
            while (loadTime < 60f)
            {
                loadTime += TickSeconds;
                single.Restart();
                load.AdvanceRings(TickSeconds);
                if (!cleansed && loadTime > 10f)
                {
                    load.CleanseRegion(1, mouth1.x, mouth1.z, 5f);
                    cleansed = true;
                }
                if (!ringed && loadTime > 20f)
                {
                    load.Cleanse(4f, 70f, 9f, 1.2f);
                    ringed = true;
                }
                if (ticks % 6 == 0)
                {
                    float z = random.Value() < 0.5f ? random.Range(-12f, 7f) : random.Range(49f, 86f);
                    load.BurnPatch(random.Range(-28f, 28f), z, random.Range(1.8f, 2.5f));
                }
                load.Tick(TickSeconds, loadTime);
                load.ClearFlakes();
                double ms = single.Elapsed.TotalMilliseconds;
                total += ms;
                worst = Math.Max(worst, ms);
                ticks++;
            }
            double mean = total / ticks;
            Report(ref ok, "load over 60 s with 40 burns, a new burn every 0.5 s, a region cleanse and a ring: " + mean.ToString("F3") + " ms per tick, worst " + worst.ToString("F2") + " ms, growing " + load.GrowingCount + ", healing " + load.HealingCount, mean < 1.5 && worst < 8.0);

            Debug.Log(Tag + "SpreadSelfTest " + (ok ? "PASS" : "FAIL"));
            return ok;
        }

        public static void PreviewRender()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "td-runs", PreviewFolderName));
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;

            var sunRotation = Quaternion.Euler(28f, 145f, 0f);
            var moonRotation = Quaternion.Euler(42f, 22f, 0f);
            var sun = Directional("Sun", sunRotation);
            var moon = Directional("Moon", moonRotation);
            moon.enabled = false;
            RenderSettings.sun = sun;
            var takenCookie = SunCookie(sunRotation, -1000f, 0.12f, out Vector2 sunSize, out Vector2 sunOffset);
            var halfCookie = SunCookie(sunRotation, WorldLayout.WallZ(0), 0.12f, out _, out _);
            var moonCookie = SunCookie(moonRotation, WorldLayout.WallZ(0), 0.06f, out Vector2 moonSize, out Vector2 moonOffset);
            AttachCookie(sun, takenCookie, sunSize, sunOffset);
            AttachCookie(moon, moonCookie, moonSize, moonOffset);

            var buildWatch = Stopwatch.StartNew();
            var host = new GameObject("Rust Field");
            var field = host.AddComponent<RustField>();
            field.Build(new DemoContext());
            double buildMs = buildWatch.Elapsed.TotalMilliseconds;
            var grid = (RustGrid)ReadField(field, "_grid");
            var material = ReadField(field, "_material") as Material;
            var tufts = ReadField(field, "_tufts");
            var thorns = ReadField(field, "_thorns");
            Debug.Log(Tag + "preview: RustField.Build " + buildMs.ToString("F0") + " ms, ground " + DescribeMaterial(material) + ", tufts " + Count(tufts) + ", thorns " + Count(thorns) + ", map " + Describe(field.MapTexture));

            AddMouths();
            AddFire(WorldLayout.Camp + new Vector3(0f, 1.4f, 0f), 9f, 15f, new Color(1f, 0.55f, 0.2f));
            AddFire(WorldLayout.Camp + new Vector3(3.5f, 1.2f, 2.5f), 5f, 10f, new Color(1f, 0.5f, 0.18f));
            AddCard(UnitKind.Commander, new Vector3(0.5f, 0f, -16f), 2.1f);
            AddCard(UnitKind.Templar, new Vector3(-1.6f, 0f, -17f), 2f);
            AddCard(UnitKind.Crossbowman, new Vector3(2.2f, 0f, -18.4f), 1.9f);
            AddCard(UnitKind.Enferrujado, new Vector3(-5.5f, 0f, -4f), 1.9f);
            AddCard(UnitKind.Faminto, new Vector3(3f, 0f, -2f), 1.7f);
            AddCard(UnitKind.Faminto, new Vector3(-1.5f, 0f, 1f), 1.7f);
            AddCard(UnitKind.Bigorna, new Vector3(7.5f, 0f, 26f), 2.6f);
            AddCard(UnitKind.Faminto, new Vector3(3f, 0f, 21f), 1.7f);

            var cameraObject = new GameObject("Preview Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 28f;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 450f;
            camera.clearFlags = CameraClearFlags.SolidColor;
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
            bloom.intensity.Override(0.75f);
            bloom.threshold.Override(1f);
            bloom.scatter.Override(0.65f);
            bloom.clamp.Override(8f);
            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);
            var grade = profile.Add<ColorAdjustments>(true);
            var vignette = profile.Add<Vignette>(true);
            vignette.smoothness.Override(0.45f);
            var volume = new GameObject("Preview Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;

            var gloomSun = new Color(0.6f, 0.55f, 0.52f);
            var daySun = new Color(1f, 0.78f, 0.52f);
            var gloomSky = new Color(0.33f, 0.34f, 0.36f);
            var gloomEquator = new Color(0.37f, 0.3f, 0.26f);
            var gloomGround = new Color(0.15f, 0.115f, 0.095f);
            var gloomFog = new Color(0.3f, 0.2f, 0.15f);
            var gloomFilter = new Color(1f, 0.94f, 0.88f);
            SetSun(sun, gloomSun, 0.3f, 0.35f);
            SetLook(camera, grade, vignette, gloomSky, gloomEquator, gloomGround, gloomFog, 0.3f, 2.05f, 37f, 0.25f, 14f, -25f, gloomFilter, 0.4f);
            Color expected = Color.Lerp(gloomEquator, gloomSky, 0.667f).linear;
            Color measured = MeasureAmbient(camera, sun, moon);
            Debug.Log(Tag + "preview: a white Lit quad lit by the trilight ambient alone reads " + measured + " in linear, the gloom colours give " + expected);
            float time = Advance(grid, 0f, 1f);

            SetLook(camera, grade, vignette, gloomSky, gloomEquator, gloomGround, gloomFog, 0.3f, 2.05f, 205f, 0.25f, 14f, -25f, gloomFilter, 0.4f);
            RenderSettings.fog = false;
            Place(camera, new Vector3(0f, 0f, 30f), 205f, 58f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "0-valley-taken.png"));
            SaveMap(field.MapTexture, Path.Combine(folder, "map-taken.png"));
            RenderSettings.fog = true;

            SetLook(camera, grade, vignette, gloomSky, gloomEquator, gloomGround, gloomFog, 0.3f, 2.05f, 37f, 0.25f, 14f, -25f, gloomFilter, 0.4f);
            Place(camera, new Vector3(0f, 0f, -13f), 37f, 40f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "1-camp-taken.png"));

            Vector3 mouth0 = WorldLayout.MouthPosition(0);
            SetLook(camera, grade, vignette, gloomSky, gloomEquator, gloomGround, gloomFog, 0.3f, 2.05f, 27f, 0.25f, 14f, -25f, gloomFilter, 0.4f);
            Place(camera, mouth0 + new Vector3(3f, 0f, -2.5f), 27f, 40f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "2-mouth-veins.png"));

            SetLook(camera, grade, vignette, gloomSky, gloomEquator, gloomGround, gloomFog, 0.3f, 2.05f, 32f, 0.25f, 14f, -25f, gloomFilter, 0.4f);
            Place(camera, new Vector3(6f, 0f, 23f), 32f, 40f);
            Shot(field, material, camera, time, PulseCrest + 1.3f, Path.Combine(folder, "3-aldeia-veins.png"));

            AttachCookie(sun, halfCookie, sunSize, sunOffset);
            SetSun(sun, daySun, 1.7f, 0.85f);
            float ratio = CookieProof(camera, sun, moon, new Vector3(-4f, 0f, WorldLayout.WallZ(0)), out float litGain, out float shadedGain);
            Debug.Log(Tag + "preview: cookie proof, the sun adds " + litGain.ToString("F4") + " to the ground under the open cookie and " + shadedGain.ToString("F4") + " under the closed one, ratio " + ratio.ToString("F2") + " against a cookie dark level of 0.12");
            if (litGain < 0.01f || ratio > 0.5f)
            {
                throw new InvalidOperationException("the ground shader does not take the main light cookie: ratio " + ratio.ToString("F2") + ", lit gain " + litGain.ToString("F4"));
            }
            AttachCookie(sun, takenCookie, sunSize, sunOffset);
            SetSun(sun, gloomSun, 0.3f, 0.35f);

            field.BurnPatch(new Vector3(2f, 0f, -9f), 2.6f);
            field.BurnPatch(new Vector3(5.2f, 0f, -6.6f), 2.2f);
            field.BurnPatch(new Vector3(0.6f, 0f, -5.4f), 2.4f);
            time = Advance(grid, time, 0.6f);
            SetLook(camera, grade, vignette, gloomSky, gloomEquator, gloomGround, gloomFog, 0.3f, 2.05f, 22f, 0.25f, 14f, -25f, gloomFilter, 0.4f);
            Place(camera, new Vector3(3f, 0f, -7f), 22f, 40f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "4-burn-fresh.png"));
            time = Advance(grid, time, 11.4f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "5-burn-tendrils.png"));
            time = Advance(grid, time, 14f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "6-burn-filling.png"));

            field.CleanseRegion(0, mouth0, 5f);
            time = Advance(grid, time, 0.7f);
            SetLook(camera, grade, vignette, gloomSky, gloomEquator, gloomGround, gloomFog, 0.3f, 2.05f, 37f, 0.25f, 14f, -25f, gloomFilter, 0.4f);
            Place(camera, mouth0 + new Vector3(3f, 0f, -6f), 37f, 40f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "7-cleanse-wave.png"));
            time = Advance(grid, time, 1.6f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "7b-cleanse-behind.png"));

            time = Advance(grid, time, 9.7f);
            float third = 1f / WorldLayout.RegionCount;
            AttachCookie(sun, halfCookie, sunSize, sunOffset);
            SetSun(sun, Color.Lerp(gloomSun, daySun, third), Mathf.Lerp(0.3f, 1.7f, third), Mathf.Lerp(0.35f, 0.85f, third));
            float look = third * 0.75f;
            var sky = Color.Lerp(gloomSky, new Color(0.46f, 0.48f, 0.52f), look);
            var equator = Color.Lerp(gloomEquator, new Color(0.52f, 0.45f, 0.37f), look);
            var ground = Color.Lerp(gloomGround, new Color(0.24f, 0.2f, 0.15f), look);
            var fog = Color.Lerp(gloomFog, new Color(0.64f, 0.6f, 0.52f), look);
            float fogStart = Mathf.Lerp(0.3f, 1.3f, look);
            float fogEnd = Mathf.Lerp(2.05f, 5.9f, look);
            var filter = Color.Lerp(gloomFilter, new Color(1f, 0.98f, 0.95f), look);
            SetLook(camera, grade, vignette, sky, equator, ground, fog, fogStart, fogEnd, 37f, Mathf.Lerp(0.25f, 0.1f, look), 13f, Mathf.Lerp(-25f, -5f, look), filter, 0.35f);
            Place(camera, new Vector3(0f, 0f, 1.5f), 37f, 40f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "8-half-cleansed.png"));
            SaveMap(field.MapTexture, Path.Combine(folder, "map-half.png"));

            RenderSettings.fog = false;
            Place(camera, new Vector3(0f, 0f, 30f), 205f, 58f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "9-valley-half.png"));
            RenderSettings.fog = true;

            sun.enabled = false;
            moon.enabled = true;
            RenderSettings.sun = moon;
            SetSun(moon, new Color(0.5f, 0.68f, 0.85f), 1.4f, 0.7f);
            SetLook(camera, grade, vignette, new Color(0.12f, 0.14f, 0.16f), new Color(0.1f, 0.105f, 0.11f), new Color(0.035f, 0.037f, 0.04f), new Color(0.05f, 0.06f, 0.065f), 0.3f, 1.9f, 32f, -0.2f, 14f, -32f, new Color(0.95f, 0.98f, 1f), 0.5f);
            Place(camera, new Vector3(4f, 0f, 14f), 32f, 40f);
            Shot(field, material, camera, time, PulseCrest, Path.Combine(folder, "10-night-edge.png"));

            Object.DestroyImmediate(profile);
            Object.DestroyImmediate(takenCookie);
            Object.DestroyImmediate(halfCookie);
            Object.DestroyImmediate(moonCookie);
            Debug.Log(Tag + "preview images written to " + folder);
        }

        public static void Preview()
        {
            bool ok = true;
            try
            {
                Ensure();
                PreviewRender();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                ok = false;
            }
            Debug.Log(Tag + "Preview " + (ok ? "PASS" : "FAIL"));
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        public static void Verify()
        {
            bool ok = true;
            try
            {
                DemoSetup.Run();
                Debug.Log(Tag + "DemoSetup.Run ok");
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
            BlightAssets.ResetMaterialState(material);
            ApplyShaderDefaults(material, shader);
            var grassAlbedo = FindTexture("grass_albedo");
            var grassHeight = FindTexture("grass_height");
            var rustAlbedo = FindTexture("rust_albedo");
            var rustHeight = FindTexture("rust_height");
            var rustEmbers = FindTexture("rust_embers");
            var dirtAlbedo = FindTexture("dirt_albedo");
            var dirtHeight = FindTexture("dirt_height");
            material.SetTexture("_GrassAlbedo", grassAlbedo);
            material.SetTexture("_GrassHeight", grassHeight);
            material.SetTexture("_RustAlbedo", rustAlbedo);
            material.SetTexture("_RustHeight", rustHeight);
            material.SetTexture("_RustEmbers", rustEmbers);
            material.SetTexture("_DirtAlbedo", dirtAlbedo);
            material.SetTexture("_DirtHeight", dirtHeight);
            material.SetTexture("_RustMask", null);
            material.enableInstancing = false;
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            WarnIfNotNormalMap(grassHeight);
            WarnIfNotNormalMap(rustHeight);
            WarnIfNotNormalMap(dirtHeight);
            if (EditorJsonUtility.ToJson(material) != before)
            {
                EditorUtility.SetDirty(material);
                Debug.Log(Tag + "RustGround material configured: grass " + Name(grassAlbedo) + "/" + Name(grassHeight) + ", rust " + Name(rustAlbedo) + "/" + Name(rustHeight) + ", embers " + Name(rustEmbers) + ", dirt " + Name(dirtAlbedo) + "/" + Name(dirtHeight));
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

        private static void WarnIfNotNormalMap(Texture2D texture)
        {
            if (texture != null && HeightMode(texture) < 1.5f)
            {
                Debug.LogWarning(Tag + texture.name + " is not imported as a normal map; the ground shader reads it as one");
            }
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
            if (importer == null)
            {
                AssetDatabase.ImportAsset(BladeTexturePath, ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(BladeTexturePath) as TextureImporter;
            }
            if (importer == null)
            {
                throw new InvalidOperationException(Tag + "no texture importer for " + BladeTexturePath);
            }
            if (ConfigureBladeImporter(importer))
            {
                importer.SaveAndReimport();
                Debug.Log(Tag + "configured import settings of " + BladeTexturePath);
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(BladeTexturePath);
            if (texture == null)
            {
                throw new InvalidOperationException(Tag + BladeTexturePath + " did not import as a texture");
            }
            return texture;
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
            material.SetColor("_BaseColor", albedo != null ? new Color(0.46f, 0.41f, 0.39f, 1f) : new Color(0.12f, 0.095f, 0.085f, 1f));
            material.SetTexture("_BumpMap", normalMap ? normal : null);
            material.SetFloat("_BumpScale", 0.9f);
            material.SetFloat("_Metallic", 0.25f);
            material.SetFloat("_Smoothness", 0.24f);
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
            int cookieVariants = 0;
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
                    bool cookie = Array.IndexOf(sets[s], "_LIGHT_COOKIES") >= 0;
                    for (int st = 0; st < stages.Length; st++)
                    {
                        if (!pass.HasShaderStage(stages[st]))
                        {
                            continue;
                        }
                        var info = pass.CompileVariant(stages[st], sets[s], ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64);
                        compiled++;
                        if (cookie && info.Success)
                        {
                            cookieVariants++;
                        }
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
                Debug.Log(Tag + "pass " + p + " '" + pass.Name + "': " + names.Count + " keywords (cookie keyword " + (names.Contains("_LIGHT_COOKIES") ? "present" : "absent") + "), " + sets.Count + " keyword sets, " + passProblems + " variants with errors or warnings");
                problems += passProblems;
            }
            Debug.Log(Tag + "compiled " + compiled + " D3D variants (D3D11 and D3D12 share DXBC) in " + (watch.ElapsedMilliseconds / 1000.0).ToString("F1") + " s, " + cookieVariants + " of them with _LIGHT_COOKIES, " + problems + " with errors or warnings");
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
                if (valid.Contains(keywords[i]) && !result.Contains(keywords[i]))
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

        private static string Describe(Texture texture)
        {
            return texture != null ? texture.width + " x " + texture.height : "none";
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

        private static string Count(object instanced)
        {
            if (instanced == null)
            {
                return "off";
            }
            var property = instanced.GetType().GetProperty("Count");
            return property != null ? property.GetValue(instanced).ToString() : "?";
        }

        private static RustGrid TakenValley(RustGrowthSettings settings)
        {
            var grid = new RustGrid(WorldLayout.PlayArea, GridResolution, settings);
            grid.Take(new Vector2(WorldLayout.Camp.x, WorldLayout.Camp.z), WorldLayout.CampRadius);
            for (int i = 0; i < WorldLayout.RegionCount; i++)
            {
                Vector3 mouth = WorldLayout.MouthPosition(i);
                grid.AddMouth(mouth.x, mouth.z, WorldLayout.MouthRadius(i));
            }
            return grid;
        }

        private static void Report(ref bool ok, string message, bool pass)
        {
            Debug.Log(Tag + message + " " + (pass ? "OK" : "FAIL"));
            ok &= pass;
        }

        private static float Advance(RustGrid grid, float time, float seconds)
        {
            AdvanceTimed(grid, ref time, seconds);
            return time;
        }

        private static float AdvanceTimed(RustGrid grid, ref float time, float seconds)
        {
            float end = time + seconds;
            float sinceTick = 0f;
            double worst = 0.0;
            var single = new Stopwatch();
            while (time < end)
            {
                time += FrameSeconds;
                grid.AdvanceRings(FrameSeconds);
                sinceTick += FrameSeconds;
                if (sinceTick >= TickSeconds)
                {
                    single.Restart();
                    grid.Tick(sinceTick, time);
                    worst = Math.Max(worst, single.Elapsed.TotalMilliseconds);
                    grid.ClearFlakes();
                    sinceTick = 0f;
                }
            }
            return (float)worst;
        }

        private static float Fraction(RustGrid grid, Vector2 center, float radius)
        {
            int total = 0;
            int rust = 0;
            float squared = radius * radius;
            for (int z = 0; z < grid.Height; z++)
            {
                float dz = grid.MinZ + (z + 0.5f) * grid.CellSize - center.y;
                if (dz * dz > squared)
                {
                    continue;
                }
                for (int x = 0; x < grid.Width; x++)
                {
                    float dx = grid.MinX + (x + 0.5f) * grid.CellSize - center.x;
                    if (dx * dx + dz * dz > squared)
                    {
                        continue;
                    }
                    total++;
                    if (grid.RustByte(z * grid.Width + x) >= RustGrid.SolidValue)
                    {
                        rust++;
                    }
                }
            }
            return total > 0 ? (float)rust / total : 0f;
        }

        private static float Deepest(RustGrid grid, Vector2 center, float radius)
        {
            float best = -1f;
            float squared = radius * radius;
            for (int z = 0; z < grid.Height; z++)
            {
                float dz = grid.MinZ + (z + 0.5f) * grid.CellSize - center.y;
                if (dz * dz > squared)
                {
                    continue;
                }
                for (int x = 0; x < grid.Width; x++)
                {
                    float dx = grid.MinX + (x + 0.5f) * grid.CellSize - center.x;
                    float distance = dx * dx + dz * dz;
                    if (distance > squared || grid.RustByte(z * grid.Width + x) < RustGrid.SolidValue)
                    {
                        continue;
                    }
                    distance = Mathf.Sqrt(distance);
                    if (best < 0f || distance < best)
                    {
                        best = distance;
                    }
                }
            }
            return best;
        }

        private static int CountRust(RustGrid grid, Vector2 center, float radius)
        {
            int count = 0;
            float squared = radius * radius;
            for (int z = 0; z < grid.Height; z++)
            {
                float dz = grid.MinZ + (z + 0.5f) * grid.CellSize - center.y;
                for (int x = 0; x < grid.Width; x++)
                {
                    float dx = grid.MinX + (x + 0.5f) * grid.CellSize - center.x;
                    if (dx * dx + dz * dz <= squared && grid.RustByte(z * grid.Width + x) >= RustGrid.SolidValue)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        private static float LifeShare(RustGrid grid, int region, int limit)
        {
            int total = 0;
            int alive = 0;
            float minZ = WorldLayout.RegionMinZ(region);
            float maxZ = WorldLayout.RegionMaxZ(region);
            for (int z = 0; z < grid.Height; z++)
            {
                float wz = grid.MinZ + (z + 0.5f) * grid.CellSize;
                if (wz < minZ || wz >= maxZ)
                {
                    continue;
                }
                for (int x = 0; x < grid.Width; x++)
                {
                    total++;
                    if (grid.LifeByte(z * grid.Width + x) >= limit)
                    {
                        alive++;
                    }
                }
            }
            return total > 0 ? (float)alive / total : 0f;
        }

        private static void CrustStats(RustGrid grid, out float thinShare, out int thinnest, out float nearMean, out float farMean)
        {
            int rusted = 0;
            int thin = 0;
            thinnest = 255;
            double nearSum = 0.0;
            int nearCount = 0;
            double farSum = 0.0;
            int farCount = 0;
            for (int z = 0; z < grid.Height; z++)
            {
                float wz = grid.MinZ + (z + 0.5f) * grid.CellSize;
                for (int x = 0; x < grid.Width; x++)
                {
                    int value = grid.RustByte(z * grid.Width + x);
                    if (value < RustGrid.SolidValue)
                    {
                        continue;
                    }
                    float wx = grid.MinX + (x + 0.5f) * grid.CellSize;
                    float campX = wx - WorldLayout.Camp.x;
                    float campZ = wz - WorldLayout.Camp.z;
                    if (campX * campX + campZ * campZ < (WorldLayout.CampRadius + 3f) * (WorldLayout.CampRadius + 3f))
                    {
                        continue;
                    }
                    rusted++;
                    thinnest = Mathf.Min(thinnest, value);
                    if (value < 215)
                    {
                        thin++;
                    }
                    float nearest = float.MaxValue;
                    for (int i = 0; i < WorldLayout.RegionCount; i++)
                    {
                        Vector3 mouth = WorldLayout.MouthPosition(i);
                        float dx = wx - mouth.x;
                        float dz = wz - mouth.z;
                        nearest = Mathf.Min(nearest, Mathf.Sqrt(dx * dx + dz * dz) - WorldLayout.MouthRadius(i));
                    }
                    if (nearest < 10f)
                    {
                        nearSum += value;
                        nearCount++;
                    }
                    else if (nearest > 25f)
                    {
                        farSum += value;
                        farCount++;
                    }
                }
            }
            thinShare = rusted > 0 ? (float)thin / rusted : 0f;
            nearMean = nearCount > 0 ? (float)(nearSum / nearCount) : 0f;
            farMean = farCount > 0 ? (float)(farSum / farCount) : 0f;
        }

        private static string Alive(RustGrid grid)
        {
            var text = new StringBuilder();
            for (int i = 0; i < WorldLayout.RegionCount; i++)
            {
                if (grid.IsRegionAlive(i))
                {
                    text.Append(i).Append(' ');
                }
            }
            return text.Length > 0 ? text.ToString().Trim() : "none";
        }

        private static object ReadField(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(target) : null;
        }

        private static void WriteField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(target, value);
            }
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

        private static Light Directional(string name, Quaternion rotation)
        {
            var host = new GameObject(name);
            host.transform.SetPositionAndRotation(Vector3.zero, rotation);
            var light = host.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.shadowBias = 0.6f;
            light.shadowNormalBias = 0.35f;
            light.shadowNearPlane = 0.2f;
            return light;
        }

        private static void SetSun(Light light, Color color, float intensity, float shadowStrength)
        {
            light.color = color;
            light.intensity = intensity;
            light.shadowStrength = shadowStrength;
        }

        private static void AttachCookie(Light light, Texture2D cookie, Vector2 size, Vector2 offset)
        {
            light.cookie = cookie;
            var data = light.GetUniversalAdditionalLightData();
            data.lightCookieSize = size;
            data.lightCookieOffset = offset;
        }

        private static Texture2D SunCookie(Quaternion rotation, float litBelowZ, float dark, out Vector2 size, out Vector2 offset)
        {
            var right = rotation * Vector3.right;
            var up = rotation * Vector3.up;
            var forward = rotation * Vector3.forward;
            float halfWidth = WorldLayout.Width * 0.5f + CookieMargin;
            float south = WorldLayout.SouthZ - CookieMargin;
            float north = WorldLayout.NorthZ + CookieMargin;
            float minA = float.MaxValue;
            float maxA = float.MinValue;
            float minB = float.MaxValue;
            float maxB = float.MinValue;
            for (int corner = 0; corner < 4; corner++)
            {
                var point = new Vector3((corner & 1) == 0 ? -halfWidth : halfWidth, 0f, (corner & 2) == 0 ? south : north);
                float a = Vector3.Dot(point, right);
                float b = Vector3.Dot(point, up);
                minA = Mathf.Min(minA, a);
                maxA = Mathf.Max(maxA, a);
                minB = Mathf.Min(minB, b);
                maxB = Mathf.Max(maxB, b);
            }
            size = new Vector2(maxA - minA, maxB - minB);
            offset = new Vector2((minA + maxA) * 0.5f, (minB + maxB) * 0.5f);
            var pixels = new byte[CookieResolution * CookieResolution];
            for (int j = 0; j < CookieResolution; j++)
            {
                float b = offset.y + ((j + 0.5f) / CookieResolution - 0.5f) * size.y;
                for (int i = 0; i < CookieResolution; i++)
                {
                    float a = offset.x + ((i + 0.5f) / CookieResolution - 0.5f) * size.x;
                    var onPlane = right * a + up * b;
                    var ground = onPlane + forward * (-onPlane.y / forward.y);
                    float edge = litBelowZ + (Mathf.PerlinNoise(ground.x * 0.09f + 3.1f, 7.3f) - 0.5f) * 7f;
                    float t = Mathf.Clamp01((edge - ground.z) / 6f + 0.5f);
                    float value = Mathf.Lerp(dark, 1f, t * t * (3f - 2f * t));
                    pixels[j * CookieResolution + i] = (byte)(value * 255f + 0.5f);
                }
            }
            var texture = new Texture2D(CookieResolution, CookieResolution, TextureFormat.R8, false, true);
            texture.name = "Preview Cookie";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixelData(pixels, 0);
            texture.Apply(false, false);
            return texture;
        }

        private static void SetLook(Camera camera, ColorAdjustments grade, Vignette vignette, Color sky, Color equator, Color ground, Color fog, float fogStart, float fogEnd, float focus, float exposure, float contrast, float saturation, Color filter, float vignetteIntensity)
        {
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = fogStart * focus;
            RenderSettings.fogEndDistance = fogEnd * focus;
            camera.backgroundColor = fog;
            grade.postExposure.Override(exposure);
            grade.contrast.Override(contrast);
            grade.saturation.Override(saturation);
            grade.colorFilter.Override(filter);
            vignette.intensity.Override(vignetteIntensity);
        }

        private static Color MeasureAmbient(Camera camera, Light sun, Light moon)
        {
            var lit = Shader.Find(LitShaderName);
            if (lit == null)
            {
                return Color.clear;
            }
            var white = new Material(lit);
            white.SetColor("_BaseColor", Color.white);
            white.SetFloat("_Smoothness", 0f);
            white.SetFloat("_Metallic", 0f);
            white.SetFloat("_EnvironmentReflections", 0f);
            white.SetFloat("_SpecularHighlights", 0f);
            BaseShaderGUI.SetMaterialKeywords(white, UrpLitGUI.SetMaterialKeywords);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetPositionAndRotation(new Vector3(0f, -40f, 600f), Quaternion.Euler(90f, 0f, 0f));
            quad.transform.localScale = Vector3.one * 6f;
            quad.GetComponent<MeshRenderer>().sharedMaterial = white;
            var data = camera.GetUniversalAdditionalCameraData();
            bool post = data.renderPostProcessing;
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            bool fog = RenderSettings.fog;
            bool sunOn = sun.enabled;
            bool moonOn = moon.enabled;
            data.renderPostProcessing = false;
            camera.transform.SetPositionAndRotation(new Vector3(0f, -35f, 600f), Quaternion.Euler(90f, 0f, 0f));
            RenderSettings.fog = false;
            sun.enabled = false;
            moon.enabled = false;
            var target = RenderTexture.GetTemporary(64, 64, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(64, 64, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0f, 0f, 64f, 64f), 0, 0);
            image.Apply(false);
            Color value = image.GetPixel(32, 32).linear;
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            sun.enabled = sunOn;
            moon.enabled = moonOn;
            RenderSettings.fog = fog;
            camera.transform.SetPositionAndRotation(position, rotation);
            data.renderPostProcessing = post;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(quad);
            Object.DestroyImmediate(white);
            return value;
        }

        private static float CookieProof(Camera camera, Light sun, Light moon, Vector3 center, out float lit, out float shaded)
        {
            var data = camera.GetUniversalAdditionalCameraData();
            bool post = data.renderPostProcessing;
            bool ortho = camera.orthographic;
            float size = camera.orthographicSize;
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            bool fog = RenderSettings.fog;
            bool moonOn = moon.enabled;
            data.renderPostProcessing = false;
            RenderSettings.fog = false;
            moon.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 4f;
            camera.transform.SetPositionAndRotation(center + new Vector3(0f, 60f, 0f), Quaternion.Euler(90f, 0f, 0f));
            Vector2 withSun = MeanQuarters(camera);
            sun.enabled = false;
            Vector2 withoutSun = MeanQuarters(camera);
            sun.enabled = true;
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.orthographic = ortho;
            camera.orthographicSize = size;
            moon.enabled = moonOn;
            RenderSettings.fog = fog;
            data.renderPostProcessing = post;
            lit = withSun.x - withoutSun.x;
            shaded = withSun.y - withoutSun.y;
            return shaded / Mathf.Max(lit, 0.0001f);
        }

        private static Vector2 MeanQuarters(Camera camera)
        {
            const int Size = 64;
            var target = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0);
            image.Apply(false);
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            float low = 0f;
            float high = 0f;
            for (int y = 0; y < Size / 4; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    low += image.GetPixel(x, y).linear.grayscale;
                    high += image.GetPixel(x, Size - 1 - y).linear.grayscale;
                }
            }
            Object.DestroyImmediate(image);
            float count = Size * Size / 4f;
            return new Vector2(low / count, high / count);
        }

        private static void Place(Camera camera, Vector3 target, float distance, float pitch)
        {
            var rotation = Quaternion.Euler(pitch, 0f, 0f);
            camera.transform.SetPositionAndRotation(target + new Vector3(0f, 0.9f, 0f) - rotation * Vector3.forward * distance, rotation);
        }

        private static void Shot(RustField field, Material material, Camera camera, float time, float pulseTime, string path)
        {
            Call(field, "UpdateVeins", 30f);
            Call(field, "Upload");
            Call(field, "PushRings");
            WriteField(field, "_mapDirty", true);
            Call(field, "RefreshMap", 30f);
            if (material != null)
            {
                material.SetVector("_Pulse", new Vector4(pulseTime, WorldLayout.PulsePeriod, WorldLayout.PulseWavelength, 0f));
            }
            var grid = ReadField(field, "_grid");
            var tufts = ReadField(field, "_tufts");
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
            Debug.Log(Tag + "wrote " + path + " (clean share " + field.CleansedFraction.ToString("P1") + ", rust per region " + field.RegionCoverage(0).ToString("P0") + " " + field.RegionCoverage(1).ToString("P0") + " " + field.RegionCoverage(2).ToString("P0") + ")");
        }

        private static void SaveMap(Texture texture, string path)
        {
            if (!(texture is Texture2D map))
            {
                Debug.LogWarning(Tag + "no map texture to save");
                return;
            }
            const int Scale = 4;
            var source = map.GetPixels32();
            var scaled = new Color32[source.Length * Scale * Scale];
            int width = map.width * Scale;
            for (int y = 0; y < map.height * Scale; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    scaled[y * width + x] = source[(y / Scale) * map.width + x / Scale];
                }
            }
            var image = new Texture2D(width, map.height * Scale, TextureFormat.RGBA32, false);
            image.SetPixels32(scaled);
            image.Apply(false);
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            Debug.Log(Tag + "wrote " + path + " (" + map.width + " x " + map.height + " map, " + map.format + ")");
        }

        private static void AddMouths()
        {
            var lit = Shader.Find(LitShaderName);
            if (lit == null)
            {
                return;
            }
            var maw = new Material(lit);
            maw.name = "Preview Maw";
            maw.SetColor("_BaseColor", new Color(0.012f, 0.01f, 0.009f, 1f));
            maw.SetFloat("_Smoothness", 0.1f);
            maw.EnableKeyword("_EMISSION");
            maw.SetColor("_EmissionColor", new Color(0.16f, 0.03f, 0.005f, 1f));
            for (int i = 0; i < WorldLayout.RegionCount; i++)
            {
                Vector3 mouth = WorldLayout.MouthPosition(i);
                float radius = WorldLayout.MouthRadius(i);
                var pit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pit.name = "Preview Mouth " + i;
                Object.DestroyImmediate(pit.GetComponent<Collider>());
                pit.transform.position = mouth + new Vector3(0f, 0.01f, 0f);
                pit.transform.localScale = new Vector3(radius * 1.5f, 0.01f, radius * 1.5f);
                pit.GetComponent<MeshRenderer>().sharedMaterial = maw;
                AddFire(mouth + new Vector3(0f, 1.2f, 0f), 5f, radius * 2.5f + 6f, new Color(1f, 0.34f, 0.08f));
            }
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

        private static void AddFire(Vector3 position, float intensity, float range, Color color)
        {
            var fire = new GameObject("Fire").AddComponent<Light>();
            fire.type = LightType.Point;
            fire.color = color;
            fire.intensity = intensity;
            fire.range = range;
            fire.shadows = LightShadows.Soft;
            fire.transform.position = position;
        }
    }
}
