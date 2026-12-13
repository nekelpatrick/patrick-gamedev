using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UrpLitGUI = UnityEditor.Rendering.Universal.ShaderGUI.LitGUI;

namespace TechDemo.Editor
{
    public static class RenderVerify
    {
        private const string ShotsFolderArgument = "-renderShots";
        private const int ShotWidth = 1920;
        private const int ShotHeight = 1080;
        private const float Pitch = 40f;
        private const float FieldOfView = 28f;
        private const float CameraDistance = 27f;
        private const float CardHeight = 1.8f;
        private const int ProbeHalfWidth = 14;
        private const int ProbeHalfHeight = 22;
        private const int SilhouetteWidth = 256;
        private const int SilhouetteHeight = 512;
        private const float BurnRadius = 3.6f;
        private const float BurnBand = 1.1f;
        private const float BurnHdr = 3f;
        private static readonly UnitKind[] ShotKinds = { UnitKind.Templar, UnitKind.Commander, UnitKind.Faminto, UnitKind.Aldeao, UnitKind.Enferrujado, UnitKind.Aldea, UnitKind.Bigorna, UnitKind.Chaplain };
        private static readonly Vector3 SetCenter = new Vector3(0f, 0f, WorldLayout.WallZ(0) - 2f);
        private static readonly Vector3 FillOnFeet = SetCenter + new Vector3(-1.5f, 0f, -4.5f);
        private static readonly Vector3 FillOffFeet = SetCenter + new Vector3(1.5f, 0f, -4.5f);
        private static readonly Vector3 CookieLitPoint = new Vector3(0f, 0f, -4f);
        private static readonly Vector3 CookieTakenPoint = new Vector3(0f, 0f, 20f);

        private static int _failures;

        public static void Run()
        {
            _failures = 0;
            if (!RenderSceneSetup.CanReplaceOpenScenes())
            {
                RenderSetupLog.Warn("verify skipped: the open scenes have unsaved changes");
                return;
            }

            DemoSetup.Run();
            DemoSetup.Run();
            var changes = RenderSetupLog.Changes;
            Report(changes == 0, "second DemoSetup.Run made " + changes + " changes");
            CheckPipeline();
            CheckMaterials();
            CheckScene();
            Shoot(ShotsFolder());
            RenderSetupLog.Info("verify finished with " + _failures + " failures");
            if (_failures > 0)
            {
                throw new InvalidOperationException("RenderVerify: " + _failures + " checks failed");
            }
        }

        public static void ShootOnly()
        {
            _failures = 0;
            if (!RenderSceneSetup.CanReplaceOpenScenes())
            {
                RenderSetupLog.Warn("shots skipped: the open scenes have unsaved changes");
                return;
            }

            CheckPipeline();
            CheckMaterials();
            Shoot(ShotsFolder());
            RenderSetupLog.Info("shots finished with " + _failures + " failures");
            if (_failures > 0)
            {
                throw new InvalidOperationException("RenderVerify: " + _failures + " checks failed");
            }
        }

