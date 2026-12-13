using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class Arc2DTests
    {
        [Test]
        public void Contains_StraightAheadInsideReach_IsTrueAndReportsTheDistance()
        {
            var arc = new Arc2D(Vector2.zero, Vector2.right, 1.5f, 130f, 0.3f);
            Assert.IsTrue(arc.Contains(new Vector2(1.2f, 0f), out var distanceSqr));
            Assert.AreEqual(1.44f, distanceSqr, 0.0001f);
        }

        [Test]
        public void Contains_PastTheReach_IsFalse()
        {
            var arc = new Arc2D(Vector2.zero, Vector2.right, 1.5f, 130f, 0.3f);
            Assert.IsFalse(arc.Contains(new Vector2(1.51f, 0f)));
        }

        [Test]
        public void Contains_JustInsideAndJustOutsideTheHalfAngle_SplitsAtTheEdge()
        {
            var arc = new Arc2D(Vector2.zero, Vector2.right, 2f, 130f, 0f);
            Assert.IsTrue(arc.Contains(Direction(64f)));
            Assert.IsFalse(arc.Contains(Direction(66f)));
            Assert.IsTrue(arc.Contains(Direction(-64f)));
            Assert.IsFalse(arc.Contains(Direction(-66f)));
        }

        [Test]
        public void Contains_BehindTheOriginInsideTheInnerRadius_IsTrue()
        {
            var arc = new Arc2D(new Vector2(3f, 3f), Vector2.right, 1.5f, 130f, 0.3f);
            Assert.IsTrue(arc.Contains(new Vector2(2.8f, 3f)));
            Assert.IsFalse(arc.Contains(new Vector2(2.5f, 3f)));
        }

        [Test]
        public void Constructor_FacingNotNormalized_GivesTheSameAnswers()
        {
            var unit = new Arc2D(Vector2.zero, Vector2.up, 1.5f, 90f, 0f);
            var scaled = new Arc2D(Vector2.zero, Vector2.up * 7f, 1.5f, 90f, 0f);
            var point = new Vector2(0.5f, 0.6f);
            Assert.AreEqual(unit.Contains(point), scaled.Contains(point));
            Assert.AreEqual(Vector2.up, scaled.Facing);
        }

        [Test]
        public void Constructor_ZeroFacing_FacesRight()
        {
            var arc = new Arc2D(Vector2.zero, Vector2.zero, 1.5f, 90f, 0f);
            Assert.AreEqual(Vector2.right, arc.Facing);
            Assert.IsTrue(arc.Contains(new Vector2(1f, 0f)));
            Assert.IsFalse(arc.Contains(new Vector2(-1f, 0f)));
        }

        [Test]
        public void Contains_FullCircle_AcceptsEveryDirectionInsideReach()
        {
            var arc = new Arc2D(Vector2.zero, Vector2.right, 1f, 360f, 0f);
            Assert.IsTrue(arc.Contains(new Vector2(-0.5f, 0f)));
            Assert.IsTrue(arc.Contains(new Vector2(0f, -0.5f)));
        }

        [Test]
        public void Contains_NaNOrNegativeReach_HitsNothingAwayFromTheOrigin()
        {
            Assert.IsFalse(new Arc2D(Vector2.zero, Vector2.right, float.NaN, 90f, 0f).Contains(new Vector2(1f, 0f)));
            Assert.IsFalse(new Arc2D(Vector2.zero, Vector2.right, -2f, 90f, 0f).Contains(new Vector2(1f, 0f)));
            Assert.IsFalse(new Arc2D(Vector2.zero, Vector2.right, -2f, 90f, -2f).Contains(new Vector2(-1f, 0f)));
        }

        [Test]
        public void Contains_NaNInnerOrArc_ActsAsZero()
        {
            var arc = new Arc2D(Vector2.zero, Vector2.right, 2f, float.NaN, float.NaN);
            Assert.IsTrue(arc.Contains(new Vector2(1f, 0f)));
            Assert.IsFalse(arc.Contains(new Vector2(0f, 1f)));
            Assert.IsFalse(arc.Contains(new Vector2(-0.1f, 0f)));
        }

        private static Vector2 Direction(float degrees)
        {
            var radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
