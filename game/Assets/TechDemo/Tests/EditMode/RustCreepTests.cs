using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class RustCreepTests
    {
        private const float PatchRadius = 2.3f;
        private const float TickSeconds = 1f / 12f;

        [Test]
        public void CreepPatch_EveryRegion_StaysInItsRegionAndClearOfTheMouth()
        {
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                var mouth = WorldLayout.MouthPosition(r);
                for (var i = 0; i < RustField.CreepPatches; i++)
                {
                    var patch = RustField.CreepPatch(r, i);
                    Assert.AreEqual(r, WorldLayout.RegionAt(patch), "creep patch " + i + " of region " + r + " left its region");
                    Assert.Greater(Flat(patch - mouth), WorldLayout.MouthRadius(r) + PatchRadius, "creep patch " + i + " of region " + r + " burns into its mouth");
                    Assert.Less(Mathf.Abs(patch.x), WorldLayout.Width * 0.5f - PatchRadius, "creep patch " + i + " of region " + r + " runs off the valley");
                    Assert.IsFalse(WorldLayout.InCamp(patch), "creep patch " + i + " sits in the camp");
                    Assert.LessOrEqual(patch.z, mouth.z + 0.01f, "creep patch " + i + " of region " + r + " hides behind its mouth");
                }
            }
        }

        [Test]
        public void CreepPatch_Neighbours_DoNotBurnOneSpot()
        {
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                for (var i = 1; i < RustField.CreepPatches; i++)
                {
                    Assert.Greater(Flat(RustField.CreepPatch(r, i) - RustField.CreepPatch(r, i - 1)), PatchRadius * 1.5f, "creep patches " + (i - 1) + " and " + i + " of region " + r + " overlap");
                }
            }
        }

        [Test]
        public void CreepPatch_BurnedBesideALivingMouth_RegrowsWithinTwelveSeconds()
        {
            var grid = new RustGrid(WorldLayout.PlayArea, 256, RustGrowthSettings.Default);
            grid.Take(new Vector2(WorldLayout.Camp.x, WorldLayout.Camp.z), WorldLayout.CampRadius);
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                var mouth = WorldLayout.MouthPosition(r);
                grid.AddMouth(mouth.x, mouth.z, WorldLayout.MouthRadius(r));
            }
            var patch = RustField.CreepPatch(1, 1);
            grid.BurnPatch(patch.x, patch.z, PatchRadius);
            var time = 0f;
            Advance(grid, ref time, 0.5f);
            Assert.AreEqual(0, Count(grid, patch, PatchRadius - 0.6f, false), "the burn left rust in its core");
            Advance(grid, ref time, 11.5f);
            var young = Count(grid, patch, PatchRadius + 0.3f, true);
            Assert.Greater(grid.GrowingCount, 0, "nothing grows back twelve seconds after the burn");
            Assert.Greater(young, 30, "the growth front never reached the burned ground");
        }

        private static void Advance(RustGrid grid, ref float time, float seconds)
        {
            var end = time + seconds;
            while (time < end)
            {
                time += TickSeconds;
                grid.AdvanceRings(TickSeconds);
                grid.Tick(TickSeconds, time);
                grid.ClearFlakes();
            }
        }

        private static int Count(RustGrid grid, Vector3 center, float radius, bool youth)
        {
            var count = 0;
            var squared = radius * radius;
            for (var z = 0; z < grid.Height; z++)
            {
                var dz = grid.MinZ + (z + 0.5f) * grid.CellSize - center.z;
                if (dz * dz > squared)
                {
                    continue;
                }
                for (var x = 0; x < grid.Width; x++)
                {
                    var dx = grid.MinX + (x + 0.5f) * grid.CellSize - center.x;
                    if (dx * dx + dz * dz > squared)
                    {
                        continue;
                    }
                    var cell = z * grid.Width + x;
                    if (youth ? grid.YouthByte(cell) > 0 : grid.RustByte(cell) >= RustGrid.SolidValue)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        private static float Flat(Vector3 offset)
        {
            offset.y = 0f;
            return offset.magnitude;
        }
    }
}
