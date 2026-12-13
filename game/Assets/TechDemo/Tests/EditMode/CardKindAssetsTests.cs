using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class CardKindAssetsTests
    {
        private readonly List<Object> _made = new List<Object>();
        private readonly List<Object> _owned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _owned)
            {
                Object.DestroyImmediate(item);
            }
            foreach (var item in _made)
            {
                Object.DestroyImmediate(item);
            }
            _owned.Clear();
            _made.Clear();
        }

        [Test]
        public void Framed_NewTint_BuildsItsClipMaterialsUpFront()
        {
            var assets = MakeAssets(out var baseMaterial);
            assets.WarmFrames(baseMaterial);
            Assert.AreEqual(3, assets.FramedCount, "the base material did not build its idle, walk and attack materials");
            var tint = assets.TintMaterial(new Color(0.5f, 0.6f, 0.7f));
            Assert.AreNotSame(baseMaterial, tint);
            Assert.AreEqual(6, assets.FramedCount, "a new tint did not build its idle, walk and attack materials at once");
        }

        [Test]
        public void Framed_WarmedPair_LooksUpWithoutBuilding()
        {
            var assets = MakeAssets(out var baseMaterial);
            assets.WarmFrames(baseMaterial);
            var tint = assets.TintMaterial(new Color(0.5f, 0.6f, 0.7f));
            var walk = assets.Framed(tint, assets.Walk);
            var attack = assets.Framed(baseMaterial, assets.Attack);
            Assert.AreEqual(6, assets.FramedCount, "a framed lookup built a material during play");
            Assert.AreSame(walk, assets.Framed(tint, assets.Walk));
            Assert.AreSame(attack, assets.Framed(baseMaterial, assets.Attack));
        }

        private CardKindAssets MakeAssets(out Material baseMaterial)
        {
            var atlas = new Texture2D(4, 4);
            _made.Add(atlas);
            baseMaterial = new Material(Shader.Find("Hidden/InternalErrorShader"));
            _made.Add(baseMaterial);
            var assets = new CardKindAssets(UnitKind.Templar, CardKindStyle.For(UnitKind.Templar), 2, _owned);
            assets.BaseMaterial = baseMaterial;
            assets.Idle = new CardClip(atlas, 4, 2, 2, 8f, 0);
            assets.Walk = new CardClip(atlas, 4, 2, 2, 8f, 0);
            assets.Attack = new CardClip(atlas, 4, 2, 2, 8f, 2);
            return assets;
        }
    }
}
