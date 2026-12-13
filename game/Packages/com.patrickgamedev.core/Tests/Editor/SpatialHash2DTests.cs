using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class SpatialHash2DTests
    {
        [Test]
        public void Query_RandomPoints_MatchesBruteForceWithoutDuplicates()
        {
            var random = new SeededRandom(7);
            var hash = new SpatialHash2D(2f, 6, 16);
            var points = new List<Vector2>();
            for (var i = 0; i < 600; i++)
            {
                var point = new Vector2(random.Range(-40f, 40f), random.Range(-40f, 40f));
                points.Add(point);
                hash.Insert(point);
            }
            var results = new int[600];
            for (var probe = 0; probe < 50; probe++)
            {
                var center = new Vector2(random.Range(-40f, 40f), random.Range(-40f, 40f));
                var radius = random.Range(0.5f, 9f);
                var found = hash.Query(center, radius, results);
                var expected = 0;
                for (var i = 0; i < points.Count; i++)
                {
                    if ((points[i] - center).sqrMagnitude <= radius * radius)
                    {
                        expected++;
                    }
                }
                Assert.AreEqual(expected, found, "query count at probe " + probe);
                var seen = new HashSet<int>();
                for (var i = 0; i < found; i++)
                {
                    Assert.IsTrue(seen.Add(results[i]), "duplicate index " + results[i]);
                }
            }
        }

        [Test]
        public void Clear_ManyBuckets_ResetsOnlyTheBucketsItUsedAndFindsNothingAfter()
        {
            var hash = new SpatialHash2D(1f, 20, 16);
            hash.Insert(new Vector2(0.5f, 0.5f));
            hash.Insert(new Vector2(0.6f, 0.4f));
            hash.Insert(new Vector2(30.5f, -12.5f));
            Assert.AreEqual(2, hash.TouchedBuckets);
            hash.Clear();
            Assert.AreEqual(0, hash.TouchedBuckets);
            var results = new int[8];
            Assert.AreEqual(0, hash.Query(new Vector2(0.5f, 0.5f), 1f, results));
            Assert.AreEqual(0, hash.Query(new Vector2(30.5f, -12.5f), 1f, results));
            hash.Insert(new Vector2(30.4f, -12.4f));
            Assert.AreEqual(1, hash.Query(new Vector2(30.5f, -12.5f), 1f, results));
            Assert.AreEqual(0, results[0]);
        }

        [Test]
        public void Clear_PastTheStartingCapacity_StillEmptiesEveryBucket()
        {
            var hash = new SpatialHash2D(1f, 8, 16);
            for (var i = 0; i < 100; i++)
            {
                hash.Insert(new Vector2(i * 1.5f, -i * 0.7f));
            }
            hash.Clear();
            var results = new int[128];
            Assert.AreEqual(0, hash.Query(Vector2.zero, 500f, results));
            Assert.AreEqual(-1, hash.Nearest(new Vector2(10f, -5f), 3f));
        }

        [Test]
        public void Nearest_RandomPoints_MatchesBruteForce()
        {
            var random = new SeededRandom(11);
            var hash = new SpatialHash2D(3f);
            var points = new List<Vector2>();
            for (var i = 0; i < 300; i++)
            {
                var point = new Vector2(random.Range(-30f, 30f), random.Range(-30f, 30f));
                points.Add(point);
                hash.Insert(point);
            }
            for (var probe = 0; probe < 40; probe++)
            {
                var center = new Vector2(random.Range(-30f, 30f), random.Range(-30f, 30f));
                var best = -1;
                var bestSqr = 8f * 8f;
                for (var i = 0; i < points.Count; i++)
                {
                    var sqr = (points[i] - center).sqrMagnitude;
                    if (sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        best = i;
                    }
                }
                Assert.AreEqual(best, hash.Nearest(center, 8f), "nearest at probe " + probe);
            }
        }

        [Test]
        public void Query_HugeOrInfiniteRadius_ScansThePointsInsteadOfTheCells()
        {
            var hash = new SpatialHash2D(1f);
            hash.Insert(new Vector2(3f, 4f));
            hash.Insert(new Vector2(-900f, 20f));
            var disabled = hash.Insert(new Vector2(1f, 1f));
            hash.Disable(disabled);
            var results = new int[8];
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Assert.AreEqual(2, hash.Query(Vector2.zero, 10000f, results));
            Assert.AreEqual(2, hash.Query(Vector2.zero, float.PositiveInfinity, results));
            Assert.AreEqual(0, hash.Nearest(Vector2.zero, 1e9f));
            Assert.AreEqual(0, hash.Nearest(new Vector2(1f, 1f), float.PositiveInfinity));
            Assert.Less(watch.ElapsedMilliseconds, 500, "a wide query walked every cell of its square");
        }

        [Test]
        public void Query_NaNOrNegativeRadius_FindsNothing()
        {
            var hash = new SpatialHash2D(1f);
            hash.Insert(Vector2.zero);
            var results = new int[4];
            Assert.AreEqual(0, hash.Query(Vector2.zero, float.NaN, results));
            Assert.AreEqual(0, hash.Query(Vector2.zero, -1f, results));
            Assert.AreEqual(-1, hash.Nearest(Vector2.zero, float.NaN));
            Assert.AreEqual(-1, hash.Nearest(Vector2.zero, -1f));
        }

        [Test]
        public void Query_WideRadiusWithFewResultSlots_StopsAtTheBuffer()
        {
            var hash = new SpatialHash2D(1f);
            for (var i = 0; i < 10; i++)
            {
                hash.Insert(new Vector2(i, 0f));
            }
            var results = new int[3];
            Assert.AreEqual(3, hash.Query(Vector2.zero, 5000f, results));
        }

        [Test]
        public void Clear_AfterInserts_FindsNothing()
        {
            var hash = new SpatialHash2D(1f);
            hash.Insert(Vector2.zero);
            hash.Clear();
            Assert.AreEqual(0, hash.Count);
            Assert.AreEqual(-1, hash.Nearest(Vector2.zero, 5f));
        }

        [Test]
        public void Disable_InsertedPoint_SkippedByQueryAndNearest()
        {
            var hash = new SpatialHash2D(1f);
            var near = hash.Insert(new Vector2(0.2f, 0f));
            var far = hash.Insert(new Vector2(1.5f, 0f));
            hash.Disable(near);
            var results = new int[4];
            Assert.AreEqual(1, hash.Query(Vector2.zero, 2f, results));
            Assert.AreEqual(far, results[0]);
            Assert.AreEqual(far, hash.Nearest(Vector2.zero, 2f));
            Assert.IsTrue(hash.IsDisabled(near));
            Assert.IsFalse(hash.IsDisabled(far));
        }

        [Test]
        public void Insert_AfterClear_ReenablesReusedIndex()
        {
            var hash = new SpatialHash2D(1f);
            hash.Disable(hash.Insert(Vector2.zero));
            hash.Clear();
            var index = hash.Insert(Vector2.zero);
            Assert.IsFalse(hash.IsDisabled(index));
            Assert.AreEqual(index, hash.Nearest(Vector2.zero, 1f));
        }

        [Test]
        public void NearestFiltered_FilterRejectsTheClosest_ReturnsTheNearestAccepted()
        {
            var hash = new SpatialHash2D(1f);
            hash.Insert(new Vector2(0.3f, 0f));
            var above = hash.Insert(new Vector2(0f, 1.2f));
            hash.Insert(new Vector2(0f, 2.5f));
            var filter = new AcceptAbove(1f);
            Assert.AreEqual(above, hash.Nearest(Vector2.zero, 3f, ref filter));
        }

        [Test]
        public void NearestFiltered_FilterRejectsEveryPointOrThePointIsDisabled_ReturnsMinusOne()
        {
            var hash = new SpatialHash2D(1f);
            hash.Insert(new Vector2(0.3f, 0f));
            var high = hash.Insert(new Vector2(0f, 2f));
            hash.Disable(high);
            var filter = new AcceptAbove(1f);
            Assert.AreEqual(-1, hash.Nearest(Vector2.zero, 3f, ref filter));
        }

        [TestCase(1f)]
        [TestCase(10f)]
        public void Query_MoreMatchesThanTheBuffer_ReportsTruncated(float radius)
        {
            var hash = new SpatialHash2D(1f, 6, 16);
            hash.Insert(new Vector2(0.1f, 0f));
            hash.Insert(new Vector2(0.2f, 0f));
            hash.Insert(new Vector2(0.3f, 0f));
            Assert.AreEqual(2, hash.Query(Vector2.zero, radius, new int[2], out var truncated));
            Assert.IsTrue(truncated);
            Assert.AreEqual(3, hash.Query(Vector2.zero, radius, new int[3], out truncated));
            Assert.IsFalse(truncated, "an exact fit is not truncated");
            Assert.AreEqual(3, hash.Query(Vector2.zero, radius, new int[8], out truncated));
            Assert.IsFalse(truncated);
        }

        [Test]
        public void Nearest_PointExactlyAtTheRadius_IsFoundLikeQueryFindsIt()
        {
            var hash = new SpatialHash2D(1f);
            var edge = hash.Insert(new Vector2(3f, 4f));
            var results = new int[4];
            Assert.AreEqual(1, hash.Query(Vector2.zero, 5f, results));
            Assert.AreEqual(edge, hash.Nearest(Vector2.zero, 5f));
        }

        [Test]
        public void Nearest_WideRadiusWithThePointOnTheEdge_IsFound()
        {
            var hash = new SpatialHash2D(1f);
            var edge = hash.Insert(new Vector2(30f, 40f));
            Assert.AreEqual(edge, hash.Nearest(Vector2.zero, 50f));
        }

        [Test]
        public void Nearest_ZeroRadiusOnACoincidentPoint_FindsIt()
        {
            var hash = new SpatialHash2D(1f);
            var here = hash.Insert(new Vector2(2f, 2f));
            hash.Insert(new Vector2(2.5f, 2f));
            Assert.AreEqual(here, hash.Nearest(new Vector2(2f, 2f), 0f));
        }

        [Test]
        public void Nearest_EdgePointAndACloserPoint_ReturnsTheCloser()
        {
            var hash = new SpatialHash2D(1f);
            hash.Insert(new Vector2(3f, 4f));
            var closer = hash.Insert(new Vector2(1f, 0f));
            Assert.AreEqual(closer, hash.Nearest(Vector2.zero, 5f));
        }
    }
}
