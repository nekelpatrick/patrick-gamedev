using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TechDemo.Editor
{
    public static class DemoSetup
    {
        private const string ResourcesRoot = "Assets/TechDemo/Resources/TechDemo";

        public static void Run()
        {
            RenderSetupLog.Reset();
            RenderSetupLog.Info("start");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var failures = new List<string>();

            var renderer = RenderPipelineSetup.EnsureRenderer();
            var pipelines = RenderPipelineSetup.FindPipelines();
            for (var i = 0; i < pipelines.Count; i++)
            {
                RenderPipelineSetup.EnsureRendererListed(pipelines[i], renderer);
                RenderPipelineSetup.ConfigurePipeline(pipelines[i]);
            }

            RenderPipelineSetup.EnsureCardRenderingLayer();
            AssetDatabase.SaveAssets();
            FixTextureImports();
            RenderMaterialSetup.Run();
            AssetDatabase.SaveAssets();
            Guard("RustGroundAssets.Ensure", RustGroundAssets.Ensure, failures);
            Guard("BlightAssets.Ensure", BlightAssets.Ensure, failures);
            Guard("BlightAssets.EnsurePropFade", BlightAssets.EnsurePropFade, failures);
            Guard("RootAssets.Ensure", RootAssets.Ensure, failures);
            Guard("VfxAssets.Ensure", VfxAssets.Ensure, failures);
            Guard("CardOutlineAssets.Ensure", EnsureOutline, failures);
            Guard("ThreatScorchAssets.Ensure", EnsureScorch, failures);
            AssetDatabase.SaveAssets();
            RenderSceneSetup.Run();
            AssetDatabase.SaveAssets();

            RenderSetupLog.Info("done, " + RenderSetupLog.Changes + " changes, " + RenderSetupLog.Warnings + " warnings");
            if (failures.Count > 0)
            {
                throw new InvalidOperationException("DemoSetup: failed steps: " + string.Join(", ", failures));
            }
        }

        public static void FixTextureImports()
        {
            if (!AssetDatabase.IsValidFolder(ResourcesRoot))
            {
                RenderSetupLog.Info(ResourcesRoot + " not found, no textures to check");
                return;
            }

            var guids = AssetDatabase.FindAssets("t:Texture", new[] { ResourcesRoot });
            var checkedCount = 0;
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || !TechDemoTextureImport.Handles(path))
                {
                    continue;
                }

                checkedCount++;
                if (TechDemoTextureImport.Apply(importer, path))
                {
                    importer.SaveAndReimport();
                    RenderSetupLog.Change("reimported " + path + " with TechDemo import settings");
                }
            }

            RenderSetupLog.Info("checked import settings of " + checkedCount + " textures");
        }

        private static void EnsureOutline()
        {
            if (!CardOutlineAssets.Ensure())
            {
                throw new InvalidOperationException("CardOutlineAssets.Ensure could not make the outline material");
            }
        }

        private static void EnsureScorch()
        {
            if (!ThreatScorchAssets.Ensure())
            {
                throw new InvalidOperationException("ThreatScorchAssets.Ensure could not make the scorch material");
            }
        }

        private static void Guard(string label, Action step, List<string> failures)
        {
            try
            {
                step();
                RenderSetupLog.Info(label + " ok");
            }
            catch (Exception exception)
            {
                failures.Add(label);
                Debug.LogException(exception);
                RenderSetupLog.Warn(label + " threw " + exception.GetType().Name + ": " + exception.Message);
            }
        }
    }
}
