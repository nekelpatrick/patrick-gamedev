using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class RootFootingTests
    {
        [Test]
        public void Factor_EachState_ReturnsItsTunedSpeed()
        {
            Assert.AreEqual(1f, FootingMath.Factor(FootingMath.Open, 0.9f, 0.65f, 0.5f));
            Assert.AreEqual(0.9f, FootingMath.Factor(FootingMath.Mat, 0.9f, 0.65f, 0.5f));
            Assert.AreEqual(0.65f, FootingMath.Factor(FootingMath.Thicket, 0.9f, 0.65f, 0.5f));
            Assert.AreEqual(0.5f, FootingMath.Factor(FootingMath.Tar, 0.9f, 0.65f, 0.5f));
        }

        [Test]
        public void Living_BurnedGround_GivesFullSpeed()
        {
            Assert.AreEqual(1f, FootingMath.Living(0.5f, 0f), 1e-5f);
        }

        [Test]
        public void Living_TakenGround_KeepsTheWholeSlow()
        {
            Assert.AreEqual(0.65f, FootingMath.Living(0.65f, 1f), 1e-5f);
        }

        [Test]
        public void Living_HalfBurned_KeepsHalfTheSlow()
        {
            Assert.AreEqual(0.8f, FootingMath.Living(0.6f, 0.5f), 1e-5f);
        }

        [Test]
        public void Share_PartlyAdapted_SlowsLess()
        {
            Assert.AreEqual(0.7f, FootingMath.Share(0.5f, 0.6f), 1e-5f);
            Assert.AreEqual(1f, FootingMath.Share(0.5f, 0f), 1e-5f);
            Assert.AreEqual(0.5f, FootingMath.Share(0.5f, 1f), 1e-5f);
        }

        [Test]
        public void CrossSeconds_WidestThicket_TakesUnderThreeSecondsForAKnight()
        {
            Assert.Less(FootingMath.CrossSeconds(RootNetwork.MaxThicketRadius * 2f, 5.2f, 0.65f), 3f);
            Assert.IsTrue(float.IsPositiveInfinity(FootingMath.CrossSeconds(4f, 5f, 0f)));
        }

        [Test]
        public void Grid_StrongerSlow_Wins()
        {
            var grid = new FootingGrid(new Bounds(Vector3.zero, new Vector3(20f, 1f, 20f)));
            grid.Disc(Vector2.zero, 2f, FootingMath.Thicket, false);
            grid.Disc(Vector2.zero, 3f, FootingMath.Mat, false);
            Assert.AreEqual(FootingMath.Thicket, grid.StateAt(0f, 0f));
            Assert.AreEqual(FootingMath.Mat, grid.StateAt(2.6f, 0f));
            Assert.AreEqual(FootingMath.Open, grid.StateAt(5f, 5f));
        }

        [Test]
        public void Grid_LockedCells_IgnoreLaterSlows()
        {
            var grid = new FootingGrid(new Bounds(Vector3.zero, new Vector3(20f, 1f, 20f)));
            grid.Disc(Vector2.zero, 3f, FootingMath.Tar, false);
            grid.Lock(Vector2.zero, 1f);
            grid.Disc(Vector2.zero, 3f, FootingMath.Thicket, true);
            Assert.AreEqual(FootingMath.Open, grid.StateAt(0f, 0f));
            Assert.IsTrue(grid.Locked(0.2f, 0.2f));
            Assert.AreEqual(FootingMath.Thicket, grid.StateAt(2f, 0f));
        }

        [Test]
        public void Grid_OutsideTheArea_IsOpen()
        {
            var grid = new FootingGrid(new Bounds(Vector3.zero, new Vector3(4f, 1f, 4f)));
            grid.Fill(-2f, 2f, FootingMath.Mat);
            Assert.AreEqual(FootingMath.Mat, grid.StateAt(0f, 0f));
            Assert.AreEqual(FootingMath.Open, grid.StateAt(10f, 0f));
        }

        [Test]
        public void Palette_EveryColor_KeepsWarmLowChroma()
        {
            for (var i = 0; i < RootPalette.All.Length; i++)
            {
                var color = RootPalette.All[i];
                Assert.IsTrue(RootPalette.Safe(color), "palette colour " + i + " " + color + " breaks R >= G >= B or saturation <= 0.35");
            }
        }

        [Test]
        public void Palette_PurpleOrGreen_IsRefused()
        {
            Assert.IsFalse(RootPalette.Safe(new Color(0.3f, 0.1f, 0.35f)));
            Assert.IsFalse(RootPalette.Safe(new Color(0.1f, 0.3f, 0.1f)));
            Assert.IsFalse(RootPalette.Safe(new Color(0.6f, 0.1f, 0.05f)));
        }

        [Test]
        public void Burn_BeforeTheWave_LeavesRootsWhole()
        {
            Assert.AreEqual(0f, RootBurn.Crumble(10f, 10f, 12f, 4f, 3f));
            Assert.AreEqual(0f, RootBurn.Ember(10f, 10f, 12f, 4f, 3f));
        }

        [Test]
        public void Burn_FartherRoots_CrumbleLater()
        {
            var near = RootBurn.Crumble(12f, 10f, 2f, 4f, 3f);
            var far = RootBurn.Crumble(12f, 10f, 6f, 4f, 3f);
            Assert.Greater(near, far);
        }

        [Test]
        public void Burn_AfterTheCrumbleTime_IsAshWithoutEmbers()
        {
            Assert.AreEqual(1f, RootBurn.Crumble(20f, 10f, 4f, 4f, 3f));
            Assert.AreEqual(0f, RootBurn.Ember(30f, 10f, 4f, 4f, 3f));
            Assert.Greater(RootBurn.Ember(11.5f, 10f, 2f, 4f, 3f), 0.5f);
        }

        [Test]
        public void Burn_Crumbled_LiesFlatOnTheGround()
        {
            Assert.Less(RootBurn.Flatten(0.9f, 1f), 0.06f);
            Assert.AreEqual(0.9f, RootBurn.Flatten(0.9f, 0f), 1e-5f);
        }

        [Test]
        public void Field_Cleanse_OpensOnlyThatRegionsWalls()
        {
            var network = new RootNetwork(RootTestSites.Field(1207));
            var obstacles = new ObstacleSet(WorldLayout.PlayArea);
            var field = RootField.Attach(network, obstacles, 3f, 22f);
            RootChoke first = default;
            RootChoke other = default;
            var foundOther = false;
            for (var i = 0; i < network.Chokes.Count; i++)
            {
                if (network.Chokes[i].Region == network.Chokes[0].Region)
                {
                    first = network.Chokes[i];
                }
                else if (!foundOther)
                {
                    other = network.Chokes[i];
                    foundOther = true;
                }
            }
            Assert.IsTrue(foundOther, "the test needs chokes in two regions");
            Assert.Greater(field.WallObstacles(first.Region), 0);
            Assert.IsTrue(Blocks(obstacles, first), "a choke arm does not block before the cleanse");
            field.Cleanse(first.Region, 50f, 4f, false);
            Assert.IsFalse(Blocks(obstacles, first), "the cleansed region's choke still blocks");
            Assert.IsTrue(Blocks(obstacles, other), "another region's choke opened too");
            Assert.AreEqual(50f, field.CleanseSlot(first.Region).z, 1e-4f);
            Assert.AreEqual(1f, field.CrumbleAt(first.Center, 200f), 1e-5f);
            Assert.AreEqual(0f, field.CrumbleAt(other.Center, 200f), 1e-5f);
            RootField.Reset();
        }

        [Test]
        public void Field_Cleanse_FellsThatRegionsSnags()
        {
            var network = new RootNetwork(RootTestSites.Field(1207));
            var obstacles = new ObstacleSet(WorldLayout.PlayArea);
            var field = RootField.Attach(network, obstacles, 3f, 22f);
            var snag = network.Snags[0];
            var foot = new Vector3(snag.x, 0f, snag.y);
            var region = WorldLayout.RegionAt(foot);
            Assert.IsTrue(obstacles.Blocked(foot, 0.1f), "a snag does not block before the cleanse");
            field.Cleanse(region, 10f, 4f, false);
            Assert.IsFalse(obstacles.Blocked(foot, 0.1f), "a snag still blocks after its region burned");
            RootField.Reset();
        }

        [Test]
        public void Detour_PathAcrossAChokeArm_GoesThroughTheGap()
        {
            var network = new RootNetwork(RootTestSites.Field(1207));
            var field = RootField.Attach(network, new ObstacleSet(WorldLayout.PlayArea), 3f, 22f);
            var choke = network.Chokes[0];
            choke.ArmEnds(0, out var inner, out var outer);
            var middle = Vector2.Lerp(inner, outer, 0.5f);
            var from = middle - choke.Along * 3f;
            var to = middle + choke.Along * 3f;
            Assert.IsTrue(field.Detour(from, to, out var via), "a path through a root wall was not rerouted");
            Assert.Less((via - choke.Center).magnitude, RootField.GapExit + 0.01f, "the detour does not lead to the gap");
            var forward = Vector2.Dot(to - choke.Center, choke.Along) >= 0f ? choke.Along : -choke.Along;
            if (field.Detour(choke.Center, to, out var next))
            {
                Assert.Greater(Vector2.Dot(next - choke.Center, forward), 0f, "the gap exit lies on the wrong side");
            }
            field.Cleanse(choke.Region, 0f, 4f, true);
            Assert.IsFalse(field.Detour(from, to, out _), "a burned wall still reroutes");
            RootField.Reset();
        }

        [Test]
        public void SegmentsCross_TouchingOrParallel_DoNotCount()
        {
            Assert.IsTrue(RootField.SegmentsCross(new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f)));
            Assert.IsFalse(RootField.SegmentsCross(new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(-1f, 1f), new Vector2(1f, 1f)));
            Assert.IsFalse(RootField.SegmentsCross(new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(2f, -1f), new Vector2(2f, 1f)));
        }

        [Test]
        public void Field_StartCleansed_IsAlreadyAsh()
        {
            var network = new RootNetwork(RootTestSites.Field(1207));
            var field = RootField.Attach(network, new ObstacleSet(WorldLayout.PlayArea), 3f, 22f);
            field.Cleanse(0, 0f, 4f, true);
            var mouth = WorldLayout.MouthPosition(0);
            Assert.AreEqual(1f, field.CrumbleAt(new Vector2(mouth.x + 20f, mouth.z), 0f), 1e-5f);
            Assert.Greater(field.CleanseSlot(0).z, RootField.Idle * 0.1f);
            RootField.Reset();
        }

        private static bool Blocks(ObstacleSet obstacles, RootChoke choke)
        {
            choke.ArmEnds(0, out var inner, out var outer);
            var middle = Vector2.Lerp(inner, outer, 0.5f);
            return obstacles.Blocked(new Vector3(middle.x, 0f, middle.y), 0.1f);
        }
    }
}
