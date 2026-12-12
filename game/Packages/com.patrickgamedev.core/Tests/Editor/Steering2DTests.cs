using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class Steering2DTests
    {
        private readonly int[] _buffer = new int[16];

        [Test]
        public void Separation_NeighborInsideSpacing_ReturnsHalfTheOverlapAway()
        {
            var hash = new SpatialHash2D(1f);
            var self = hash.Insert(Vector2.zero);
            hash.Insert(new Vector2(0.5f, 0f));
            var push = Steering2D.Separation(hash, self, Vector2.zero, 1f, _buffer);
            Assert.AreEqual(-0.25f, push.x, 0.0001f);
            Assert.AreEqual(0f, push.y, 0.0001f);
        }

        [Test]
        public void Separation_NoNeighborInsideRadius_ReturnsZero()
        {
            var hash = new SpatialHash2D(1f);
            var self = hash.Insert(Vector2.zero);
            hash.Insert(new Vector2(3f, 0f));
            Assert.AreEqual(Vector2.zero, Steering2D.Separation(hash, self, Vector2.zero, 1f, _buffer));
        }

        [Test]
        public void Separation_CoincidentPair_PushesInOppositeDirections()
        {
            var hash = new SpatialHash2D(1f);
            var a = hash.Insert(new Vector2(2f, 2f));
            var b = hash.Insert(new Vector2(2f, 2f));
            var pushA = Steering2D.Separation(hash, a, new Vector2(2f, 2f), 1f, _buffer);
            var pushB = Steering2D.Separation(hash, b, new Vector2(2f, 2f), 1f, _buffer);
            Assert.AreEqual(0.5f, pushA.magnitude, 0.0001f);
            Assert.AreEqual(0f, (pushA + pushB).magnitude, 0.0001f);
        }

        [Test]
        public void Separation_DisabledNeighbor_IsIgnored()
        {
            var hash = new SpatialHash2D(1f);
            var self = hash.Insert(Vector2.zero);
            var other = hash.Insert(new Vector2(0.5f, 0f));
            hash.Disable(other);
            Assert.AreEqual(Vector2.zero, Steering2D.Separation(hash, self, Vector2.zero, 1f, _buffer));
        }
    }
}
