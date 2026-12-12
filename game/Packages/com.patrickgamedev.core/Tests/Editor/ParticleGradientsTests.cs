using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class ParticleGradientsTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Fade_ZeroFadeIn_StartsOpaque()
        {
            var gradient = ParticleGradients.Fade(Color.red, 0f, 0.3f);
            var colors = gradient.colorKeys;
            Assert.AreEqual(2, colors.Length);
            AssertColorKey(colors[0], Color.red, 0f);
            AssertColorKey(colors[1], Color.red, 1f);
            var alpha = gradient.alphaKeys;
            Assert.AreEqual(4, alpha.Length);
            AssertAlphaKey(alpha[0], 1f, 0f);
            AssertAlphaKey(alpha[1], 1f, 0.001f);
            AssertAlphaKey(alpha[2], 1f, 0.3f);
            AssertAlphaKey(alpha[3], 0f, 1f);
            Assert.AreEqual(1f, gradient.Evaluate(0f).a, Tolerance);
        }

        [Test]
        public void Fade_PositiveFadeIn_RisesHoldsThenVanishes()
        {
            var gradient = ParticleGradients.Fade(Color.white, 0.2f, 0.75f);
            var alpha = gradient.alphaKeys;
            Assert.AreEqual(4, alpha.Length);
            AssertAlphaKey(alpha[0], 0f, 0f);
            AssertAlphaKey(alpha[1], 1f, 0.2f);
            AssertAlphaKey(alpha[2], 1f, 0.75f);
            AssertAlphaKey(alpha[3], 0f, 1f);
            Assert.AreEqual(1f, gradient.Evaluate(0.5f).a, Tolerance);
        }

        [Test]
        public void Fade_HoldBeforeFadeIn_HoldsJustAfterFadeIn()
        {
            var alpha = ParticleGradients.Fade(Color.white, 0.5f, 0.2f).alphaKeys;
            AssertAlphaKey(alpha[1], 1f, 0.5f);
            AssertAlphaKey(alpha[2], 1f, 0.501f);
        }

        [Test]
        public void Cool_ThreeColors_MiddleColorAtDemoTime()
        {
            var gradient = ParticleGradients.Cool(Color.red, Color.green, Color.blue, 0.55f);
            var colors = gradient.colorKeys;
            Assert.AreEqual(3, colors.Length);
            AssertColorKey(colors[0], Color.red, 0f);
            AssertColorKey(colors[1], Color.green, 0.35f);
            AssertColorKey(colors[2], Color.blue, 1f);
            var alpha = gradient.alphaKeys;
            Assert.AreEqual(3, alpha.Length);
            AssertAlphaKey(alpha[0], 1f, 0f);
            AssertAlphaKey(alpha[1], 1f, 0.55f);
            AssertAlphaKey(alpha[2], 0f, 1f);
        }

        [Test]
        public void Cool_HoldOutsideLifetime_ClampedInside()
        {
            AssertAlphaKey(ParticleGradients.Cool(Color.red, Color.green, Color.blue, 2f).alphaKeys[1], 1f, 0.99f);
            AssertAlphaKey(ParticleGradients.Cool(Color.red, Color.green, Color.blue, -1f).alphaKeys[1], 1f, 0.01f);
        }

        [Test]
        public void Fire_AnyColors_CoolsLateAndDipsAtHalfLife()
        {
            var gradient = ParticleGradients.Fire(Color.white, Color.yellow, Color.red, 0.08f);
            var colors = gradient.colorKeys;
            Assert.AreEqual(4, colors.Length);
            AssertColorKey(colors[0], Color.white, 0f);
            AssertColorKey(colors[1], Color.yellow, 0.3f);
            AssertColorKey(colors[2], Color.red, 0.75f);
            AssertColorKey(colors[3], Color.red, 1f);
            var alpha = gradient.alphaKeys;
            Assert.AreEqual(4, alpha.Length);
            AssertAlphaKey(alpha[0], 0f, 0f);
            AssertAlphaKey(alpha[1], 1f, 0.08f);
            AssertAlphaKey(alpha[2], 0.8f, 0.5f);
            AssertAlphaKey(alpha[3], 0f, 1f);
        }

        [Test]
        public void Fire_ZeroFadeIn_PeaksAtOnePercent()
        {
            AssertAlphaKey(ParticleGradients.Fire(Color.white, Color.yellow, Color.red, 0f).alphaKeys[1], 1f, 0.01f);
        }

        [Test]
        public void Blink_AnyColor_FlickersThroughDemoKeys()
        {
            var gradient = ParticleGradients.Blink(Color.green);
            Assert.AreEqual(2, gradient.colorKeys.Length);
            var alpha = gradient.alphaKeys;
            Assert.AreEqual(8, alpha.Length);
            var values = new[] { 0f, 1f, 0.15f, 0.9f, 0.1f, 1f, 0.2f, 0f };
            var times = new[] { 0f, 0.12f, 0.27f, 0.42f, 0.58f, 0.74f, 0.88f, 1f };
            for (var i = 0; i < alpha.Length; i++)
            {
                AssertAlphaKey(alpha[i], values[i], times[i]);
            }
        }

        [Test]
        public void Flare_DemoFlameArguments_PeaksThenEasesToSeventyPercent()
        {
            var start = new Color(1f, 0.93f, 0.72f);
            var middle = new Color(1f, 0.52f, 0.15f);
            var end = new Color(0.45f, 0.1f, 0.03f);
            var gradient = ParticleGradients.Flare(start, middle, end, 0.1f, 0.5f, 0.9f);
            var colors = gradient.colorKeys;
            Assert.AreEqual(3, colors.Length);
            AssertColorKey(colors[0], start, 0f);
            AssertColorKey(colors[1], middle, 0.5f);
            AssertColorKey(colors[2], end, 1f);
            var alpha = gradient.alphaKeys;
            Assert.AreEqual(4, alpha.Length);
            AssertAlphaKey(alpha[0], 0f, 0f);
            AssertAlphaKey(alpha[1], 0.9f, 0.1f);
            AssertAlphaKey(alpha[2], 0.63f, 0.65f);
            AssertAlphaKey(alpha[3], 0f, 1f);
        }

        [Test]
        public void Puff_AnyColors_ThickensFastThenThins()
        {
            var end = new Color(0.8f, 0.78f, 0.76f);
            var gradient = ParticleGradients.Puff(Color.white, end);
            var colors = gradient.colorKeys;
            Assert.AreEqual(2, colors.Length);
            AssertColorKey(colors[0], Color.white, 0f);
            AssertColorKey(colors[1], end, 1f);
            var alpha = gradient.alphaKeys;
            Assert.AreEqual(4, alpha.Length);
            AssertAlphaKey(alpha[0], 0f, 0f);
            AssertAlphaKey(alpha[1], 1f, 0.18f);
            AssertAlphaKey(alpha[2], 0.6f, 0.6f);
            AssertAlphaKey(alpha[3], 0f, 1f);
        }

        private static void AssertAlphaKey(GradientAlphaKey key, float alpha, float time)
        {
            Assert.AreEqual(alpha, key.alpha, Tolerance);
            Assert.AreEqual(time, key.time, Tolerance);
        }

        private static void AssertColorKey(GradientColorKey key, Color color, float time)
        {
            Assert.AreEqual(color.r, key.color.r, Tolerance);
            Assert.AreEqual(color.g, key.color.g, Tolerance);
            Assert.AreEqual(color.b, key.color.b, Tolerance);
            Assert.AreEqual(time, key.time, Tolerance);
        }
    }
}
