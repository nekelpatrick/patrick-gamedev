using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class CardBurnTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void Key_EdgeCell_BurnsBeforeDeepCell()
        {
            Assert.Less(CardBurn.Key(0f, 0.5f), CardBurn.Key(1f, 0.5f));
        }

        [Test]
        public void Key_AnyInput_StaysInUnitRange()
        {
            Assert.AreEqual(0f, CardBurn.Key(-3f, -2f), Tolerance);
            Assert.AreEqual(1f, CardBurn.Key(4f, 9f), Tolerance);
        }

        [Test]
        public void Alpha_ClearSourcePixel_StaysClear()
        {
            Assert.AreEqual(0f, CardBurn.Alpha(0.2f, 0.9f), Tolerance);
        }

        [Test]
        public void Alpha_OpaquePixel_ShowsBeforeTheBurnStarts()
        {
            Assert.Greater(CardBurn.Alpha(1f, 0f), CardBurn.Cutoff(0f));
        }

        [Test]
        public void Cutoff_FullProgress_ClipsEveryPixel()
        {
            Assert.Greater(CardBurn.Cutoff(1f), CardBurn.Alpha(1f, 1f));
        }

        [Test]
        public void BurnedKey_NoProgress_IsBelowEveryKey()
        {
            Assert.Less(CardBurn.BurnedKey(0f), 0f);
        }

        [Test]
        public void BurnedKey_FullProgress_IsAboveEveryKey()
        {
            Assert.Greater(CardBurn.BurnedKey(1f), 1f);
        }

        [Test]
        public void BurnedKey_MatchesTheClipOfTheCardAlpha()
        {
            for (int i = 1; i < 10; i++)
            {
                float progress = i / 10f;
                float key = CardBurn.BurnedKey(progress);
                Assert.Less(CardBurn.Alpha(1f, key - 0.01f), CardBurn.Cutoff(progress), "a pixel under the burned key still shows at " + progress);
                Assert.Greater(CardBurn.Alpha(1f, key + 0.01f), CardBurn.Cutoff(progress), "a pixel over the burned key is clipped at " + progress);
            }
        }

        [Test]
        public void Progress_BeforeDelay_IsZero()
        {
            Assert.AreEqual(0f, CardBurn.Progress(0.05f, 0.1f, 1.5f), Tolerance);
        }

        [Test]
        public void Progress_OverTime_RisesFromZeroToOne()
        {
            float last = -1f;
            for (int i = 0; i <= 40; i++)
            {
                float value = CardBurn.Progress(i * 0.05f, 0.1f, 1.5f);
                Assert.GreaterOrEqual(value, last);
                last = value;
            }
            Assert.AreEqual(1f, last, Tolerance);
        }

        [Test]
        public void Heat_StartAndEnd_AreColdAndTheMiddleGlows()
        {
            Assert.AreEqual(0f, CardBurn.Heat(0f), Tolerance);
            Assert.AreEqual(0f, CardBurn.Heat(1f), 0.001f);
            Assert.Greater(CardBurn.Heat(0.4f), 0.5f);
        }

        [Test]
        public void Scorch_PastTheShare_IsFullChar()
        {
            Assert.AreEqual(0.5f, CardBurn.Scorch(0.2f, 0.4f), Tolerance);
            Assert.AreEqual(1f, CardBurn.Scorch(0.7f, 0.4f), Tolerance);
        }

        [Test]
        public void Fbm_ManySamples_StayInUnitRange()
        {
            for (int i = 0; i < 400; i++)
            {
                float value = CardBurn.Fbm(i * 0.173f, i * 0.091f, 7);
                Assert.GreaterOrEqual(value, 0f);
                Assert.LessOrEqual(value, 1f);
            }
        }

        [Test]
        public void EdgeDistance_SolidSquare_BorderIsOneAndCenterIsDeepest()
        {
            var solid = Filled(5, 5);
            var distance = new float[25];
            float max = CardBurn.EdgeDistance(solid, 5, 5, distance);
            Assert.AreEqual(1f, distance[0], Tolerance);
            Assert.AreEqual(1f, distance[2], Tolerance);
            Assert.AreEqual(3f, distance[12], Tolerance);
            Assert.AreEqual(3f, max, Tolerance);
        }

        [Test]
        public void EdgeDistance_EmptyCell_IsZero()
        {
            var solid = Filled(5, 5);
            solid[12] = false;
            var distance = new float[25];
            CardBurn.EdgeDistance(solid, 5, 5, distance);
            Assert.AreEqual(0f, distance[12], Tolerance);
            Assert.AreEqual(1f, distance[7], Tolerance);
        }

        [Test]
        public void Keys_SolidCard_EdgesBurnBeforeTheCore()
        {
            const int Size = 21;
            var solid = Filled(Size, Size);
            var keys = new float[Size * Size];
            CardBurn.Keys(solid, Size, Size, 4f, 3, keys);
            float border = 0f;
            for (int x = 0; x < Size; x++)
            {
                border += keys[x];
            }
            border /= Size;
            Assert.Less(border, keys[(Size / 2) * Size + Size / 2]);
        }

        [Test]
        public void BurnMap_Share_CountsCellsInsideTheKeyBand()
        {
            var map = new CardBurnMap(new[] { 0.1f, 0.2f, 0.3f, 0.9f }, new[] { true, true, true, true }, 2, 2);
            Assert.AreEqual(0.5f, map.Share(0.15f, 0.35f), Tolerance);
            Assert.AreEqual(0f, map.Share(0.4f, 0.8f), Tolerance);
        }

        [Test]
        public void BurnMap_Sample_ReturnsACellInsideTheKeyBand()
        {
            var map = new CardBurnMap(new[] { 0.1f, 0.8f, 0.3f, 0.5f }, new[] { true, true, true, false }, 2, 2);
            Assert.IsTrue(map.Sample(0.7f, 0.9f, 0.5f, out var uv));
            Assert.AreEqual(0.75f, uv.x, Tolerance);
            Assert.AreEqual(0.25f, uv.y, Tolerance);
        }

        [Test]
        public void BurnMap_ClearCells_AreNeverSampled()
        {
            var map = new CardBurnMap(new[] { 0.1f, 0.8f, 0.3f, 0.5f }, new[] { true, true, true, false }, 2, 2);
            Assert.AreEqual(3, map.Count);
            Assert.IsFalse(map.Sample(0.45f, 0.55f, 0.5f, out _));
        }

        [Test]
        public void Burns_RustAndFaminto_CharWhileTheOrderDoesNot()
        {
            Assert.IsTrue(CardBurn.Burns(UnitKind.Enferrujado, true));
            Assert.IsTrue(CardBurn.Burns(UnitKind.Faminto, false));
            Assert.IsFalse(CardBurn.Burns(UnitKind.Templar, false));
        }

        private static bool[] Filled(int width, int height)
        {
            var solid = new bool[width * height];
            for (int i = 0; i < solid.Length; i++)
            {
                solid[i] = true;
            }
            return solid;
        }
    }
}
