using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TechDemo.Editor
{
    public static class RenderSceneSetup
    {
        public const string ScenePath = "Assets/TechDemo/TechDemo.unity";
        public const string LightingPath = RenderPipelineSetup.SettingsFolder + "/TechDemoLighting.lighting";
        public const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string RootName = "TechDemo";

        public static void Run()
        {
            var lighting = EnsureLightingSettings();
            if (CanReplaceOpenScenes())
            {
                EnsureScene(lighting);
            }
            else
            {
                RenderSetupLog.Warn("scene step skipped: the open scenes have unsaved changes");
            }

            EnsureBuildList();
        }

        public static bool CanReplaceOpenScenes()
        {
            return Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        private static LightingSettings EnsureLightingSettings()
        {
            RenderSetupLog.EnsureFolder(RenderPipelineSetup.SettingsFolder);
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingPath);
            if (settings == null)
            {
                settings = new LightingSettings();
                settings.name = "TechDemoLighting";
                settings.bakedGI = false;
                settings.realtimeGI = false;
                AssetDatabase.CreateAsset(settings, LightingPath);
                AssetDatabase.SaveAssets();
                settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingPath);
                if (settings == null || string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(LightingPath)))
                {
                    throw new System.InvalidOperationException("RenderSceneSetup: could not save " + LightingPath);
                }

                RenderSetupLog.Change("created " + LightingPath + " with baked and realtime GI off");
                return settings;
            }

            if (settings.bakedGI || settings.realtimeGI)
            {
                settings.bakedGI = false;
                settings.realtimeGI = false;
                EditorUtility.SetDirty(settings);
                RenderSetupLog.Change(LightingPath + ": baked and realtime GI turned off");
            }

            return settings;
        }

        private static void EnsureScene(LightingSettings lighting)
        {
            var exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
            var scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var changed = !exists;
            if (!exists)
            {
                RenderSetupLog.Change("new scene for " + ScenePath);
            }

            if (!HasOnlyBootstrap(scene))
            {
                var roots = scene.GetRootGameObjects();
                for (var i = 0; i < roots.Length; i++)
                {
                    Object.DestroyImmediate(roots[i]);
                }

                var root = new GameObject(RootName);
                root.AddComponent<TechDemoBootstrap>();
                changed = true;
                RenderSetupLog.Change("scene root set to one GameObject " + RootName + " with TechDemoBootstrap");
            }

            changed |= NormalizeBootstrap(scene.GetRootGameObjects()[0]);
            changed |= ApplySceneLighting(lighting);
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                {
                    throw new System.InvalidOperationException("RenderSceneSetup: could not save " + ScenePath);
                }

                RenderSetupLog.Change("saved " + ScenePath);
            }
            else
            {
                RenderSetupLog.Info(ScenePath + " unchanged");
            }
        }

        private static bool HasOnlyBootstrap(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1)
            {
                return false;
            }

            var root = roots[0];
            return root.name == RootName
                && root.transform.childCount == 0
                && root.GetComponents<Component>().Length == 2
                && root.GetComponent<TechDemoBootstrap>() != null;
        }

        public static bool NormalizeBootstrap(GameObject root)
        {
            var changed = false;
            if (!root.activeSelf)
            {
                root.SetActive(true);
                changed = true;
                RenderSetupLog.Change(RootName + " set active");
            }

            var bootstrap = root.GetComponent<TechDemoBootstrap>();
            if (bootstrap != null && !bootstrap.enabled)
            {
                bootstrap.enabled = true;
                changed = true;
                RenderSetupLog.Change("TechDemoBootstrap enabled");
            }

            var transform = root.transform;
            if (transform.localPosition != Vector3.zero || transform.localRotation != Quaternion.identity || transform.localScale != Vector3.one)
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                transform.localScale = Vector3.one;
                changed = true;
                RenderSetupLog.Change(RootName + " transform reset");
            }

            return changed;
        }

        private static bool ApplySceneLighting(LightingSettings lighting)
        {
            var changed = false;
            if (!Lightmapping.TryGetLightingSettings(out var current) || current != lighting)
            {
                Lightmapping.lightingSettings = lighting;
                changed = true;
                RenderSetupLog.Change("scene lighting settings set to " + LightingPath);
            }

            changed |= Same(RenderSettings.skybox == null, true, "skybox none", () => RenderSettings.skybox = null);
            changed |= Same(RenderSettings.sun == null, true, "sun none", () => RenderSettings.sun = null);
            changed |= Same(RenderSettings.ambientMode == AmbientMode.Trilight, true, "ambient trilight", () => RenderSettings.ambientMode = AmbientMode.Trilight);
            changed |= Same(RenderSettings.ambientSkyColor == LightingPalette.GloomSky, true, "ambient sky", () => RenderSettings.ambientSkyColor = LightingPalette.GloomSky);
            changed |= Same(RenderSettings.ambientEquatorColor == LightingPalette.GloomEquator, true, "ambient equator", () => RenderSettings.ambientEquatorColor = LightingPalette.GloomEquator);
            changed |= Same(RenderSettings.ambientGroundColor == LightingPalette.GloomGround, true, "ambient ground", () => RenderSettings.ambientGroundColor = LightingPalette.GloomGround);
            changed |= Same(RenderSettings.fog, true, "fog on", () => RenderSettings.fog = true);
            changed |= Same(RenderSettings.fogMode == LightingPalette.Fog, true, "fog mode " + LightingPalette.Fog, () => RenderSettings.fogMode = LightingPalette.Fog);
            changed |= Same(RenderSettings.fogColor == LightingPalette.GloomFog, true, "fog color", () => RenderSettings.fogColor = LightingPalette.GloomFog);
            var start = LightingPalette.DefaultFocusDistance * LightingPalette.GloomFogStart;
            var end = LightingPalette.DefaultFocusDistance * LightingPalette.GloomFogEnd;
            changed |= Same(Mathf.Approximately(RenderSettings.fogStartDistance, start), true, "fog start", () => RenderSettings.fogStartDistance = start);
            changed |= Same(Mathf.Approximately(RenderSettings.fogEndDistance, end), true, "fog end", () => RenderSettings.fogEndDistance = end);
            return changed;
        }

        private static bool Same(bool actual, bool expected, string label, System.Action fix)
        {
            if (actual == expected)
            {
                return false;
            }

            fix();
            RenderSetupLog.Change("scene render settings: " + label);
            return true;
        }

        private static void EnsureBuildList()
        {
            var current = EditorBuildSettings.scenes;
            var wanted = new List<EditorBuildSettingsScene>();
            wanted.Add(new EditorBuildSettingsScene(ScenePath, true));
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SampleScenePath) != null)
            {
                wanted.Add(new EditorBuildSettingsScene(SampleScenePath, true));
            }
            else
            {
                RenderSetupLog.Warn(SampleScenePath + " not found, left out of the build list");
            }

            for (var i = 0; i < current.Length; i++)
            {
                if (current[i].path != ScenePath && current[i].path != SampleScenePath)
                {
                    wanted.Add(current[i]);
                }
            }

            var same = current.Length == wanted.Count;
            for (var i = 0; same && i < wanted.Count; i++)
            {
                same = current[i].path == wanted[i].path && current[i].enabled == wanted[i].enabled && current[i].guid.ToString() == AssetDatabase.AssetPathToGUID(wanted[i].path);
            }

            if (same)
            {
                RenderSetupLog.Info("build list unchanged, " + ScenePath + " first");
                return;
            }

            EditorBuildSettings.scenes = wanted.ToArray();
            RenderSetupLog.Change("build list: " + ScenePath + " first, then " + (wanted.Count - 1) + " more");
        }
    }
}
