using NUnit.Framework;

namespace TechDemo.Tests
{
    public sealed class BlightClimbTests
    {
        [Test]
        public void Coverage_VillageHouses_CarryMoreGrowthThanTheFields()
        {
            for (var d = 0; d <= 40; d += 4)
            {
                Assert.Greater(BlightClimb.Coverage(AldeiaGloom.Region, d), BlightClimb.Coverage(0, d));
            }
        }

        [Test]
        public void Coverage_NearTheMouth_IsHeavierThanFarAway()
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                Assert.Greater(BlightClimb.Coverage(region, 2f), BlightClimb.Coverage(region, 25f));
            }
        }

        [Test]
        public void Coverage_VillageAtItsMouth_IsFull()
        {
            Assert.AreEqual(1f, BlightClimb.Coverage(AldeiaGloom.Region, 0f), 1e-5f);
        }

        [Test]
        public void Coverage_FarVillageHouse_StaysHeavy()
        {
            Assert.GreaterOrEqual(BlightClimb.Coverage(AldeiaGloom.Region, 100f), 0.6f - 1e-5f);
        }

        [Test]
        public void Coverage_FarFieldHost_StillGetsATrace()
        {
            Assert.GreaterOrEqual(BlightClimb.Coverage(0, 100f), BlightClimb.MinCoverage);
        }

        [Test]
        public void Reach_AnyCoverage_StaysBelowTheHostTop()
        {
            for (var i = 0; i <= 10; i++)
            {
                var reach = BlightClimb.Reach(2.5f, i * 0.1f);
                Assert.Less(reach, 2.5f);
                Assert.Greater(reach, 0.5f);
            }
            Assert.Greater(BlightClimb.Reach(2.5f, 1f), BlightClimb.Reach(2.5f, 0.2f));
        }
    }
}
