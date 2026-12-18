using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class HitTonesTests
    {
        private static float Chroma(Color color)
        {
            return Mathf.Max(color.r, Mathf.Max(color.g, color.b)) - Mathf.Min(color.r, Mathf.Min(color.g, color.b));
        }

        [Test]
        public void HitTones_Night_EveryLitToneIsBoneWhite()
        {
            var night = HitTones.For(true);
            var lit = new[] { night.FlashHot, night.FlashCool, night.SparkHot, night.SparkMiddle, night.MoteHot, night.EmberHot, night.DeathFlashHot, night.DeathFlashCool, night.DeathLight };
            for (var i = 0; i < lit.Length; i++)
            {
                Assert.Less(Chroma(lit[i]), 0.12f, "night tone " + i + " still carries colour: " + lit[i]);
                Assert.Greater(lit[i].grayscale, 0.6f, "night tone " + i + " is not a bright bone: " + lit[i]);
            }
        }

        [Test]
        public void HitTones_Day_DeathFlashStaysWarm()
        {
            var day = HitTones.For(false);
            Assert.Greater(day.DeathFlashHot.r - day.DeathFlashHot.b, 0.2f, "the day flash lost its warmth");
            Assert.Greater(day.DeathLight.r - day.DeathLight.b, 0.2f, "the day kill light lost its warmth");
        }

        [Test]
        public void HitTones_Day_SparksBurnOrangeNotPaleGold()
        {
            var day = HitTones.For(false);
            var sparks = new[] { day.SparkHot, day.SparkCool, day.SparkMiddle, day.MoteCool, day.MoteMiddle };
            for (var i = 0; i < sparks.Length; i++)
            {
                Assert.Less(sparks[i].b, 0.55f, "day spark tone " + i + " is pale: " + sparks[i]);
                Assert.Greater(sparks[i].r - sparks[i].b, 0.45f, "day spark tone " + i + " lost its heat: " + sparks[i]);
            }
        }

        [Test]
        public void HitTones_NightVariant_OnlyForTheHitAndTheKill()
        {
            Assert.IsTrue(HitTones.HasNightVariant(VfxKind.HitSpark));
            Assert.IsTrue(HitTones.HasNightVariant(VfxKind.DeathBurst));
            Assert.IsFalse(HitTones.HasNightVariant(VfxKind.CleanseRing), "the camp's gold light must stay gold");
            Assert.IsFalse(HitTones.HasNightVariant(VfxKind.Blood));
        }

        [Test]
        public void CardOutline_Marks_OnlyTheCommanderInBothShapes()
        {
            Assert.IsTrue(CardOutline.Marks(UnitKind.Commander));
            Assert.IsTrue(CardOutline.Marks(UnitKind.Wolf));
            Assert.IsFalse(CardOutline.Marks(UnitKind.Templar));
            Assert.IsFalse(CardOutline.Marks(UnitKind.Aldeao));
            Assert.IsFalse(CardOutline.Marks(UnitKind.Enferrujado));
        }

        [Test]
        public void CardOutline_SeenThrough_FillsAFaintDarkSilhouetteWithABoneEdge()
        {
            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Editor.CardOutlineAssets.MaterialAssetPath);
            Assert.IsNotNull(material, "the outline material is missing");
            var fill = material.GetColor("_SeenFill");
            var edge = material.GetColor("_SeenColor");
            Assert.That(fill.a, Is.InRange(0.25f, 0.45f), "the hidden body fill is not a faint silhouette");
            Assert.Greater(edge.a, fill.a + 0.3f, "the hidden edge does not read over its fill");
            Assert.Less(Chroma(edge), 0.18f, "the hidden edge is a coloured line, not bone: " + edge);
            Assert.Less(Chroma(fill), 0.18f, "the hidden fill is coloured: " + fill);
            Assert.Less(fill.grayscale, 0.12f, "the hidden fill is pale, so it outshines what hides him: " + fill);
            Assert.Greater(edge.grayscale, 0.7f, "the hidden edge is too dark to find the commander");
        }
    }
}
