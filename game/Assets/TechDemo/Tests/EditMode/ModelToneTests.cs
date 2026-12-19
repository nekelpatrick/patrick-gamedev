using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class ModelToneTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _made.Count; i++)
            {
                if (_made[i] != null)
                {
                    Object.DestroyImmediate(_made[i]);
                }
            }
            _made.Clear();
        }

        [Test]
        public void ModelTone_HordeTone_ClonesWithADarkerBaseColor()
        {
            var source = Lit(new Color(0.8f, 0.6f, 0.5f, 1f));
            var tone = new ModelTone(new Color(0.5f, 0.6f, 0.7f, 1f), _made);
            var toned = tone.Apply(source);
            Assert.AreNotSame(source, toned);
            var color = toned.GetColor("_BaseColor");
            Assert.AreEqual(0.4f, color.r, 1e-4f);
            Assert.AreEqual(0.36f, color.g, 1e-4f);
            Assert.AreEqual(0.35f, color.b, 1e-4f);
            Assert.AreEqual(0.8f, source.GetColor("_BaseColor").r, 1e-4f);
        }

        [Test]
        public void ModelTone_SameSourceTwice_ReusesOneClone()
        {
            var source = Lit(Color.white);
            var owned = new List<Object>();
            var tone = new ModelTone(new Color(0.7f, 0.7f, 0.7f, 1f), owned);
            var first = tone.Apply(source);
            var second = tone.Apply(source);
            _made.AddRange(owned);
            Assert.AreSame(first, second);
            Assert.AreEqual(1, tone.Count);
            Assert.AreEqual(1, owned.Count);
        }

        [Test]
        public void ModelTone_WhiteTone_KeepsTheSharedMaterial()
        {
            var source = Lit(Color.white);
            var tone = new ModelTone(Color.white, _made);
            Assert.AreSame(source, tone.Apply(source));
            Assert.AreEqual(0, tone.Count);
        }

        [Test]
        public void ModelTone_UnitQueue_MovesOpaqueModelsAfterTheScorch()
        {
            var source = Lit(Color.white);
            var tone = new ModelTone(Color.white, _made, DrawOrder.Units);
            var late = tone.Apply(source);
            Assert.AreNotSame(source, late);
            Assert.AreEqual(DrawOrder.Units, late.renderQueue);
            Assert.AreEqual(2000, source.renderQueue, "the shared model material changed");
            Assert.AreEqual(1f, late.GetColor("_BaseColor").r, 1e-4f, "a white tone tinted the clone");
        }

        [Test]
        public void ModelTone_UnitQueue_LeavesTransparentPartsAlone()
        {
            var source = Lit(Color.white);
            source.renderQueue = 3000;
            var tone = new ModelTone(Color.white, _made, DrawOrder.Units);
            Assert.AreSame(source, tone.Apply(source));
        }

        [Test]
        public void ModelTone_Paint_SwapsEveryRendererSlotToItsClone()
        {
            var source = Lit(Color.white);
            var host = new GameObject("Tone Test");
            _made.Add(host);
            var renderer = host.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { source, source };
            var tone = new ModelTone(new Color(0.6f, 0.62f, 0.62f, 1f), _made);
            tone.Paint(new Renderer[] { renderer });
            var shared = renderer.sharedMaterials;
            Assert.AreNotSame(source, shared[0]);
            Assert.AreSame(shared[0], shared[1]);
            Assert.AreEqual(0.6f, shared[0].GetColor("_BaseColor").r, 1e-4f);
        }

        [Test]
        public void TeamTone_Defaults_HordeDarkerAndColderThanOrderAndNeverPurple()
        {
            var host = new GameObject("Tone Cards");
            _made.Add(host);
            var cards = host.AddComponent<CardSystem>();
            var order = cards.TeamTone(false);
            var horde = cards.TeamTone(true);
            Assert.Less(Luma(horde), Luma(order) * 0.8f);
            Assert.Greater(horde.b / horde.r, order.b / order.r);
            Assert.GreaterOrEqual(order.r, order.g);
            Assert.GreaterOrEqual(order.g, order.b);
            Assert.GreaterOrEqual(horde.g, horde.r);
            Assert.GreaterOrEqual(horde.g, horde.b);
        }

        [Test]
        public void BodyLift_DarkHordeKinds_RaiseTheirAlbedoToMidDark()
        {
            var host = new GameObject("Lift Cards");
            _made.Add(host);
            var horde = host.AddComponent<CardSystem>().TeamTone(true);
            var lifted = horde.g * CardKindTraits.BodyLift(UnitKind.Enferrujado);
            Assert.That(28f * lifted, Is.InRange(35f, 45f));
            Assert.AreEqual(1f, CardKindTraits.BodyLift(UnitKind.Faminto), 1e-5f);
            Assert.AreEqual(1f, CardKindTraits.BodyLift(UnitKind.Templar), 1e-5f);
        }

        [Test]
        public void EmberEyes_HordeKinds_OnlyTheDarkTaken()
        {
            Assert.IsTrue(CardKindTraits.EmberEyes(UnitKind.Enferrujado));
            Assert.IsTrue(CardKindTraits.EmberEyes(UnitKind.Fundidor));
            Assert.IsTrue(CardKindTraits.EmberEyes(UnitKind.Bigorna));
            Assert.IsTrue(CardKindTraits.EmberEyes(UnitKind.CaoDeFerro));
            Assert.IsFalse(CardKindTraits.EmberEyes(UnitKind.Faminto));
            Assert.IsFalse(CardKindTraits.EmberEyes(UnitKind.Commander));
            Assert.IsFalse(CardKindTraits.EmberEyes(UnitKind.Templar));
        }

        [Test]
        public void BodyTint_DarkHordeKinds_PullTheRustOutOfTheSkin()
        {
            var tint = CardKindTraits.BodyTint(UnitKind.Enferrujado);
            Assert.Less(tint.r, tint.g);
            Assert.Less(tint.g, tint.b);
            Assert.Less(tint.b - tint.r, 0.15f, "the cooled skin turns blue or purple");
            Assert.AreEqual(Color.white, CardKindTraits.BodyTint(UnitKind.Templar));
        }

        [Test]
        public void Traits_FamintoTint_StaysAshNotWarm()
        {
            var traits = CardKindTraits.For(UnitKind.Faminto);
            Assert.LessOrEqual(traits.TintA.r - traits.TintA.b, 0.02f);
            Assert.LessOrEqual(traits.TintB.r - traits.TintB.b, 0.12f);
            Assert.LessOrEqual(traits.TintB.r, 1f);
        }

        private Material Lit(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.IsNotNull(shader);
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            _made.Add(material);
            return material;
        }

        private static float Luma(Color color)
        {
            return color.r * 0.2126f + color.g * 0.7152f + color.b * 0.0722f;
        }
    }
}
