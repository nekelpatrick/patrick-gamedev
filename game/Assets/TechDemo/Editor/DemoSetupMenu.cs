using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TechDemo.Editor
{
    public static class DemoSetupMenu
    {
        private const string SetupItem = "Tools/Tech Demo/Setup";
        private const string OpenItem = "Tools/Tech Demo/Open Scene";
        private const string QualitySettingsPath = "ProjectSettings/QualitySettings.asset";
        private const string PreferredQuality = "Ultra";

        [MenuItem(SetupItem)]
        public static void Setup()
        {
            DemoSetup.Run();
            UseBuildQualityInEditor();
            AssetDatabase.SaveAssets();
            RenderSetupLog.Info("menu setup done, " + RenderSetupLog.Changes + " changes, " + RenderSetupLog.Warnings + " warnings");
        }

        [MenuItem(SetupItem, true)]
        private static bool CanSetup()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem(OpenItem)]
        public static void OpenScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(RenderSceneSetup.ScenePath) == null)
            {
                RenderSetupLog.Warn(RenderSceneSetup.ScenePath + " does not exist yet, run " + SetupItem + " first");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(RenderSceneSetup.ScenePath, OpenSceneMode.Single);
            }
        }

        [MenuItem(OpenItem, true)]
        private static bool CanOpenScene()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        public static void UseBuildQualityInEditor()
        {
            var names = QualitySettings.names;
            var index = Array.IndexOf(names, PreferredQuality);
            if (index < 0)
            {
                index = names.Length - 1;
            }

            var assets = AssetDatabase.LoadAllAssetsAtPath(QualitySettingsPath);
            if (assets.Length > 0 && assets[0] != null)
            {
                var writer = new RenderFieldWriter(assets[0], "QualitySettings");
                writer.Int("m_CurrentQuality", index);
                writer.Apply();
            }

            if (QualitySettings.GetQualityLevel() != index)
            {
                QualitySettings.SetQualityLevel(index, true);
            }
        }
    }
}
