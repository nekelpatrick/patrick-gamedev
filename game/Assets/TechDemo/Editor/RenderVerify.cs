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
        private const float CardHeight = 1.8f;
        private const int SilhouetteWidth = 256;
        private const int SilhouetteHeight = 512;
        private static readonly UnitKind[] ShotKinds = { UnitKind.Templar, UnitKind.Commander, UnitKind.Enferrujado, UnitKind.Bigorna };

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

            Shoot(ShotsFolder());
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
            for (var folder = project; folder != null; folder = folder.Parent)
            {
                if (folder.Name == "Artifacts")
                {
                    return Path.Combine(folder.FullName, "td-runs", "render-shots");
                }

                var artifacts = Path.Combine(folder.FullName, "Artifacts");
                if (Directory.Exists(artifacts))
                {
                    return Path.Combine(artifacts, "td-runs", "render-shots");
                }
            }

            return Path.Combine(project.FullName, "Logs", "render-shots");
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

            var card = Resources.Load<Material>(DemoPaths.CardMaterial);
            if (card != null)
            {
                var copy = new Material(card);
                BaseShaderGUI.SetMaterialKeywords(copy, UrpLitGUI.SetMaterialKeywords);
                Report(copy.IsKeywordEnabled("_EMISSION"), "Card keeps _EMISSION after the inspector's keyword validation");
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        private static void CheckMaterial(string resourcePath, bool clip, bool twoSided, bool emission)
        {
            var material = Resources.Load<Material>(resourcePath);
            if (material == null)
            {
                Report(false, resourcePath + " exists");
                return;
            }

            var ok = material.shader != null && material.shader.name == RenderMaterialSetup.LitShaderName;
            ok &= material.IsKeywordEnabled("_ALPHATEST_ON") == clip;
            ok &= Mathf.Approximately(material.GetFloat("_Cull"), twoSided ? 0f : 2f);
            ok &= material.IsKeywordEnabled("_EMISSION") == emission;
            ok &= material.IsKeywordEnabled("_NORMALMAP") == (material.GetTexture("_BumpMap") != null);
            ok &= material.renderQueue == (clip ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry);
            ok &= !material.IsKeywordEnabled("_RECEIVE_SHADOWS_OFF");
            ok &= material.GetShaderPassEnabled("ShadowCaster");
            Report(ok, resourcePath + " shader " + (material.shader != null ? material.shader.name : "null") + ", queue " + material.renderQueue + ", cull " + material.GetFloat("_Cull") + ", keywords [" + string.Join(" ", material.shaderKeywords) + "], base map " + Name(material.GetTexture("_BaseMap")) + ", normal " + Name(material.GetTexture("_BumpMap")));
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
            lighting.SetFocusDistance(34f);
            BuildSet();

            Capture(camera, lighting, 0f, folder, "render-dusk");
            Capture(camera, lighting, 0.5f, folder, "render-twilight");
            Capture(camera, lighting, 1f, folder, "render-night");
            lighting.Flash(new Color(1f, 0.85f, 0.55f), 2f, 1f);
            Capture(camera, lighting, 1f, folder, "render-flash");
        }

        private static Camera CreateCamera()
        {
            var host = new GameObject("Camera");
            host.tag = "MainCamera";
            var camera = host.AddComponent<Camera>();
            camera.fieldOfView = FieldOfView;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 200f;
            var rotation = Quaternion.Euler(Pitch, 0f, 0f);
            host.transform.SetPositionAndRotation(-(rotation * Vector3.forward) * 34f, rotation);
            var data = camera.GetUniversalAdditionalCameraData();
            data.SetRenderer(DemoPaths.Renderer3DIndex);
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            return camera;
        }

        private static void BuildSet()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            ground.GetComponent<Renderer>().sharedMaterial = Tiled(DemoPaths.CobbleMaterial, 20f);

            Prop(PrimitiveType.Cube, DemoPaths.StoneMaterial, new Vector3(-6f, 1f, 4f), new Vector3(2.5f, 2f, 2.5f), 0f);
            Prop(PrimitiveType.Cube, DemoPaths.StoneMaterial, new Vector3(7f, 0.75f, 6f), new Vector3(3f, 1.5f, 1.2f), 20f);
            Prop(PrimitiveType.Cube, DemoPaths.WoodMaterial, new Vector3(3.5f, 0.5f, -3f), new Vector3(1f, 1f, 1f), 35f);
            Prop(PrimitiveType.Cube, DemoPaths.WoodMaterial, new Vector3(4.6f, 0.4f, -2.4f), new Vector3(0.8f, 0.8f, 0.8f), 10f);
            Prop(PrimitiveType.Cylinder, DemoPaths.IronMaterial, new Vector3(-3f, 1.5f, -1f), new Vector3(0.6f, 1.5f, 0.6f), 0f);
            Prop(PrimitiveType.Cube, DemoPaths.DirtMaterial, new Vector3(0f, 0.05f, 9f), new Vector3(10f, 0.1f, 4f), 0f);
            var banner = Prop(PrimitiveType.Quad, DemoPaths.BannerMaterial, new Vector3(-1.5f, 2.2f, 4f), new Vector3(1.2f, 2.4f, 1f), 0f);
            banner.transform.rotation = Quaternion.identity;

            var upQuad = UpQuad();
            var block = new MaterialPropertyBlock();
            var silhouette = Silhouette();
            for (var i = 0; i < 8; i++)
            {
                Card(upQuad, block, silhouette, ShotKinds[i % ShotKinds.Length], new Vector3(-7f + i * 2f, 0f, 0f), i >= 4, i == 6);
            }

            for (var i = 0; i < 3; i++)
            {
                Card(upQuad, block, silhouette, UnitKind.Enferrujado, new Vector3(-3f + i * 3f, 0f, -7f), true, false);
                Card(upQuad, block, silhouette, UnitKind.CaoDeFerro, new Vector3(-4f + i * 4f, 0f, 9f), true, false);
            }

            var fire = new GameObject("Fire").AddComponent<Light>();
            fire.type = LightType.Point;
            fire.color = new Color(1f, 0.55f, 0.2f);
            fire.intensity = 6f;
            fire.range = 9f;
            fire.shadows = LightShadows.Soft;
            fire.transform.position = new Vector3(0f, 1.2f, -2.5f);
        }

        private static void Card(Mesh upQuad, MaterialPropertyBlock block, Texture2D silhouette, UnitKind kind, Vector3 feet, bool upNormals, bool glow)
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

        private static void Capture(Camera camera, DemoLighting lighting, float night, string folder, string label)
        {
            lighting.SetNight(night);
            var target = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.antiAliasing = 1;
            camera.targetTexture = target;
            camera.Render();
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            var path = Path.Combine(folder, label + ".png");
            File.WriteAllBytes(path, image.EncodeToPNG());
            Analyse(image, label, path);
            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }

        private static void Analyse(Texture2D image, string label, string path)
        {
            var pixels = image.GetPixels32();
            double total = 0;
            double top = 0;
            double bottom = 0;
            var purple = 0;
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

                Color.RGBToHSV(c, out var hue, out var saturation, out var value);
                if (hue > 0.72f && hue < 0.9f && saturation > 0.2f && value > 0.08f)
                {
                    purple++;
                }
            }

            var purpleShare = (double)purple / pixels.Length;
            var culture = CultureInfo.InvariantCulture;
            RenderSetupLog.Info(label + ": " + path + " mean luma " + (total / pixels.Length).ToString("F3", culture) + ", bottom third " + (bottom / third).ToString("F3", culture) + ", top third " + (top / third).ToString("F3", culture) + ", purple pixels " + (purpleShare * 100.0).ToString("F3", culture) + "%");
            Report(purpleShare < 0.001, label + " has no purple");
            Report(total / pixels.Length > 0.02, label + " is not black");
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
