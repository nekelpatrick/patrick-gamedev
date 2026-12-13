using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TechDemo.Editor
{
    public static class RenderPipelineSetup
    {
        public const string SettingsFolder = "Assets/TechDemo/Settings";
        public const string RendererPath = SettingsFolder + "/TechDemoRenderer.asset";
        private const string FallbackPipelinePath = "Assets/Settings/UniversalRP.asset";
        private const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
        private const string AmbientOcclusionName = "ScreenSpaceAmbientOcclusion";
        private const string CardLayerName = "Cards";

        public static List<UniversalRenderPipelineAsset> FindPipelines()
        {
            var found = new List<UniversalRenderPipelineAsset>();
            AddPipeline(found, GraphicsSettings.defaultRenderPipeline, "GraphicsSettings.defaultRenderPipeline");
            for (var i = 0; i < QualitySettings.count; i++)
            {
                AddPipeline(found, QualitySettings.GetRenderPipelineAssetAt(i), "quality level " + QualitySettings.names[i]);
            }

            if (found.Count == 0)
            {
                AddPipeline(found, AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(FallbackPipelinePath), FallbackPipelinePath);
            }

            if (found.Count == 0)
            {
                throw new System.InvalidOperationException("RenderPipelineSetup: no UniversalRenderPipelineAsset found, so nothing would render the demo");
            }

            return found;
        }

        public static UniversalRendererData EnsureRenderer()
        {
            RenderSetupLog.EnsureFolder(SettingsFolder);
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
                AssetDatabase.CreateAsset(data, RendererPath);
                ResourceReloader.ReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath);
                RenderSetupLog.Change("created " + RendererPath);
            }

            if (data.postProcessData == null)
            {
                var postProcess = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
                if (postProcess == null)
                {
                    throw new System.InvalidOperationException("RenderPipelineSetup: the URP default PostProcessData is missing at " + PostProcessDataPath);
                }
                data.postProcessData = postProcess;
                EditorUtility.SetDirty(data);
                RenderSetupLog.Change("TechDemoRenderer.postProcessData set to the URP default");
            }

            var writer = new RenderFieldWriter(data, "TechDemoRenderer");
            writer.Int("m_RenderingMode", (int)RenderingMode.ForwardPlus);
            writer.Int("m_DepthPrimingMode", (int)DepthPrimingMode.Disabled);
            writer.Bool("m_ShadowTransparentReceive", true);
            writer.Apply();
            EnsureAmbientOcclusion(data);
            return data;
        }

        public static void EnsureRendererListed(UniversalRenderPipelineAsset pipeline, UniversalRendererData renderer)
        {
            var serialized = new SerializedObject(pipeline);
            var list = serialized.FindProperty("m_RendererDataList");
            if (list == null || !list.isArray)
            {
                RenderSetupLog.Warn(pipeline.name + ": m_RendererDataList not found");
                return;
            }

            var index = -1;
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == renderer)
                {
                    index = i;
                    break;
                }
            }

            var target = DemoPaths.Renderer3DIndex;
            if (index == target)
            {
                RenderSetupLog.Info(pipeline.name + ": TechDemoRenderer already at index " + target + " of " + list.arraySize);
                return;
            }

            if (index >= 0)
            {
                RenderSetupLog.Warn(pipeline.name + ": TechDemoRenderer is at index " + index + ", expected " + target + "; left unchanged");
                return;
            }

            if (list.arraySize > target && list.GetArrayElementAtIndex(target).objectReferenceValue == null)
            {
                list.GetArrayElementAtIndex(target).objectReferenceValue = renderer;
                index = target;
            }
            else
            {
                list.arraySize++;
                index = list.arraySize - 1;
                list.GetArrayElementAtIndex(index).objectReferenceValue = renderer;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            if (index == target)
            {
                RenderSetupLog.Change(pipeline.name + ": TechDemoRenderer added at index " + index);
            }
            else
            {
                RenderSetupLog.Warn(pipeline.name + ": TechDemoRenderer appended at index " + index + " because index " + target + " is taken");
            }
        }

        public static void ConfigurePipeline(UniversalRenderPipelineAsset pipeline)
        {
            var writer = new RenderFieldWriter(pipeline, pipeline.name);
            writer.Bool("m_SupportsHDR", true);
            writer.Int("m_HDRColorBufferPrecision", (int)HDRColorBufferPrecision._64Bits);
            writer.Bool("m_RequireDepthTexture", true);
            writer.Int("m_MSAA", (int)MsaaQuality.Disabled);
            writer.Int("m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel);
            writer.Bool("m_MainLightShadowsSupported", true);
            writer.Int("m_MainLightShadowmapResolution", 4096);
            writer.Int("m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerPixel);
            writer.Int("m_AdditionalLightsPerObjectLimit", 8);
            writer.Bool("m_AdditionalLightShadowsSupported", true);
            writer.Int("m_AdditionalLightsShadowmapResolution", 4096);
            writer.Int("m_AdditionalLightsShadowResolutionTierLow", 256);
            writer.Int("m_AdditionalLightsShadowResolutionTierMedium", 512);
            writer.Int("m_AdditionalLightsShadowResolutionTierHigh", 1024);
            writer.Float("m_ShadowDistance", 70f);
            writer.Int("m_ShadowCascadeCount", 4);
            writer.Float("m_Cascade2Split", 0.55f);
            writer.Pair("m_Cascade3Split", new Vector2(0.4f, 0.64f));
            writer.Triple("m_Cascade4Split", new Vector3(0.4f, 0.58f, 0.76f));
            writer.Float("m_CascadeBorder", 0.15f);
            writer.Bool("m_AnyShadowsSupported", true);
            writer.Bool("m_SoftShadowsSupported", true);
            writer.Int("m_SoftShadowQuality", (int)SoftShadowQuality.High);
            writer.Bool("m_SupportsLightCookies", true);
            writer.Bool("m_SupportsLightLayers", true);
            writer.Apply();
        }

        public static void EnsureCardRenderingLayer()
        {
            var index = LightingPalette.CardRenderingLayer;
            var current = RenderingLayerMask.RenderingLayerToName(index);
            if (current == CardLayerName)
            {
                RenderSetupLog.Info("rendering layer " + index + " is " + CardLayerName);
                return;
            }

            if (!string.IsNullOrEmpty(current))
            {
                throw new System.InvalidOperationException("rendering layer " + index + " is " + current + ", expected " + CardLayerName + "; the card fill light would reach those renderers");
            }

            if (RenderingLayerMask.GetRenderingLayerCount() <= index)
            {
                UnityEditor.Rendering.RenderPipelineEditorUtility.TryAddRenderingLayerName(CardLayerName);
            }
            else
            {
                UnityEditor.Rendering.RenderPipelineEditorUtility.TrySetRenderingLayerName(index, CardLayerName);
            }

            if (RenderingLayerMask.RenderingLayerToName(index) == CardLayerName)
            {
                RenderSetupLog.Change("rendering layer " + index + " named " + CardLayerName);
            }
            else
            {
                throw new System.InvalidOperationException("could not name rendering layer " + index + " " + CardLayerName + "; the card fill light would stay off");
            }
        }

        private static void AddPipeline(List<UniversalRenderPipelineAsset> found, RenderPipelineAsset candidate, string source)
        {
            var asset = candidate as UniversalRenderPipelineAsset;
            if (asset == null || found.Contains(asset))
            {
                return;
            }

            found.Add(asset);
            RenderSetupLog.Info("pipeline asset " + AssetDatabase.GetAssetPath(asset) + " from " + source);
        }

        private static void EnsureAmbientOcclusion(UniversalRendererData data)
        {
            ScreenSpaceAmbientOcclusion feature = null;
            var features = data.rendererFeatures;
            for (var i = 0; i < features.Count; i++)
            {
                if (features[i] is ScreenSpaceAmbientOcclusion existing)
                {
                    feature = existing;
                    break;
                }
            }

            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                feature.name = AmbientOcclusionName;
                feature.hideFlags |= HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(feature, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);
                var serialized = new SerializedObject(data);
                var list = serialized.FindProperty("m_RendererFeatures");
                var map = serialized.FindProperty("m_RendererFeatureMap");
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                RenderSetupLog.Change("TechDemoRenderer: added " + AmbientOcclusionName + " renderer feature");
            }

            var writer = new RenderFieldWriter(feature, "TechDemoRenderer.SSAO");
            writer.Bool("m_Active", true);
            writer.Int("m_Settings.AOMethod", 0);
            writer.Bool("m_Settings.Downsample", false);
            writer.Bool("m_Settings.AfterOpaque", false);
            writer.Int("m_Settings.Source", 1);
            writer.Int("m_Settings.NormalSamples", 1);
            writer.Float("m_Settings.Intensity", 1.6f);
            writer.Float("m_Settings.DirectLightingStrength", 0.3f);
            writer.Float("m_Settings.Radius", 0.4f);
            writer.Int("m_Settings.Samples", 1);
            writer.Int("m_Settings.BlurQuality", 0);
            writer.Float("m_Settings.Falloff", 400f);
            writer.Apply();
        }
    }
}
