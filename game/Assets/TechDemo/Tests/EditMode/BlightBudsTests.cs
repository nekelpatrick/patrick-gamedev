using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class BlightBudsTests
    {
        [Test]
        public void Count_AnyLobeAndRoll_StaysBetweenTenAndTwenty()
        {
            for (var i = 0; i <= 40; i++)
            {
                for (var r = 0; r <= 10; r++)
                {
                    var count = BlightBuds.Count(i * 0.03f, r * 0.1f);
                    Assert.GreaterOrEqual(count, BlightBuds.MinBuds);
                    Assert.LessOrEqual(count, BlightBuds.MaxBuds);
                }
            }
        }

        [Test]
        public void Count_LargerLobe_CarriesMoreBuds()
        {
            Assert.Greater(BlightBuds.Count(BlightBuds.LargeLobe, 0.5f), BlightBuds.Count(BlightBuds.SmallLobe, 0.5f));
        }

        [Test]
        public void Ratio_AnyBud_StaysBetweenAFifthAndTwoFifthsOfTheLobe()
        {
            for (var count = 1; count <= BlightBuds.MaxBuds; count++)
            {
                for (var i = 0; i < count; i++)
                {
                    var ratio = BlightBuds.Ratio(i, count, (i * 0.37f) % 1f);
                    Assert.GreaterOrEqual(ratio, BlightBuds.MinRatio - 1e-5f);
                    Assert.LessOrEqual(ratio, BlightBuds.MaxRatio + 1e-5f);
                }
            }
        }

        [Test]
        public void Ratio_CrownBud_IsLargerThanTheLowestBud()
        {
            Assert.Greater(BlightBuds.Ratio(0, 16, 0.5f), BlightBuds.Ratio(15, 16, 0.5f));
        }

        [Test]
        public void Direction_EveryBud_IsAUnitVectorAboveTheFloor()
        {
            const float lowest = -0.2f;
            for (var i = 0; i < BlightBuds.MaxBuds; i++)
            {
                var direction = BlightBuds.Direction(i, BlightBuds.MaxBuds, lowest, 0.3f, 0.05f);
                Assert.AreEqual(1f, direction.magnitude, 1e-4f);
                Assert.GreaterOrEqual(direction.y, lowest - 1e-4f);
            }
        }

        [Test]
        public void Direction_TwentyBuds_NeverStackOnOneAnother()
        {
            var count = BlightBuds.MaxBuds;
            var directions = new Vector3[count];
            for (var i = 0; i < count; i++)
            {
                directions[i] = BlightBuds.Direction(i, count, -0.2f, 0f, 0f);
            }
            for (var a = 0; a < count; a++)
            {
                for (var b = a + 1; b < count; b++)
                {
                    Assert.Greater(Vector3.Angle(directions[a], directions[b]), 12f, "buds " + a + " and " + b + " overlap");
                }
            }
        }

        [Test]
        public void Direction_AcrossTheBuds_CoversEverySideOfTheLobe()
        {
            var sum = Vector3.zero;
            for (var i = 0; i < 16; i++)
            {
                var direction = BlightBuds.Direction(i, 16, -0.2f, 0f, 0f);
                sum += new Vector3(direction.x, 0f, direction.z);
            }
            Assert.Less(sum.magnitude / 16f, 0.2f, "the buds bunch on one side");
        }

        [Test]
        public void Sink_AnyRatio_KeepsTheBudEmbeddedInTheLobe()
        {
            Assert.Less(BlightBuds.Sink(BlightBuds.MaxRatio), 1f);
            Assert.Greater(BlightBuds.Sink(BlightBuds.MaxRatio), 0.8f);
            Assert.Greater(BlightBuds.Sink(BlightBuds.MinRatio), BlightBuds.Sink(BlightBuds.MaxRatio));
        }

        [Test]
        public void Climb_HigherUpTheWall_ThinsOut()
        {
            Assert.Greater(BlightBuds.Climb(0f, 0.5f), BlightBuds.Climb(0.5f, 0.5f));
            Assert.Greater(BlightBuds.Climb(0.5f, 0.5f), BlightBuds.Climb(0.9f, 0.5f));
            Assert.AreEqual(0f, BlightBuds.Climb(1f, 1f), 1e-5f);
            Assert.LessOrEqual(BlightBuds.Climb(0f, 1f), 1f);
        }
    }
}
