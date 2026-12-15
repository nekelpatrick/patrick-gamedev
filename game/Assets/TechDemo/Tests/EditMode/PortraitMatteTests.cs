using NUnit.Framework;
using TechDemo.Editor;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class PortraitMatteTests
    {
        [Test]
        public void Matte_SamePixelOnBothBackgrounds_StaysOpaqueAndKeepsItsColour()
        {
            var pixel = new Color32(120, 64, 30, 255);
            var matte = PortraitMatte.Combine(pixel, pixel);
            Assert.AreEqual(255, (int)matte.a);
            Assert.AreEqual(120, matte.r, 1);
            Assert.AreEqual(64, matte.g, 1);
            Assert.AreEqual(30, matte.b, 1);
        }

        [Test]
        public void Matte_BareBackground_TurnsFullyClear()
        {
            var matte = PortraitMatte.Combine(new Color32(0, 0, 0, 255), new Color32(255, 255, 255, 255));
            Assert.AreEqual(0, (int)matte.a);
        }

        [Test]
        public void Matte_HalfCoveredEdge_KeepsHalfTheCoverAndTheFigureColour()
        {
            var half = Mathf.GammaToLinearSpace(0.5f);
            var onBlack = (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(0.5f * half) * 255f);
            var onWhite = (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(0.5f * half + 0.5f) * 255f);
            var matte = PortraitMatte.Combine(new Color32(onBlack, onBlack, onBlack, 255), new Color32(onWhite, onWhite, onWhite, 255));
            Assert.AreEqual(128, matte.a, 2);
            Assert.AreEqual(128, matte.r, 3);
        }
    }
}
