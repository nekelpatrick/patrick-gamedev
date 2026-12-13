using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class CardHitMathTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void HitFlash_DefaultBeat_LastsBetweenEightAndFifteenHundredths()
        {
            float beat = CardFrameMath.HitFlashHold + CardFrameMath.HitFlashFade;
            Assert.GreaterOrEqual(beat, 0.08f);
            Assert.LessOrEqual(beat, 0.15f);
            Assert.AreEqual(0f, CardFrameMath.HitFlash(0.15f, CardFrameMath.HitFlashHold, CardFrameMath.HitFlashFade), Tolerance);
        }

        [Test]
        public void HitFlash_Struck_StartsFull()
        {
            Assert.AreEqual(1f, CardFrameMath.HitFlash(0f, CardFrameMath.HitFlashHold, CardFrameMath.HitFlashFade), Tolerance);
        }

        [Test]
        public void HitFlash_AfterTheHold_FadesWithoutRising()
        {
            float last = 1f;
            for (int i = 0; i <= 30; i++)
            {
                float value = CardFrameMath.HitFlash(i * 0.005f, CardFrameMath.HitFlashHold, CardFrameMath.HitFlashFade);
                Assert.LessOrEqual(value, last + Tolerance);
                last = value;
            }
        }

        [Test]
        public void HitFlash_NotStruck_IsDark()
        {
            Assert.AreEqual(0f, CardFrameMath.HitFlash(-1f, CardFrameMath.HitFlashHold, CardFrameMath.HitFlashFade), Tolerance);
        }

        [Test]
        public void HitFlashGain_RepeatInsideTheRearm_IsDimmerThanAFreshHit()
        {
            float fresh = CardFrameMath.HitFlashGain(1f, 10f, CardFrameMath.HitFlashRearm);
            float repeat = CardFrameMath.HitFlashGain(1f, 0.05f, CardFrameMath.HitFlashRearm);
            Assert.Less(repeat, fresh * 0.5f);
        }

        [Test]
        public void HitFlashGain_WeakHit_IsDimmerThanAHeavyHit()
        {
            Assert.Less(CardFrameMath.HitFlashGain(0.12f, 10f, CardFrameMath.HitFlashRearm), CardFrameMath.HitFlashGain(1f, 10f, CardFrameMath.HitFlashRearm));
        }

        [Test]
        public void HitFlashGain_AnyHit_NeverPassesFull()
        {
            Assert.LessOrEqual(CardFrameMath.HitFlashGain(5f, 100f, CardFrameMath.HitFlashRearm), 1f);
            Assert.Greater(CardFrameMath.HitFlashGain(0f, 0f, CardFrameMath.HitFlashRearm), 0f);
        }

        [Test]
        public void FaceLimit_TumblingThrow_NeverTurnsTheCardEdgeOn()
        {
            var toCamera = CardFrameMath.ToCamera(Vector3.forward, 38f);
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward, new Vector3(1f, 1f, 0.3f).normalized, new Vector3(-0.4f, 0.2f, 1f).normalized };
            for (int a = 0; a < axes.Length; a++)
            {
                for (int step = 0; step < 72; step++)
                {
                    var body = Quaternion.AngleAxis(step * 5f, axes[a]) * Quaternion.Euler(0f, 180f, 0f);
                    var shown = CardFrameMath.FaceLimit(body, toCamera, 60f);
                    float facing = Mathf.Abs(Vector3.Dot(shown * Vector3.forward, toCamera));
                    Assert.GreaterOrEqual(facing, Mathf.Cos(60f * Mathf.Deg2Rad) - 0.001f, "the card turned edge-on at " + (step * 5f) + " degrees around " + axes[a]);
                }
            }
        }
    }
}
