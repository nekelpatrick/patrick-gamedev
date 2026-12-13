using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class WorldRulesTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _made)
            {
                Object.DestroyImmediate(item);
            }
            _made.Clear();
        }

        [Test]
        public void Obstacles_Disabled_StopBlocking()
        {
            var set = new ObstacleSet(new Bounds(Vector3.zero, Vector3.one * 100f));
            set.Add(Vector3.zero, 1.5f);
            set.Add(new Vector3(10f, 0f, 0f), 1.5f);
            Assert.IsTrue(set.Blocked(new Vector3(0.3f, 0f, 0f), 0.4f));
            set.Disable(0, 1);
            Assert.IsFalse(set.Blocked(new Vector3(0.3f, 0f, 0f), 0.4f), "a disabled obstacle still blocks within the margin");
            Assert.IsTrue(set.Blocked(new Vector3(10.3f, 0f, 0f), 0.4f), "disabling one obstacle freed another");
            set.Enable(0, 1, new[] { 1.5f });
            Assert.IsTrue(set.Blocked(new Vector3(0.3f, 0f, 0f), 0.4f), "an enabled obstacle does not block again");
        }

        [Test]
        public void ChunkPool_ActiveAtCursor_TakesTheNextFreeSlot()
        {
            var pool = MakePool(4);
            pool[1].Active = true;
            pool[2].Active = true;
            Assert.AreEqual(3, PropChunk.FreeSlot(pool, 1));
            Assert.AreEqual(0, PropChunk.FreeSlot(pool, 0));
            pool[3].Active = true;
            Assert.AreEqual(0, PropChunk.FreeSlot(pool, 1), "the search did not wrap around to the free slot");
        }

        [Test]
        public void ChunkPool_AllActive_RecyclesTheCursorSlot()
        {
            var pool = MakePool(3);
            for (var i = 0; i < pool.Length; i++)
            {
                pool[i].Active = true;
            }
            Assert.AreEqual(2, PropChunk.FreeSlot(pool, 2));
            Assert.AreEqual(1, PropChunk.FreeSlot(pool, 4));
        }

        [Test]
        public void SpawnRing_BlockedMouthCore_StepsOutUntilClear()
        {
            var set = new ObstacleSet(new Bounds(Vector3.zero, Vector3.one * 100f));
            var radius = WorldLayout.MouthRadius(2);
            set.Add(Vector3.zero, radius * 1.3f);
            var first = SpawnRing.Spot(Vector2.zero, radius, Vector2.right, 0f, 0);
            Assert.IsTrue(set.Blocked(new Vector3(first.x, 0f, first.y), SpawnRing.Clearance));
            var last = SpawnRing.Spot(Vector2.zero, radius, Vector2.right, 0f, SpawnRing.Tries - 1);
            Assert.IsFalse(set.Blocked(new Vector3(last.x, 0f, last.y), SpawnRing.Clearance), "the last try still lands inside the mouth");
        }

        [Test]
        public void SpawnRing_FirstTry_StaysOnTheMouthRing()
        {
            var near = SpawnRing.Spot(new Vector2(2f, 3f), 4f, Vector2.up, 0f, 0);
            var far = SpawnRing.Spot(new Vector2(2f, 3f), 4f, Vector2.up, 1f, 0);
            Assert.AreEqual(3f + 4f * 0.85f, near.y, 1e-4f);
            Assert.AreEqual(3f + 4f * 1.2f, far.y, 1e-4f);
            Assert.AreEqual(2f, near.x, 1e-4f);
        }

        [Test]
        public void Survivor_PropBetweenHimAndTheCamera_HidesTheSpot()
        {
            Assert.IsTrue(SurvivorRescue.Hidden(0.4f, 3f, 0.5f, 6f, 1.8f), "a gibbet right in front of him does not hide him");
            Assert.IsFalse(SurvivorRescue.Hidden(0.4f, -2f, 0.5f, 6f, 1.8f), "a prop behind him hides him");
            Assert.IsFalse(SurvivorRescue.Hidden(0.4f, 7f, 0.5f, 6f, 1.8f), "a prop far toward the camera hides him");
            Assert.IsFalse(SurvivorRescue.Hidden(3f, 3f, 0.5f, 6f, 1.8f), "a prop off to the side hides him");
        }

        [Test]
        public void Lens_CleanseBurning_StopsTheApertureDownWithinRange()
        {
            Assert.AreEqual(2f, DemoLighting.CalmAperture(2f, 0f, 3.5f), 1e-4f);
            Assert.AreEqual(7f, DemoLighting.CalmAperture(2f, 1f, 3.5f), 1e-4f);
            Assert.AreEqual(4.5f, DemoLighting.CalmAperture(2f, 0.5f, 3.5f), 1e-4f);
            Assert.AreEqual(32f, DemoLighting.CalmAperture(20f, 1f, 3.5f), 1e-4f);
            Assert.AreEqual(2f, DemoLighting.CalmAperture(2f, 1f, 0.5f), 1e-4f, "a scale under one opens the lens");
            Assert.AreEqual(7f, DemoLighting.CalmAperture(2f, 3f, 3.5f), 1e-4f, "calm above one overshoots");
        }

        private PropChunk[] MakePool(int count)
        {
            var pool = new PropChunk[count];
            for (var i = 0; i < count; i++)
            {
                var host = new GameObject("Chunk " + i);
                _made.Add(host);
                pool[i] = new PropChunk(host, null, null, 1f);
            }
            return pool;
        }
    }
}
