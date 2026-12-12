using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class ScreenPanTests
    {
        private static readonly ScreenPan Pan = new ScreenPan(0.8f, 0.6f, 0.2f, 0.3f, 0f);

        [Test]
        public void Evaluate_ScreenCenter_IsCenteredAtFullGain()
        {
            Pan.Evaluate(new Vector3(0.5f, 0.5f, 4f), out var pan, out var gain);
            Assert.AreEqual(0f, pan, 0.0001f);
            Assert.AreEqual(1f, gain, 0.0001f);
        }

        [Test]
        public void Evaluate_RightEdge_PansTheFullWidthRight()
        {
            Pan.Evaluate(new Vector3(1f, 0.5f, 4f), out var pan, out var gain);
            Assert.AreEqual(0.8f, pan, 0.0001f);
            Assert.AreEqual(1f, gain, 0.0001f);
        }

        [Test]
        public void Evaluate_QuarterFromTheLeft_PansHalfTheWidthLeft()
        {
            Pan.Evaluate(new Vector3(0.25f, 0.5f, 4f), out var pan, out _);
            Assert.AreEqual(-0.4f, pan, 0.0001f);
        }

        [Test]
        public void Evaluate_FarOffscreenLeft_ClampsThePanToTheWidth()
        {
            Pan.Evaluate(new Vector3(-3f, 0.5f, 4f), out var pan, out _);
            Assert.AreEqual(-0.8f, pan, 0.0001f);
        }

        [Test]
        public void Evaluate_OffscreenByHalfTheFade_FadesHalfwayToTheFloor()
        {
            Pan.Evaluate(new Vector3(1.3f, 0.5f, 4f), out _, out var gain);
            Assert.AreEqual(0.6f, gain, 0.0001f);
        }

        [Test]
        public void Evaluate_OffscreenOnBothAxes_AddsTheDistances()
        {
            Pan.Evaluate(new Vector3(1.15f, -0.15f, 4f), out _, out var gain);
            Assert.AreEqual(0.6f, gain, 0.0001f);
        }

        [Test]
        public void Evaluate_PastTheFade_StopsAtTheFloor()
        {
            Pan.Evaluate(new Vector3(0.5f, -5f, 4f), out _, out var gain);
            Assert.AreEqual(0.2f, gain, 0.0001f);
        }

        [Test]
        public void Evaluate_BehindTheCamera_IsCenteredAtTheBehindGain()
        {
            Pan.Evaluate(new Vector3(0.9f, 0.5f, -2f), out var pan, out var gain);
            Assert.AreEqual(0f, pan);
            Assert.AreEqual(0.3f, gain, 0.0001f);
        }

        [Test]
        public void Evaluate_ZeroDepth_CountsAsBehind()
        {
            Pan.Evaluate(new Vector3(0.5f, 0.5f, 0f), out _, out var gain);
            Assert.AreEqual(0.3f, gain, 0.0001f);
        }

        [Test]
        public void Evaluate_NaNViewport_CountsAsBehind()
        {
            Pan.Evaluate(new Vector3(float.NaN, 0.5f, 3f), out var panX, out var gainX);
            Pan.Evaluate(new Vector3(0.5f, float.NaN, 3f), out var panY, out var gainY);
            Assert.AreEqual(0f, panX);
            Assert.AreEqual(0.3f, gainX, 0.0001f);
            Assert.AreEqual(0f, panY);
            Assert.AreEqual(0.3f, gainY, 0.0001f);
        }

        [Test]
        public void Evaluate_ZeroEdgeFade_CutsToTheFloorJustOffscreen()
        {
            var hard = new ScreenPan(1f, 0f, 0.1f, 0f, 0f);
            hard.Evaluate(new Vector3(1f, 0.5f, 1f), out _, out var onEdge);
            hard.Evaluate(new Vector3(1.01f, 0.5f, 1f), out _, out var past);
            Assert.AreEqual(1f, onEdge, 0.0001f);
            Assert.AreEqual(0.1f, past, 0.0001f);
        }

        [Test]
        public void Evaluate_TopOfTheScreen_LosesTheTopFade()
        {
            var tilted = new ScreenPan(1f, 0.5f, 0f, 0f, 0.25f);
            tilted.Evaluate(new Vector3(0.5f, 1f, 1f), out _, out var top);
            tilted.Evaluate(new Vector3(0.5f, 0f, 1f), out _, out var bottom);
            Assert.AreEqual(0.75f, top, 0.0001f);
            Assert.AreEqual(1f, bottom, 0.0001f);
        }

        [Test]
        public void Constructor_SettingsOutOfRange_AreClamped()
        {
            var wild = new ScreenPan(3f, -1f, 2f, -1f, 5f);
            wild.Evaluate(new Vector3(1f, 0f, 1f), out var pan, out var gain);
            wild.Evaluate(new Vector3(1.5f, 0f, 1f), out _, out var offscreen);
            wild.Evaluate(new Vector3(0.5f, 1f, 1f), out _, out var top);
            wild.Evaluate(new Vector3(0.5f, 0.5f, -1f), out _, out var behind);
            Assert.AreEqual(1f, pan, 0.0001f);
            Assert.AreEqual(1f, gain, 0.0001f);
            Assert.AreEqual(1f, offscreen, 0.0001f);
            Assert.AreEqual(0f, top, 0.0001f);
            Assert.AreEqual(0f, behind);
        }

        [Test]
        public void Constructor_NaNSettings_ActAsZero()
        {
            var broken = new ScreenPan(float.NaN, float.NaN, float.NaN, float.NaN, float.NaN);
            broken.Evaluate(new Vector3(1f, 0.5f, 1f), out var pan, out var onScreen);
            broken.Evaluate(new Vector3(1.5f, 0.5f, 1f), out _, out var offscreen);
            broken.Evaluate(new Vector3(0.5f, 0.5f, -1f), out _, out var behind);
            Assert.AreEqual(0f, pan, 0.0001f);
            Assert.AreEqual(1f, onScreen, 0.0001f);
            Assert.AreEqual(0f, offscreen, 0.0001f);
            Assert.AreEqual(0f, behind, 0.0001f);
        }

        [Test]
        public void Evaluate_NullCamera_IsCenteredAtFullGain()
        {
            Pan.Evaluate(null, new Vector3(5f, 0f, 5f), out var pan, out var gain);
            Assert.AreEqual(0f, pan);
            Assert.AreEqual(1f, gain);
        }

        [Test]
        public void Evaluate_Camera_PansByWhereThePointLandsInItsView()
        {
            var host = new GameObject("ScreenPanTestCamera");
            try
            {
                var camera = host.AddComponent<Camera>();
                camera.aspect = 1f;
                camera.fieldOfView = 60f;
                Pan.Evaluate(camera, new Vector3(0f, 0f, 10f), out var ahead, out _);
                Pan.Evaluate(camera, new Vector3(2f, 0f, 10f), out var right, out _);
                Pan.Evaluate(camera, new Vector3(0f, 0f, -10f), out _, out var behind);
                var expected = 2f / (10f * Mathf.Tan(30f * Mathf.Deg2Rad)) * 0.8f;
                Assert.AreEqual(0f, ahead, 0.001f);
                Assert.AreEqual(expected, right, 0.001f);
                Assert.AreEqual(0.3f, behind, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