        private static string ShotsFolder()
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == ShotsFolderArgument)
                {
                    return args[i + 1];
                }
            }

            var project = Directory.GetParent(Application.dataPath);
            var label = "render-shots-" + project.Name;
            for (var folder = project; folder != null; folder = folder.Parent)
            {
                if (folder.Name == "Artifacts")
                {
                    return Path.Combine(folder.FullName, "td-runs", label);
                }

                var artifacts = Path.Combine(folder.FullName, "Artifacts");
                if (Directory.Exists(artifacts))
                {
                    return Path.Combine(artifacts, "td-runs", label);
                }
            }

            return Path.Combine(project.FullName, "Logs", label);
        }

        private static void CheckPipeline()
        {
            var pipelines = RenderPipelineSetup.FindPipelines();
            Report(pipelines.Count > 0, "found " + pipelines.Count + " URP pipeline assets");
            for (var p = 0; p < pipelines.Count; p++)
            {
                var pipeline = pipelines[p];
                var list = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
                var names = "";
                for (var i = 0; i < list.arraySize; i++)
                {
                    var entry = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    names += (i > 0 ? ", " : "") + i + "=" + (entry != null ? entry.name + " (" + entry.GetType().Name + ")" : "null");
                }

                RenderSetupLog.Info(pipeline.name + " renderers: " + names);
                var first = list.arraySize > 0 ? list.GetArrayElementAtIndex(0).objectReferenceValue : null;
                var second = list.arraySize > 1 ? list.GetArrayElementAtIndex(1).objectReferenceValue : null;
                Report(first != null && first.GetType().Name == "Renderer2DData", pipeline.name + " index 0 is the 2D renderer");
                Report(second is UniversalRendererData && AssetDatabase.GetAssetPath(second) == RenderPipelineSetup.RendererPath, pipeline.name + " index 1 is TechDemoRenderer");
                Report(pipeline.supportsHDR && pipeline.supportsCameraDepthTexture && pipeline.msaaSampleCount == 1, pipeline.name + " HDR on, depth texture on, MSAA off");
                Report(pipeline.supportsMainLightShadows && pipeline.mainLightShadowmapResolution == 4096 && pipeline.shadowCascadeCount == 4 && Mathf.Approximately(pipeline.shadowDistance, 70f) && pipeline.supportsSoftShadows, pipeline.name + " main light shadows 4096, 4 cascades, 70 m, soft");
                Report(pipeline.supportsAdditionalLightShadows && pipeline.additionalLightsShadowmapResolution == 4096 && pipeline.maxAdditionalLightsCount == 8, pipeline.name + " additional light shadows 4096, 8 lights per object");
                Report(pipeline.supportsLightCookies && pipeline.useRenderingLayers, pipeline.name + " light cookies and rendering layers on");
            }

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RenderPipelineSetup.RendererPath);
            Report(renderer != null && renderer.renderingMode == RenderingMode.ForwardPlus, "TechDemoRenderer uses Forward+");
            var hasAo = false;
            if (renderer != null)
            {
                for (var i = 0; i < renderer.rendererFeatures.Count; i++)
                {
                    var feature = renderer.rendererFeatures[i];
                    hasAo |= feature is ScreenSpaceAmbientOcclusion && feature.isActive;
                }
            }

            Report(hasAo, "TechDemoRenderer has an active SSAO feature");
            Report((RenderingLayerMask.GetDefinedRenderingLayersCombinedMaskValue() & LightingPalette.CardRenderingLayerMask) == LightingPalette.CardRenderingLayerMask, "rendering layer " + LightingPalette.CardRenderingLayer + " is defined for the card fill light");
        }

        private static void CheckMaterials()
        {
            CheckMaterial(DemoPaths.CardMaterial, true, true, true);
            CheckMaterial(DemoPaths.StoneMaterial, false, false, false);
            CheckMaterial(DemoPaths.CobbleMaterial, false, false, false);
            CheckMaterial(DemoPaths.WoodMaterial, false, false, false);
            CheckMaterial(DemoPaths.IronMaterial, false, false, false);
            CheckMaterial(DemoPaths.DirtMaterial, false, false, false);
            CheckMaterial(DemoPaths.BannerMaterial, true, true, false);
            CheckMaterial(LightingPalette.DecalMaterial, true, false, false, false);

            var decal = Resources.Load<Material>(LightingPalette.DecalMaterial);
            Report(decal != null && Mathf.Approximately(decal.GetFloat("_Cutoff"), TechDemoTextureImport.DecalCutoff) && Mathf.Approximately(decal.GetFloat("_Smoothness"), RenderMaterialSetup.DecalSmoothness), "Decal cutoff " + TechDemoTextureImport.DecalCutoff + ", smoothness " + RenderMaterialSetup.DecalSmoothness);

            var shaft = Resources.Load<Material>(LightingPalette.ShaftMaterial);
            Report(shaft != null && shaft.shader != null && shaft.shader.name == RenderMaterialSetup.ParticleShaderName && shaft.IsKeywordEnabled("_SOFTPARTICLES_ON") && shaft.renderQueue >= (int)RenderQueue.Transparent, "LightShaft is an additive soft particle material, keywords [" + (shaft != null ? string.Join(" ", shaft.shaderKeywords) : "none") + "]");

            var card = Resources.Load<Material>(DemoPaths.CardMaterial);
            if (card != null)
            {
                var copy = new Material(card);
                BaseShaderGUI.SetMaterialKeywords(copy, UrpLitGUI.SetMaterialKeywords);
                Report(copy.IsKeywordEnabled("_EMISSION"), "Card keeps _EMISSION after the inspector's keyword validation");
                UnityEngine.Object.DestroyImmediate(copy);
            }

            CheckDecalTexture(DemoPaths.DecalCorpses);
            CheckDecalTexture(DemoPaths.DecalDeadTemplar);
            CheckDecalTexture(DemoPaths.DecalBones);
        }

        private static void CheckDecalTexture(string resourcePath)
        {
            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                Report(false, resourcePath + " exists");
                return;
            }

            var path = AssetDatabase.GetAssetPath(texture);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var ok = importer != null && importer.alphaIsTransparency && importer.mipMapsPreserveCoverage && importer.wrapMode == TextureWrapMode.Clamp && importer.maxTextureSize == TechDemoTextureImport.DecalMaxSize;
            Report(ok, resourcePath + " imports as a clamped decal with coverage-preserving mips, " + texture.width + "x" + texture.height + ", " + texture.format);
        }

        private static void CheckMaterial(string resourcePath, bool clip, bool twoSided, bool emission, bool casts = true)
        {
            var material = Resources.Load<Material>(resourcePath);
            if (material == null)
            {
                Report(false, resourcePath + " exists");
                return;
            }

            var castsNow = material.GetShaderPassEnabled(RenderMaterialSetup.ShadowCasterPass);
            var ok = material.shader != null && material.shader.name == RenderMaterialSetup.LitShaderName;
            ok &= material.IsKeywordEnabled("_ALPHATEST_ON") == clip;
            ok &= Mathf.Approximately(material.GetFloat("_Cull"), twoSided ? 0f : 2f);
            ok &= material.IsKeywordEnabled("_EMISSION") == emission;
            ok &= material.IsKeywordEnabled("_NORMALMAP") == (material.GetTexture("_BumpMap") != null);
            ok &= material.renderQueue == (clip ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry);
            ok &= !material.IsKeywordEnabled("_RECEIVE_SHADOWS_OFF");
            ok &= castsNow == casts;
            Report(ok, resourcePath + " shader " + (material.shader != null ? material.shader.name : "null") + ", queue " + material.renderQueue + ", cull " + material.GetFloat("_Cull") + ", casts " + castsNow + ", keywords [" + string.Join(" ", material.shaderKeywords) + "], base map " + Name(material.GetTexture("_BaseMap")) + ", normal " + Name(material.GetTexture("_BumpMap")));
        }

        private static void CheckScene()
        {
            var scenes = EditorBuildSettings.scenes;
            Report(scenes.Length > 0 && scenes[0].path == RenderSceneSetup.ScenePath && scenes[0].enabled, "build list starts with " + RenderSceneSetup.ScenePath);
            var sampleEnabled = false;
            for (var i = 1; i < scenes.Length; i++)
            {
                sampleEnabled |= scenes[i].path == RenderSceneSetup.SampleScenePath && scenes[i].enabled;
            }

            Report(sampleEnabled, RenderSceneSetup.SampleScenePath + " stays enabled after it");
            var scene = EditorSceneManager.OpenScene(RenderSceneSetup.ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            Report(roots.Length == 1 && roots[0].name == "TechDemo" && roots[0].GetComponent<TechDemoBootstrap>() != null && roots[0].GetComponents<Component>().Length == 2, "scene holds only TechDemo with TechDemoBootstrap");
            Report(RenderSettings.skybox == null && RenderSettings.fog && RenderSettings.fogMode == LightingPalette.Fog && RenderSettings.ambientMode == AmbientMode.Trilight, "scene: no skybox, fog " + RenderSettings.fogMode + ", trilight ambient");
            var hasSettings = Lightmapping.TryGetLightingSettings(out var lighting);
            Report(hasSettings && lighting != null && !lighting.bakedGI && !lighting.realtimeGI, "scene: baked and realtime GI off");
        }

        private static void Shoot(string folder)
        {
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = CreateCamera();
            var lighting = new GameObject("Lighting").AddComponent<DemoLighting>();
            lighting.Build(new DemoContext());
            lighting.SetFocusDistance(CameraDistance);
            BuildSet();

            lighting.Settle();
            var lift = Vector3.up * (CardHeight * 0.5f);
            var cardProbes = new[] { FillOnFeet + lift, FillOffFeet + lift };
            var cardLuma = new double[cardProbes.Length];
            var gloom = Capture(camera, folder, "light-gloom", 0.05, cardProbes, cardLuma);
            Report(cardLuma[0] > cardLuma[1] * 1.15, "card fill: a card on the Cards rendering layer (" + Format(cardLuma[0]) + ") reads brighter than one off it (" + Format(cardLuma[1]) + ")");

            lighting.SetNight(1f);
            lighting.Settle();
            var nightCardLuma = new double[cardProbes.Length];
            Capture(camera, folder, "light-night-taken", 0.004, cardProbes, nightCardLuma);
            Report(nightCardLuma[0] > 0.05, "night over taken land: ground nearly black, a card on the Cards layer still reads (" + Format(nightCardLuma[0]) + ")");

            lighting.SetNight(0f);
            lighting.LightRegion(0);
            lighting.SetDaylight(1f / WorldLayout.RegionCount);
            lighting.Settle();
            Capture(camera, folder, "light-region0", 0.05, null, null);
            SaveCookie(folder, "light-cookie-sun-texture");
            var sunLit = CookieProbe(camera, folder, "light-cookie-sun-lit", CookieLitPoint, out var sunLitColor);
            var sunTaken = CookieProbe(camera, folder, "light-cookie-sun-taken", CookieTakenPoint, out var sunTakenColor);
            Report(Linear(sunLit) > Linear(sunTaken) * 2.0, "sun cookie: clean ground in region 0 (" + Format(sunLit) + ") against taken ground in region 1 (" + Format(sunTaken) + "), linear ratio " + Format(Linear(sunLit) / Math.Max(0.0001, Linear(sunTaken))) + ", no fog, no post");
            Report(Coolness(sunTakenColor) > Coolness(sunLitColor) * 1.05, "taken ground under the overcast reads colder (blue over red " + Format(Coolness(sunTakenColor)) + ") than sunlit ground (" + Format(Coolness(sunLitColor)) + ")");

            lighting.SetNight(1f);
            lighting.Settle();
            Capture(camera, folder, "light-night-region0", 0.02, null, null);
            var moonLit = CookieProbe(camera, folder, "light-cookie-moon-lit", CookieLitPoint, out _);
            var moonTaken = CookieProbe(camera, folder, "light-cookie-moon-taken", CookieTakenPoint, out _);
            Report(Linear(moonLit) > Linear(moonTaken) * 2.0, "moon cookie: clean ground in region 0 (" + Format(moonLit) + ") against taken ground in region 1 (" + Format(moonTaken) + "), linear ratio " + Format(Linear(moonLit) / Math.Max(0.0001, Linear(moonTaken))) + ", no fog, no post");

            lighting.SetNight(0f);
            for (var r = 1; r < WorldLayout.RegionCount; r++)
            {
                lighting.LightRegion(r);
            }

            lighting.SetDaylight(1f);
            lighting.Settle();
            var day = Capture(camera, folder, "light-day", 0.1, null, null);
            Report(day.Mean > gloom.Mean * 1.4, "light-day (" + Format(day.Mean) + ") is brighter than light-gloom (" + Format(gloom.Mean) + ")");

            lighting.Flash(new Color(1f, 0.85f, 0.55f), 3f, 1f);
            var flash = Capture(camera, folder, "light-flash", 0.1, null, null);
            Report(flash.Clipped < 0.02, "light-flash clips " + Format(flash.Clipped * 100.0) + "% of the frame to white");

            ShootBurn(camera, folder, lighting);
        }

        private static void ShootBurn(Camera camera, string folder, DemoLighting previous)
        {
            UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var lighting = new GameObject("Burn Lighting").AddComponent<DemoLighting>();
            lighting.Build(new DemoContext());
            lighting.SetFocusDistance(CameraDistance);
            lighting.Settle();
            var center = SetCenter + new Vector3(2.5f, 0f, 2f);
            BurnRing(center);
            var glow = new GameObject("Burn Glow").AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.8f, 0.48f);
            glow.intensity = 4f;
            glow.range = 10f;
            glow.shadows = LightShadows.None;
            glow.transform.position = center + Vector3.up * 1.2f;
            var probes = new[] { center + new Vector3(BurnRadius, 0.05f, 0f) };
            var luma = new double[1];
            var color = new Color[1];
            Capture(camera, folder, "light-burn-calm", -1.0, probes, luma, color);
            Color.RGBToHSV(color[0], out _, out var calmSaturation, out _);
            lighting.Flash(new Color(1f, 0.8f, 0.45f), 3f, 1f);
            var burn = Capture(camera, folder, "light-burn-flash", 0.02, probes, luma, color);
            Color.RGBToHSV(color[0], out _, out var burnSaturation, out _);
            Report(burn.Clipped < 0.01, "burn in gloom with an HDR " + Format(BurnHdr) + " gold ring and a full flash clips " + Format(burn.Clipped * 100.0) + "% of the frame to white");
            Report(burnSaturation > 0.3, "the gold ring keeps its color, saturation " + Format(calmSaturation) + " calm, " + Format(burnSaturation) + " at the flash peak");
        }

        private static void BurnRing(Vector3 center)
        {
            const int segments = 72;
            var vertices = new Vector3[segments * 2];
            var triangles = new int[segments * 6];
            for (var i = 0; i < segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i * 2] = direction * (BurnRadius - BurnBand * 0.5f);
                vertices[i * 2 + 1] = direction * (BurnRadius + BurnBand * 0.5f);
                var next = (i + 1) % segments;
                var t = i * 6;
                triangles[t] = i * 2;
                triangles[t + 1] = next * 2;
                triangles[t + 2] = i * 2 + 1;
                triangles[t + 3] = i * 2 + 1;
                triangles[t + 4] = next * 2;
                triangles[t + 5] = next * 2 + 1;
            }

            var mesh = new Mesh();
            mesh.name = "Burn Ring";
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var ring = new GameObject("Burn Ring");
            ring.transform.position = center + Vector3.up * 0.04f;
            ring.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            var gold = new Color(1f, 0.76f, 0.34f) * BurnHdr;
            gold.a = 1f;
            material.SetColor("_BaseColor", gold);
            material.SetFloat("_Cull", 0f);
            var renderer = ring.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void SaveCookie(string folder, string label)
        {
            var sun = GameObject.Find("Sun");
            var light = sun != null ? sun.GetComponent<Light>() : null;
            var cookie = light != null ? light.cookie as Texture2D : null;
            if (cookie == null)
            {
                Report(false, "the sun has a cookie texture");
                return;
            }

            var path = Path.Combine(folder, label + ".png");
            File.WriteAllBytes(path, cookie.EncodeToPNG());
            Report(cookie.format == TextureFormat.RGBA32, "sun cookie " + cookie.width + "x" + cookie.height + " " + cookie.format + " saved to " + path);
        }

        private static double Coolness(Color color)
        {
            return color.b / Math.Max(0.001, color.r);
        }

        private static double CookieProbe(Camera camera, string folder, string label, Vector3 point, out Color color)
        {
            var view = camera.transform;
            var position = view.position;
            var rotation = view.rotation;
            var fog = RenderSettings.fog;
            var volume = UnityEngine.Object.FindFirstObjectByType<Volume>();
            var shafts = UnityEngine.Object.FindFirstObjectByType<LightShafts>();
            var weight = volume != null ? volume.weight : 1f;
            Aim(camera, point);
            RenderSettings.fog = false;
            if (volume != null)
            {
                volume.weight = 0f;
            }

            if (shafts != null)
            {
                shafts.gameObject.SetActive(false);
            }

            var luma = new double[1];
            var colors = new Color[1];
            Capture(camera, folder, label, -1.0, new[] { point }, luma, colors);
            color = colors[0];
            view.SetPositionAndRotation(position, rotation);
            RenderSettings.fog = fog;
            if (volume != null)
            {
                volume.weight = weight;
            }

            if (shafts != null)
            {
                shafts.gameObject.SetActive(true);
            }

            return luma[0];
        }

        private static Camera CreateCamera()
        {
            var host = new GameObject("Camera");
            host.tag = "MainCamera";
            var camera = host.AddComponent<Camera>();
            camera.fieldOfView = FieldOfView;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 250f;
            Aim(camera, SetCenter + Vector3.up * 0.9f);
            var data = camera.GetUniversalAdditionalCameraData();
            data.SetRenderer(DemoPaths.Renderer3DIndex);
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.requiresDepthTexture = true;
            return camera;
        }

        private static void Aim(Camera camera, Vector3 focus)
        {
            var rotation = Quaternion.Euler(Pitch, 0f, 0f);
            camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * CameraDistance, rotation);
        }

        private static void BuildSet()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = SetCenter;
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            ground.GetComponent<Renderer>().sharedMaterial = Tiled(DemoPaths.DirtMaterial, 24f);

            Prop(PrimitiveType.Cube, DemoPaths.StoneMaterial, SetCenter + new Vector3(-6f, 1f, 4f), new Vector3(2.5f, 2f, 2.5f), 0f);
            Prop(PrimitiveType.Cube, DemoPaths.StoneMaterial, SetCenter + new Vector3(7f, 0.75f, 6f), new Vector3(3f, 1.5f, 1.2f), 20f);
            Prop(PrimitiveType.Cube, DemoPaths.WoodMaterial, SetCenter + new Vector3(3.5f, 0.5f, -3f), new Vector3(1f, 1f, 1f), 35f);
            Prop(PrimitiveType.Cube, DemoPaths.WoodMaterial, SetCenter + new Vector3(4.6f, 0.4f, -2.4f), new Vector3(0.8f, 0.8f, 0.8f), 10f);
            Prop(PrimitiveType.Cylinder, DemoPaths.IronMaterial, SetCenter + new Vector3(-3f, 1.5f, -1f), new Vector3(0.6f, 1.5f, 0.6f), 0f);
            var banner = Prop(PrimitiveType.Quad, DemoPaths.BannerMaterial, SetCenter + new Vector3(-1.5f, 2.2f, 4f), new Vector3(1.2f, 2.4f, 1f), 0f);
            banner.transform.rotation = Quaternion.identity;
            Decal(DemoPaths.DecalCorpses, SetCenter + new Vector3(-6.5f, 0.03f, -4f), 3.2f, 20f);
            Decal(DemoPaths.DecalBones, SetCenter + new Vector3(6f, 0.03f, 1.5f), 2.6f, -35f);
            Decal(DemoPaths.DecalDeadTemplar, SetCenter + new Vector3(-1f, 0.03f, 8.5f), 3f, 70f);

            var upQuad = UpQuad();
            var block = new MaterialPropertyBlock();
            var silhouette = Silhouette();
            for (var i = 0; i < ShotKinds.Length; i++)
            {
                Card(upQuad, block, silhouette, ShotKinds[i], SetCenter + new Vector3(-7f + i * 2f, 0f, -1.5f + (i % 2) * 6f), false, i == 6);
            }

            for (var i = 0; i < 3; i++)
            {
                Card(upQuad, block, silhouette, UnitKind.Faminto, SetCenter + new Vector3(-3f + i * 3f, 0f, -6f), false, false);
                Card(upQuad, block, silhouette, UnitKind.CaoDeFerro, SetCenter + new Vector3(-4f + i * 4f, 0f, 11f), false, false);
            }

            Card(upQuad, block, silhouette, UnitKind.Templar, FillOnFeet, false, false);
            Card(upQuad, block, silhouette, UnitKind.Templar, FillOffFeet, false, false, 1u);

            var fire = new GameObject("Fire").AddComponent<Light>();
            fire.type = LightType.Point;
            fire.color = new Color(1f, 0.55f, 0.2f);
            fire.intensity = 6f;
            fire.range = 9f;
            fire.shadows = LightShadows.Soft;
            fire.transform.position = SetCenter + new Vector3(0f, 1.2f, 2.5f);
        }

        private static void Decal(string texturePath, Vector3 position, float size, float yaw)
        {
            var template = Resources.Load<Material>(LightingPalette.DecalMaterial);
            var texture = Resources.Load<Texture2D>(texturePath);
            if (template == null || texture == null)
            {
                return;
            }

            var decal = GameObject.CreatePrimitive(PrimitiveType.Quad);
            decal.name = "Decal " + texture.name;
            UnityEngine.Object.DestroyImmediate(decal.GetComponent<Collider>());
            decal.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, yaw, 0f));
            decal.transform.localScale = new Vector3(size, size, 1f);
            var material = new Material(template);
            material.SetTexture("_BaseMap", texture);
            var renderer = decal.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void Card(Mesh upQuad, MaterialPropertyBlock block, Texture2D silhouette, UnitKind kind, Vector3 feet, bool upNormals, bool glow, uint layers = LightingPalette.CardRenderingLayerMask)
        {
            var texture = Resources.Load<Texture2D>(DemoPaths.CharacterTexture(kind));
            if (texture == null)
            {
                texture = silhouette;
            }

            var height = CardHeight;
            var width = height * texture.width / texture.height;
            var card = GameObject.CreatePrimitive(PrimitiveType.Quad);
            card.name = kind + (upNormals ? " up normals" : " facing normals");
            if (upNormals)
            {
                card.GetComponent<MeshFilter>().sharedMesh = upQuad;
            }

            card.transform.SetPositionAndRotation(feet + new Vector3(0f, height * 0.5f, 0f), Quaternion.identity);
            card.transform.localScale = new Vector3(width, height, 1f);
            var renderer = card.GetComponent<Renderer>();
            renderer.renderingLayerMask = layers;
            var material = Resources.Load<Material>(DemoPaths.CardMaterial);
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            block.Clear();
            block.SetTexture("_BaseMap", texture);
            block.SetColor("_BaseColor", Color.white);
            block.SetColor("_EmissionColor", glow ? new Color(1.2f, 0.45f, 0.12f) : Color.black);
            renderer.SetPropertyBlock(block);
        }

        private static Mesh UpQuad()
        {
            var mesh = new Mesh();
            mesh.name = "UpQuad";
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.tangents = new[] { new Vector4(1f, 0f, 0f, 1f), new Vector4(1f, 0f, 0f, 1f), new Vector4(1f, 0f, 0f, 1f), new Vector4(1f, 0f, 0f, 1f) };
            mesh.triangles = new[] { 0, 3, 1, 3, 0, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material Tiled(string resourcePath, float tiling)
        {
            var template = Resources.Load<Material>(resourcePath);
            var material = template != null ? new Material(template) : new Material(Shader.Find(RenderMaterialSetup.LitShaderName));
            material.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            return material;
        }

        private static GameObject Prop(PrimitiveType type, string materialPath, Vector3 position, Vector3 scale, float yaw)
        {
            var prop = GameObject.CreatePrimitive(type);
            prop.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            prop.transform.localScale = scale;
            var material = Resources.Load<Material>(materialPath);
            if (material != null)
            {
                prop.GetComponent<Renderer>().sharedMaterial = material;
            }

            return prop;
        }

        private static Texture2D Silhouette()
        {
            var width = SilhouetteWidth;
            var height = SilhouetteHeight;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var u = (x + 0.5f) / width - 0.5f;
                    var v = (y + 0.5f) / height;
                    var head = new Vector2(u, (v - 0.86f) * 2f).magnitude < 0.11f;
                    var body = v > 0.12f && v < 0.78f && Mathf.Abs(u) < 0.16f + (0.78f - v) * 0.22f;
                    var legs = v <= 0.12f && Mathf.Abs(Mathf.Abs(u) - 0.09f) < 0.06f;
                    var inside = head || body || legs;
                    var cross = body && v > 0.42f && v < 0.7f && (Mathf.Abs(u) < 0.03f || Mathf.Abs(v - 0.6f) < 0.025f);
                    var color = cross ? new Color32(150, 20, 18, 255) : new Color32(205, 200, 188, 255);
                    color.a = inside ? (byte)255 : (byte)0;
                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true);
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private static RenderShotStats Capture(Camera camera, string folder, string label, double minMean, Vector3[] probes, double[] probeLuma, Color[] probeColor = null)
        {
            var target = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.antiAliasing = 1;
            camera.targetTexture = target;
            camera.Render();
            camera.Render();
            var viewports = new Vector3[probes != null ? probes.Length : 0];
            for (var i = 0; i < viewports.Length; i++)
            {
                viewports[i] = camera.WorldToViewportPoint(probes[i]);
            }

            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            var path = Path.Combine(folder, label + ".png");
            File.WriteAllBytes(path, image.EncodeToPNG());
            var stats = Analyse(image, label, path, minMean);
            if (probes != null && probeLuma != null)
            {
                var pixels = image.GetPixels32();
                for (var i = 0; i < probes.Length && i < probeLuma.Length; i++)
                {
                    probeLuma[i] = Probe(pixels, viewports[i]);
                    if (probeColor != null && i < probeColor.Length)
                    {
                        probeColor[i] = ProbeColor(pixels, viewports[i]);
                    }
                }
            }

            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            return stats;
        }

        private static double Probe(Color32[] pixels, Vector3 viewport)
        {
            var cx = Mathf.RoundToInt(viewport.x * ShotWidth);
            var cy = Mathf.RoundToInt(viewport.y * ShotHeight);
            double total = 0;
            var count = 0;
            for (var y = Mathf.Max(0, cy - ProbeHalfHeight); y <= Mathf.Min(ShotHeight - 1, cy + ProbeHalfHeight); y++)
            {
                for (var x = Mathf.Max(0, cx - ProbeHalfWidth); x <= Mathf.Min(ShotWidth - 1, cx + ProbeHalfWidth); x++)
                {
                    var c = pixels[y * ShotWidth + x];
                    total += (0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b) / 255.0;
                    count++;
                }
            }

            return count > 0 ? total / count : 0.0;
        }

        private static Color ProbeColor(Color32[] pixels, Vector3 viewport)
        {
            var cx = Mathf.RoundToInt(viewport.x * ShotWidth);
            var cy = Mathf.RoundToInt(viewport.y * ShotHeight);
            double r = 0;
            double g = 0;
            double b = 0;
            var count = 0;
            for (var y = Mathf.Max(0, cy - ProbeHalfHeight); y <= Mathf.Min(ShotHeight - 1, cy + ProbeHalfHeight); y++)
            {
                for (var x = Mathf.Max(0, cx - ProbeHalfWidth); x <= Mathf.Min(ShotWidth - 1, cx + ProbeHalfWidth); x++)
                {
                    var c = pixels[y * ShotWidth + x];
                    r += c.r;
                    g += c.g;
                    b += c.b;
                    count++;
                }
            }

            if (count == 0)
            {
                return Color.black;
            }

            var scale = 1.0 / (255.0 * count);
            return new Color((float)(r * scale), (float)(g * scale), (float)(b * scale), 1f);
        }

        private static RenderShotStats Analyse(Texture2D image, string label, string path, double minMean)
        {
            var pixels = image.GetPixels32();
            double total = 0;
            double top = 0;
            double bottom = 0;
            var purple = 0;
            var clipped = 0;
            var third = pixels.Length / 3;
            for (var i = 0; i < pixels.Length; i++)
            {
                var c = pixels[i];
                var luma = (0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b) / 255.0;
                total += luma;
                if (i < third)
                {
                    bottom += luma;
                }
                else if (i >= pixels.Length - third)
                {
                    top += luma;
                }

                if (c.r > 245 && c.g > 245 && c.b > 235)
                {
                    clipped++;
                }

                Color.RGBToHSV(c, out var hue, out var saturation, out var value);
                if (hue > 0.72f && hue < 0.9f && saturation > 0.2f && value > 0.08f)
                {
                    purple++;
                }
            }

            var stats = new RenderShotStats(total / pixels.Length, bottom / third, top / third, (double)clipped / pixels.Length);
            var purpleShare = (double)purple / pixels.Length;
            RenderSetupLog.Info(label + ": " + path + " mean luma " + Format(stats.Mean) + ", bottom third " + Format(stats.Bottom) + ", top third " + Format(stats.Top) + ", clipped " + Format(stats.Clipped * 100.0) + "%, purple pixels " + Format(purpleShare * 100.0) + "%");
            if (minMean < 0.0)
            {
                return stats;
            }

            Report(purpleShare < 0.001, label + " has no purple");
            if (minMean > 0.0)
            {
                Report(stats.Mean > minMean, label + " mean luma above " + Format(minMean));
            }

            return stats;
        }

        private static double Linear(double srgb)
        {
            return srgb <= 0.04045 ? srgb / 12.92 : Math.Pow((srgb + 0.055) / 1.055, 2.4);
        }

        private static string Format(double value)
        {
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static string Name(Texture texture)
        {
            return texture != null ? texture.name : "none";
        }

        private static void Report(bool ok, string message)
        {
            if (ok)
            {
                RenderSetupLog.Info("PASS " + message);
                return;
            }

            _failures++;
            RenderSetupLog.Warn("FAIL " + message);
        }
    }
}
