using System.Collections.Generic;
using NUnit.Framework;
using PatrickGamedev.Core.Rendering;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class OccluderFadeSwapTests
    {
        private const string SourceShader = "Universal Render Pipeline/Unlit";
        private const string FadeShader = "Universal Render Pipeline/Simple Lit";
        private const string FallbackShader = "Hidden/Universal Render Pipeline/FallbackError";
        private const string OtherShader = "Hidden/InternalErrorShader";
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const int Opaque = 2000;

        private readonly List<Object> _created = new List<Object>();
        private OccluderFadeSwap _swap;

        [SetUp]
        public void MakeTheSwap()
        {
            _swap = new OccluderFadeSwap(Shader.Find(FadeShader), SourceShader);
            if (!_swap.Usable)
            {
                Assert.Ignore("needs the Universal Render Pipeline");
            }
        }

        [TearDown]
        public void DestroyTheObjects()
        {
            _swap.Release();
            for (var i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();
        }

        [Test]
        public void FadeOf_OpaqueSourceMaterial_ReturnsACopyOnTheFadeShader()
        {
            var source = Make(SourceShader, Opaque);
            source.SetColor("_BaseColor", Color.red);
            var faded = _swap.FadeOf(source);
            Assert.AreNotSame(source, faded);
            Assert.AreEqual(FadeShader, faded.shader.name);
            Assert.AreEqual(Color.red, faded.GetColor("_BaseColor"));
            Assert.AreEqual(source.name + OccluderFadeSwap.NameSuffix, faded.name);
            Assert.AreEqual(SourceShader, source.shader.name, "the source material changed shader");
            Assert.AreEqual(1, _swap.Count);
        }

        [Test]
        public void FadeOf_SameMaterialTwice_ReturnsTheSameCopy()
        {
            var source = Make(SourceShader, Opaque);
            Assert.AreSame(_swap.FadeOf(source), _swap.FadeOf(source));
            Assert.AreEqual(1, _swap.Count);
        }

        [Test]
        public void FadeOf_ACopyItMade_ReturnsTheCopy()
        {
            var faded = _swap.FadeOf(Make(SourceShader, Opaque));
            Assert.AreSame(faded, _swap.FadeOf(faded));
            Assert.AreEqual(1, _swap.Count);
        }

        [Test]
        public void FadeOf_MaterialOnAnotherShader_ReturnsItUnchanged()
        {
            var other = Make(OtherShader, Opaque);
            Assert.AreSame(other, _swap.FadeOf(other));
            Assert.AreEqual(0, _swap.Count);
        }

        [Test]
        public void FadeOf_TransparentQueue_ReturnsItUnchanged()
        {
            var transparent = Make(SourceShader, 2501);
            Assert.AreSame(transparent, _swap.FadeOf(transparent));
            Assert.AreEqual(0, _swap.Count);
        }

        [Test]
        public void FadeOf_CutoutQueue_ReturnsACopy()
        {
            var cutout = Make(SourceShader, 2450);
            Assert.AreEqual(FadeShader, _swap.FadeOf(cutout).shader.name);
        }

        [Test]
        public void FadeOf_OpaqueLitMaterial_CopyClipsNothing()
        {
            var swap = UrpSwap();
            try
            {
                var source = MakeLit(false);
                var faded = swap.FadeOf(source);
                Assert.AreEqual(OccluderFade.ShaderName, faded.shader.name);
                Assert.AreEqual(0f, faded.GetFloat("_Cutoff"));
                Assert.AreEqual(0.5f, source.GetFloat("_Cutoff"), "the source material lost its cutoff");
            }
            finally
            {
                swap.Release();
            }
        }

        [Test]
        public void FadeOf_CutoutLitMaterial_CopyKeepsTheCutoff()
        {
            var swap = UrpSwap();
            try
            {
                var faded = swap.FadeOf(MakeLit(true));
                Assert.AreEqual(OccluderFade.ShaderName, faded.shader.name);
                Assert.AreEqual(0.5f, faded.GetFloat("_Cutoff"));
            }
            finally
            {
                swap.Release();
            }
        }

        [Test]
        public void FadeOf_Null_ReturnsNull()
        {
            Assert.IsNull(_swap.FadeOf(null));
        }

        [Test]
        public void FadeOf_NoFadeShader_ReturnsTheMaterialUnchanged()
        {
            var swap = new OccluderFadeSwap(null, SourceShader);
            var source = Make(SourceShader, Opaque);
            Assert.IsFalse(swap.Usable);
            Assert.AreSame(source, swap.FadeOf(source));
            Assert.AreEqual(0, swap.Count);
        }

        [Test]
        public void FadeOf_ShaderRunningItsFallback_ReturnsTheMaterialUnchanged()
        {
            var swap = new OccluderFadeSwap(Find(FallbackShader), SourceShader);
            var source = Make(SourceShader, Opaque);
            Assert.IsFalse(swap.Usable);
            Assert.AreSame(source, swap.FadeOf(source));
            Assert.AreEqual(0, swap.Count);
        }

        [Test]
        public void FadeOf_NoSourceName_FadesAnyOpaqueMaterial()
        {
            var swap = new OccluderFadeSwap(Find(FadeShader), null);
            try
            {
                var other = Make(OtherShader, Opaque);
                Assert.AreEqual(FadeShader, swap.FadeOf(other).shader.name);
                Assert.AreEqual(1, swap.Count);
            }
            finally
            {
                swap.Release();
            }
        }

        [Test]
        public void Swap_RendererWithMixedMaterials_SwapsOnlyTheSourceOnes()
        {
            var source = Make(SourceShader, Opaque);
            var other = Make(OtherShader, Opaque);
            var renderer = MakeRenderer(source, other, source);
            Assert.AreEqual(2, _swap.Swap(renderer));
            var materials = renderer.sharedMaterials;
            Assert.AreEqual(FadeShader, materials[0].shader.name);
            Assert.AreEqual(other, materials[1]);
            Assert.AreEqual(materials[0], materials[2]);
            Assert.AreEqual(1, _swap.Count);
        }

        [Test]
        public void Swap_SameRendererTwice_SwapsNothingTheSecondTime()
        {
            var renderer = MakeRenderer(Make(SourceShader, Opaque));
            Assert.AreEqual(1, _swap.Swap(renderer));
            Assert.AreEqual(0, _swap.Swap(renderer));
            Assert.AreEqual(1, _swap.Count);
        }

        [Test]
        public void Swap_RenderersSharingAMaterial_ShareOneCopy()
        {
            var source = Make(SourceShader, Opaque);
            var a = MakeRenderer(source);
            var b = MakeRenderer(source);
            Assert.AreEqual(2, _swap.Swap(new List<Renderer> { a, b, null }));
            Assert.AreEqual(a.sharedMaterial, b.sharedMaterial);
            Assert.AreEqual(1, _swap.Count);
        }

        [Test]
        public void Swap_NullRenderer_SwapsNothing()
        {
            Assert.AreEqual(0, _swap.Swap((Renderer)null));
            Assert.AreEqual(0, _swap.Swap((IReadOnlyList<Renderer>)null));
        }

        [Test]
        public void Release_AfterSwap_DestroysTheCopiesAndKeepsTheSources()
        {
            var source = Make(SourceShader, Opaque);
            var faded = _swap.FadeOf(source);
            _swap.Release();
            Assert.IsTrue(faded == null, "the fade copy outlived Release");
            Assert.IsTrue(source != null, "Release destroyed the source material");
            Assert.AreEqual(0, _swap.Count);
            Assert.AreNotSame(source, _swap.FadeOf(source), "the swap cannot make copies again after Release");
        }

        private Material Make(string shaderName, int queue)
        {
            var material = new Material(Find(shaderName));
            material.name = "Swatch " + _created.Count;
            material.renderQueue = queue;
            _created.Add(material);
            return material;
        }

        private Material MakeLit(bool cutout)
        {
            var material = new Material(Shader.Find(LitShader));
            material.name = "Lit Swatch " + _created.Count;
            material.SetFloat("_Cutoff", 0.5f);
            if (cutout)
            {
                material.EnableKeyword(OccluderFadeSwap.AlphaTestKeyword);
                material.renderQueue = 2450;
            }
            _created.Add(material);
            return material;
        }

        private static OccluderFadeSwap UrpSwap()
        {
            var lit = Shader.Find(LitShader);
            var fade = Shader.Find(OccluderFade.ShaderName);
            if (lit == null || !OccluderFade.IsReady(fade))
            {
                Assert.Ignore("needs the Universal Render Pipeline");
            }
            return new OccluderFadeSwap(fade, LitShader);
        }

        private MeshRenderer MakeRenderer(params Material[] materials)
        {
            var host = new GameObject("Fade Swap Renderer", typeof(MeshRenderer));
            _created.Add(host);
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return renderer;
        }

        private static Shader Find(string name)
        {
            var shader = Shader.Find(name);
            Assert.IsNotNull(shader, name + " not found");
            return shader;
        }
    }
}
