using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class LightShaftsTests
    {
        [Test]
        public void Clearance_ShaftOnTheCommander_IsHidden()
        {
            Assert.AreEqual(0f, LightShafts.Clearance(new Vector3(1f, 0f, 1f), Vector3.zero, 6f, 3f), 1e-5f);
        }

        [Test]
        public void Clearance_ShaftBeyondTheRadius_IsWhole()
        {
            Assert.AreEqual(1f, LightShafts.Clearance(new Vector3(0f, 0f, 6.5f), Vector3.zero, 6f, 3f), 1e-5f);
        }

        [Test]
        public void Clearance_AcrossTheFeather_RisesWithoutDips()
        {
            var previous = -1f;
            for (var d = 0f; d <= 8f; d += 0.25f)
            {
                var clear = LightShafts.Clearance(new Vector3(d, 3f, 0f), new Vector3(0f, -2f, 0f), 6f, 3f);
                Assert.GreaterOrEqual(clear, previous, "dip at " + d);
                previous = clear;
            }
        }
    }
}
