using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class LatticeNoiseTests
    {
        private const float Tolerance = 1e-6f;
        private const float HashStep = 1f / 16777216f;

        [Test]
        public void Hash1D_KnownInputs_MatchDemoValues()
        {
            Assert.AreEqual(0.079862f, LatticeNoise.Hash(1, 0));
            Assert.AreEqual(0.57759863f, LatticeNoise.Hash(-7, 42));
            Assert.AreEqual(0.94145685f, LatticeNoise.Hash(12345, -3));
            Assert.AreEqual(0.45406765f, LatticeNoise.Hash(17, 3));
        }

        [Test]
        public void Hash2D_KnownInputs_MatchGoldenValues()
        {
            Assert.AreEqual(0.6211067f, LatticeNoise.Hash(3, 5, 61));
            Assert.AreEqual(0.6016859f, LatticeNoise.Hash(-4, 9, 7));
            Assert.AreEqual(0.08014351f, LatticeNoise.Hash(1, 0, -2));
            Assert.AreEqual(0.9266409f, LatticeNoise.Hash(2, 3, 57));
        }

        [Test]
        public void Hash2D_KnownInputs_StayWithinOneStepOfDemoValues()
        {
            Assert.AreEqual(0.62110674f, LatticeNoise.Hash(3, 5, 61), HashStep);
            Assert.AreEqual(0.60168594f, LatticeNoise.Hash(-4, 9, 7), HashStep);
            Assert.AreEqual(0.08014352f, LatticeNoise.Hash(1, 0, -2), HashStep);
            Assert.AreEqual(0.926641f, LatticeNoise.Hash(2, 3, 57), HashStep);
            Assert.AreEqual(1f, LatticeNoise.Hash(25260095, 0, 0), HashStep);
        }

        [Test]
        public void Hash1D_TopBucket_StaysBelowOne()
        {
            var top = LatticeNoise.Hash(25260095, 0);
            Assert.AreEqual(0.99999994f, top);
            Assert.Less(top, 1f);
        }

        [Test]
        public void Hash2D_TopBucket_StaysBelowOne()
        {
            var top = LatticeNoise.Hash(25260095, 0, 0);
            Assert.AreEqual(0.99999994f, top);
            Assert.Less(top, 1f);
        }

        [Test]
        public void Hash2D_TopBucketScaledToLength_StaysInsideTheArray()
        {
            var length = 7;
            Assert.AreEqual(length - 1, (int)(LatticeNoise.Hash(25260095, 0, 0) * length));
        }

        [Test]
        public void Value1D_IntegerX_EqualsHash()
        {
            for (var x = -20; x <= 20; x++)
            {
                Assert.AreEqual(LatticeNoise.Hash(x, 9), LatticeNoise.Value(x, 9));
            }
        }

        [Test]
        public void Value1D_BetweenIntegers_StaysBetweenNeighbourHashes()
        {
            for (var cell = -3; cell <= 3; cell++)
            {
                var low = Mathf.Min(LatticeNoise.Hash(cell, 5), LatticeNoise.Hash(cell + 1, 5));
                var high = Mathf.Max(LatticeNoise.Hash(cell, 5), LatticeNoise.Hash(cell + 1, 5));
                for (var step = 0; step <= 16; step++)
                {
                    Assert.That(LatticeNoise.Value(cell + step / 16f, 5), Is.InRange(low, high));
                }
            }
        }

        [Test]
        public void Value1D_KnownInputs_MatchDemoValues()
        {
            Assert.AreEqual(0.5208127f, LatticeNoise.Value(3.25f, 9), Tolerance);
            Assert.AreEqual(0.42545938f, LatticeNoise.Value(-1.7f, 4), Tolerance);
            Assert.AreEqual(0.5751827f, LatticeNoise.Value(0.5f, 123), Tolerance);
        }

        [Test]
        public void Value2D_LatticePoint_EqualsHashAtThatPoint()
        {
            Assert.AreEqual(LatticeNoise.Hash(3, 5, 61), LatticeNoise.Value(3f, 5f, 0, 0, 61));
            Assert.AreEqual(LatticeNoise.Hash(-4, 9, 7), LatticeNoise.Value(-4f, 9f, 0, 0, 7));
        }

        [Test]
        public void Value2D_PeriodSet_RepeatsAfterOnePeriod()
        {
            var inside = LatticeNoise.Value(2.25f, 0.75f, 8, 3, 61);
            Assert.AreEqual(inside, LatticeNoise.Value(10.25f, 0.75f, 8, 3, 61));
            Assert.AreEqual(inside, LatticeNoise.Value(2.25f, 3.75f, 8, 3, 61));
            Assert.AreEqual(inside, LatticeNoise.Value(-5.75f, -2.25f, 8, 3, 61));
        }

        [Test]
        public void Value2D_KnownInputs_MatchDemoValues()
        {
            Assert.AreEqual(0.53999627f, LatticeNoise.Value(2.3f, 4.6f, 0, 0, 7), Tolerance);
            Assert.AreEqual(0.44034845f, LatticeNoise.Value(7.5f, 1.25f, 8, 3, 61), Tolerance);
            Assert.AreEqual(0.5843628f, LatticeNoise.Value(-3.7f, 2.2f, 5, 0, 13), Tolerance);
        }

        [Test]
        public void Fbm_ZeroOctaves_ReturnsZeroNotNaN()
        {
            Assert.AreEqual(0f, LatticeNoise.Fbm(1.5f, 2.5f, 0, 0, 0, 7));
            Assert.AreEqual(0f, LatticeNoise.Fbm(1.5f, 2.5f, -3, 0, 0, 7));
        }

        [Test]
        public void Fbm_PeriodSet_TilesAcrossOnePeriod()
        {
            var inside = LatticeNoise.Fbm(0.625f, 1.75f, 5, 8, 3, 61);
            Assert.AreEqual(inside, LatticeNoise.Fbm(8.625f, 1.75f, 5, 8, 3, 61));
            Assert.AreEqual(inside, LatticeNoise.Fbm(0.625f, -1.25f, 5, 8, 3, 61));
        }

        [Test]
        public void Fbm_KnownInputs_MatchDemoValues()
        {
            Assert.AreEqual(0.37190726f, LatticeNoise.Fbm(0.65625f, 0.48046875f, 5, 8, 3, 61), Tolerance);
            Assert.AreEqual(0.37338018f, LatticeNoise.Fbm(1.6796875f, 3.1640625f, 3, 0, 0, 11), Tolerance);
            Assert.AreEqual(0.5915652f, LatticeNoise.Fbm(6.459375f, 8.028125f, 3, 0, 0, 13), Tolerance);
        }

        [Test]
        public void Fbm_OctavesPastTheCap_MatchTheCap()
        {
            var capped = LatticeNoise.Fbm(2.3f, 4.1f, LatticeNoise.MaxOctaves, 8, 8, 3);
            Assert.AreEqual(capped, LatticeNoise.Fbm(2.3f, 4.1f, 100000, 8, 8, 3));
            Assert.AreEqual(capped, LatticeNoise.Fbm(2.3f, 4.1f, int.MaxValue, 8, 8, 3));
        }

        [TestCase(8, 16)]
        [TestCase(0, 0)]
        [TestCase(-4, 0)]
        [TestCase(int.MaxValue / 2, int.MaxValue / 2 * 2)]
        [TestCase(int.MaxValue / 2 + 1, 0)]
        public void DoublePeriod_Period_DoublesOrDropsTheTiling(int period, int expected)
        {
            Assert.AreEqual(expected, LatticeNoise.DoublePeriod(period));
        }

        [TestCase(5, 5 + 997)]
        [TestCase(0, 997)]
        [TestCase(-5, -5 - 997)]
        [TestCase(123, 123 + 997 * 1000)]
        public void Field_Seeds997Apart_ReturnDifferentValues(int seed, int other)
        {
            var point = new Vector3(1.7f, -0.4f, 3.2f);
            Assert.AreNotEqual(LatticeNoise.Field(point, seed), LatticeNoise.Field(point, other));
        }
    }
}
