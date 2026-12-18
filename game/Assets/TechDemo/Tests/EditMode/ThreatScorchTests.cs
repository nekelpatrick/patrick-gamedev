using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TechDemo.Tests
{
    public class ThreatScorchTests
    {
        private const string MaterialPath = "Assets/TechDemo/Resources/" + DemoPaths.ThreatScorchMaterial + ".mat";
        private const string RendererPath = "Assets/TechDemo/Settings/TechDemoRenderer.asset";

        [Test]
        public void DrawOrder_Scorch_AfterGroundAndGrassBeforeUnitsInsideTheOpaques()
        {
            Assert.Greater(DrawOrder.Scorch, DrawOrder.AlphaTest, "grass and ground decals would draw over the scorch");
            Assert.Greater(DrawOrder.Units, DrawOrder.Scorch, "units would be painted by the scorch");
            Assert.LessOrEqual(DrawOrder.Units, DrawOrder.LastOpaque, "units left the opaque pass");
            Assert.AreEqual(DrawOrder.Units, DrawOrder.UnitQueue(2000));
            Assert.AreEqual(DrawOrder.Units, DrawOrder.UnitQueue(2450));
            Assert.AreEqual(3000, DrawOrder.UnitQueue(3000), "a transparent unit part moved into the opaques");
        }

        [Test]
        public void ScorchMaterial_Queue_SitsBetweenGrassAndUnits()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Assert.IsNotNull(material, MaterialPath);
            Assert.AreEqual(DrawOrder.Scorch, material.renderQueue);
        }

        [Test]
        public void ScorchMaterial_HeightFade_EndsInsideTheVolume()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Assert.IsNotNull(material, MaterialPath);
            var height = material.GetVector("_Height");
            Assert.Less(height.x, height.y, "the fade has no width");
            Assert.LessOrEqual(height.y, ThreatMarks.Above, "the fade runs past the top of the volume");
            Assert.LessOrEqual(height.z, ThreatMarks.Below, "the volume misses ground below its origin");
            Assert.GreaterOrEqual(height.x, 0.7f, "a flesh mound top would fade out");
        }

        [Test]
        public void ScorchVolume_EveryFace_WindsOutward()
        {
            var mesh = ThreatMarks.Box("Test Box", -1f, -ThreatMarks.Below, ThreatMarks.Above);
            try
            {
                var vertices = mesh.vertices;
                var triangles = mesh.triangles;
                Assert.AreEqual(36, triangles.Length);
                var center = mesh.bounds.center;
                for (var t = 0; t < triangles.Length; t += 3)
                {
                    var a = vertices[triangles[t]];
                    var b = vertices[triangles[t + 1]];
                    var c = vertices[triangles[t + 2]];
                    var normal = Vector3.Cross(b - a, c - a);
                    var mid = (a + b + c) / 3f;
                    Assert.Greater(Vector3.Dot(normal, mid - center), 0f, "triangle " + t / 3 + " winds inward, so the volume draws twice");
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void Renderer_ScorchReadsDepthInTheOpaques_DepthNormalsPrepassRuns()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(RendererPath);
            Assert.IsNotNull(renderer, RendererPath);
            var data = new SerializedObject(renderer);
            var forced = data.FindProperty("m_CopyDepthMode").intValue == 2;
            var features = data.FindProperty("m_RendererFeatures");
            var prepass = false;
            for (var i = 0; i < features.arraySize; i++)
            {
                var feature = features.GetArrayElementAtIndex(i).objectReferenceValue;
                if (feature == null || feature.GetType().Name != "ScreenSpaceAmbientOcclusion")
                {
                    continue;
                }
                var settings = new SerializedObject(feature);
                prepass |= settings.FindProperty("m_Active").boolValue && settings.FindProperty("m_Settings.Source").intValue == 1;
            }
            Assert.IsTrue(forced || prepass, "no depth prepass, so the scorch would read an empty depth texture in the opaque pass");
        }
    }
}
