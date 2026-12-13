using NUnit.Framework;
using PatrickGamedev.Core.Rendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PatrickGamedev.Core.Tests
{
    public class OccluderFadeTests
    {
        private static readonly OccluderFadeCone Cone = new OccluderFadeCone(2.6f, 0.2f, 0.55f, 0.7f);

        private Vector4 _focus;
        private Vector4 _shape;

        [SetUp]
        public void KeepTheGlobals()
        {
            _focus = Shader.GetGlobalVector(OccluderFade.FocusId);
            _shape = Shader.GetGlobalVector(OccluderFade.ShapeId);
        }

        [TearDown]
        public void RestoreTheGlobals()
        {
            Shader.SetGlobalVector(OccluderFade.FocusId, _focus);
            Shader.SetGlobalVector(OccluderFade.ShapeId, _shape);
        }

        [Test]
        public void Feed_Target_SetsTheFocusAndShapeGlobals()
        {
            OccluderFade.Feed(new Vector3(1f, 2f, 3f), Cone);
            Assert.AreEqual(Cone.Focus(new Vector3(1f, 2f, 3f)), Shader.GetGlobalVector(OccluderFade.FocusId));
            Assert.AreEqual(Cone.Shape, Shader.GetGlobalVector(OccluderFade.ShapeId));
            Assert.IsTrue(OccluderFade.IsOn);
        }

        [Test]
        public void Clear_AfterFeed_TurnsTheFadeOff()
        {
            OccluderFade.Feed(Vector3.one, Cone);
            OccluderFade.Clear();
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector(OccluderFade.ShapeId));
            Assert.IsFalse(OccluderFade.IsOn);
        }

        [Test]
        public void Feed_NonFiniteTarget_TurnsTheFadeOff()
        {
            OccluderFade.Feed(Vector3.one, Cone);
            OccluderFade.Feed(new Vector3(float.NaN, 0f, 0f), Cone);
            Assert.IsFalse(OccluderFade.IsOn);
            OccluderFade.Feed(Vector3.one, Cone);
            OccluderFade.Feed(new Vector3(0f, float.PositiveInfinity, 0f), Cone);
            Assert.IsFalse(OccluderFade.IsOn);
        }

        [Test]
        public void Shader_InThePackage_KeepsItsOwnPassesUnderUrp()
        {
            var shader = Shader.Find(OccluderFade.ShaderName);
            Assert.IsNotNull(shader, OccluderFade.ShaderName + " not found");
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), OccluderFade.ShaderName + " has compile errors");
            if (GraphicsSettings.currentRenderPipeline == null)
            {
                Assert.Ignore("the fade shader needs the Universal Render Pipeline");
            }
            Assert.IsTrue(OccluderFade.IsReady(shader), OccluderFade.ShaderName + " lost its SubShader and runs its fallback");
            var material = new Material(shader);
            try
            {
                Assert.GreaterOrEqual(material.FindPass("ForwardLit"), 0, "no ForwardLit pass");
                Assert.GreaterOrEqual(material.FindPass("ShadowCaster"), 0, "no ShadowCaster pass");
                Assert.GreaterOrEqual(material.FindPass("DepthOnly"), 0, "no DepthOnly pass");
                Assert.GreaterOrEqual(material.FindPass("DepthNormals"), 0, "no DepthNormals pass");
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void Shader_LitAndNormalPasses_UseForwardOnlyTagsSoDeferredDrawsThem()
        {
            var shader = Shader.Find(OccluderFade.ShaderName);
            Assert.IsNotNull(shader, OccluderFade.ShaderName + " not found");
            if (GraphicsSettings.currentRenderPipeline == null)
            {
                Assert.Ignore("the fade shader needs the Universal Render Pipeline");
            }
            var material = new Material(shader);
            try
            {
                var lightMode = new ShaderTagId("LightMode");
                Assert.AreEqual(OccluderFade.ForwardLightMode, shader.FindPassTagValue(material.FindPass("ForwardLit"), lightMode).name, "a UniversalForward pass draws nothing under the Deferred path");
                Assert.AreEqual(OccluderFade.DepthNormalsLightMode, shader.FindPassTagValue(material.FindPass("DepthNormals"), lightMode).name, "a forward-only material needs DepthNormalsOnly under the Deferred path");
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void IsReady_UrpFallbackShader_IsFalse()
        {
            var fallback = Shader.Find("Hidden/Universal Render Pipeline/FallbackError");
            if (fallback == null)
            {
                Assert.Ignore("needs the Universal Render Pipeline package");
            }
            Assert.IsFalse(OccluderFade.IsReady(fallback));
        }

        [Test]
        public void IsReady_BeforeThePipelineSetsItsShaderTag_IsTrue()
        {
            var shader = Shader.Find(OccluderFade.ShaderName);
            Assert.IsNotNull(shader, OccluderFade.ShaderName + " not found");
            if (GraphicsSettings.currentRenderPipeline == null)
            {
                Assert.Ignore("the fade shader needs the Universal Render Pipeline");
            }
            var tag = Shader.globalRenderPipeline;
            try
            {
                Shader.globalRenderPipeline = string.Empty;
                Assert.IsTrue(OccluderFade.IsReady(shader), "a scene built before the first frame would fade nothing");
            }
            finally
            {
                Shader.globalRenderPipeline = tag;
            }
        }

        [Test]
        public void IsReady_UrpLitWithAUniversalForwardPass_IsTrue()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null || GraphicsSettings.currentRenderPipeline == null)
            {
                Assert.Ignore("needs the Universal Render Pipeline");
            }
            Assert.IsTrue(OccluderFade.IsReady(lit));
        }

        [Test]
        public void IsReady_NoShader_IsFalse()
        {
            Assert.IsFalse(OccluderFade.IsReady(null));
        }
    }
}
