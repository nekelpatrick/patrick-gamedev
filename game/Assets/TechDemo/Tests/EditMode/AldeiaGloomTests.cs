using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class AldeiaGloomTests
    {
        [Test]
        public void Region_Gloom_IsTheVillage()
        {
            Assert.AreEqual("A Aldeia", WorldLayout.RegionName(AldeiaGloom.Region));
        }

        [Test]
        public void Weight_MiddleOfTheVillage_IsFull()
        {
            Assert.AreEqual(1f, AldeiaGloom.Weight(WorldLayout.RegionCenter(AldeiaGloom.Region).z), 1e-5f);
            Assert.AreEqual(1f, AldeiaGloom.Weight(WorldLayout.MouthPosition(AldeiaGloom.Region).z), 1e-5f);
        }

        [Test]
        public void Weight_FieldsAndAbbey_StayClear()
        {
            Assert.AreEqual(0f, AldeiaGloom.Weight(WorldLayout.MouthPosition(0).z), 1e-5f);
            Assert.AreEqual(0f, AldeiaGloom.Weight(WorldLayout.MouthPosition(2).z), 1e-5f);
            Assert.AreEqual(0f, AldeiaGloom.Weight(WorldLayout.Camp.z), 1e-5f);
        }

        [Test]
        public void Weight_AtEachWall_FadesHalfway()
        {
            Assert.AreEqual(0.5f, AldeiaGloom.Weight(AldeiaGloom.MinZ), 1e-4f);
            Assert.AreEqual(0.5f, AldeiaGloom.Weight(AldeiaGloom.MaxZ), 1e-4f);
        }

        [Test]
        public void Weight_IntoTheVillage_RisesWithoutDips()
        {
            var previous = 0f;
            for (var z = AldeiaGloom.MinZ - AldeiaGloom.Feather; z <= AldeiaGloom.MinZ + AldeiaGloom.Feather; z += 0.25f)
            {
                var weight = AldeiaGloom.Weight(z);
                Assert.GreaterOrEqual(weight, previous - 1e-5f);
                previous = weight;
            }
        }

        [Test]
        public void Strength_AfterTheCleanse_KeepsOnlyATrace()
        {
            Assert.AreEqual(1f, AldeiaGloom.Strength(1f), 1e-5f);
            Assert.AreEqual(AldeiaGloom.CleansedShare, AldeiaGloom.Strength(0f), 1e-5f);
            Assert.Less(AldeiaGloom.CleansedShare, 0.5f);
        }

        [Test]
        public void Shade_Growth_StaysTheDarkestValueOverPalerGround()
        {
            Assert.GreaterOrEqual(AldeiaGloom.GroundDarken, 0.85f, "the cold ground sinks to the growth's value");
            Assert.LessOrEqual(AldeiaGloom.GroundDarken, 1f, "the cold ground glows brighter than its albedo");
            Assert.Less(AldeiaGloom.FleshDarken, AldeiaGloom.GroundDarken * 0.6f, "the growth reads as light as the ground it covers");
            Assert.Greater(AldeiaGloom.FleshDarken, 0.2f, "the growth turns into a black hole");
        }

        [Test]
        public void Colors_VillageLight_IsDimGreyNotBlueWhite()
        {
            AssertGrey(AldeiaGloom.MoonFill, "moon fill");
            AssertGrey(AldeiaGloom.Cold, "ground tint");
            AssertGrey(AldeiaGloom.Fog, "fog");
            Assert.Less(AldeiaGloom.MoonFill.maxColorComponent, 0.55f, "the village fill lights pale cloth to white");
            Assert.Less(AldeiaGloom.Cold.maxColorComponent, 0.8f, "the village ground is not darker than the Campos ground");
        }

        private static void AssertGrey(Color color, string label)
        {
            Assert.Less(color.b - color.r, 0.03f, label + " leans blue");
            Assert.Less(Mathf.Abs(color.g - color.r), 0.03f, label + " leans green or red");
        }
    }
}
