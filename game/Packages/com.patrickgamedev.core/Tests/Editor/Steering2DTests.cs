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

        [Test]
        public void Separation_EqualMasses_SplitsTheOverlapEvenly()
        {
            var push = Weighted(new Vector2(0.6f, 0f), 1f, 1f, float.NegativeInfinity);
            Assert.AreEqual(-0.2f, push.x, 0.0001f);
            Assert.AreEqual(0f, push.y, 0.0001f);
        }

        [Test]
        public void Separation_HeavierNeighbor_PushesHarder()
        {
            var push = Weighted(new Vector2(0.6f, 0f), 1f, 3f, float.NegativeInfinity);
            Assert.AreEqual(-0.3f, push.x, 0.0001f);
        }

        [Test]
        public void Separation_ZeroMasses_SplitsTheOverlapEvenly()
        {
            var push = Weighted(new Vector2(0.6f, 0f), 0f, 0f, float.NegativeInfinity);
            Assert.AreEqual(-0.2f, push.x, 0.0001f);
        }

        [Test]
        public void Separation_ImmovableNeighbor_TakesTheWholeOverlap()
        {
            var push = Weighted(new Vector2(0.6f, 0f), 1f, float.PositiveInfinity, float.NegativeInfinity);
            Assert.AreEqual(-0.4f, push.x, 0.0001f);
            Assert.AreEqual(0f, push.y, 0.0001f);
        }

        [Test]
        public void Separation_BothImmovable_SplitsTheOverlapEvenly()
        {
            var push = Weighted(new Vector2(0.6f, 0f), float.PositiveInfinity, float.PositiveInfinity, float.NegativeInfinity);
            Assert.AreEqual(-0.2f, push.x, 0.0001f);
        }

        [Test]
        public void Separation_NegativeRadii_NeverPullTowardTheNeighbor()
        {
            var hash = new SpatialHash2D(1f);
            var self = hash.Insert(Vector2.zero);
            hash.Insert(new Vector2(0.5f, 0f));
            var masses = new[] { 1f, 1f };
            var filter = new AcceptAbove(float.NegativeInfinity);
            var negativeSelf = Steering2D.Separation(hash, self, Vector2.zero, -1f, 1f, new[] { 0.2f, 0.2f }, masses, 2f, _buffer, ref filter);
            var negativeNeighbor = Steering2D.Separation(hash, self, Vector2.zero, 0.5f, 1f, new[] { 0.5f, -3f }, masses, 2f, _buffer, ref filter);
            Assert.AreEqual(Vector2.zero, negativeSelf);
            Assert.AreEqual(Vector2.zero, negativeNeighbor);
        }

        [Test]
        public void Separation_NeighborTheFilterRejects_IsIgnored()
        {
            Assert.AreEqual(Vector2.zero, Weighted(new Vector2(0.6f, 0f), 1f, 1f, 1f));
        }

        [Test]
        public void Separation_NeighborBeyondBothRadii_ReturnsZero()
        {
            Assert.AreEqual(Vector2.zero, Weighted(new Vector2(1.2f, 0f), 1f, 1f, float.NegativeInfinity));
        }

        [Test]
        public void Separation_SelfNotInTheHash_StillPushesAwayFromNeighbors()
        {
            var hash = new SpatialHash2D(1f);
            hash.Insert(new Vector2(0f, 0.6f));
            var filter = new AcceptAbove(float.NegativeInfinity);
            var push = Steering2D.Separation(hash, -1, Vector2.zero, 0.5f, 1f, new[] { 0.5f }, new[] { 1f }, 2f, _buffer, ref filter);
            Assert.AreEqual(0f, push.x, 0.0001f);
            Assert.AreEqual(-0.2f, push.y, 0.0001f);
        }

        [Test]
        public void Separation_CoincidentPairWithRadii_PushesInOppositeDirections()
        {
            var hash = new SpatialHash2D(1f);
            var a = hash.Insert(new Vector2(2f, 2f));
            var b = hash.Insert(new Vector2(2f, 2f));
            var radii = new[] { 0.5f, 0.5f };
            var masses = new[] { 1f, 1f };
            var filter = new AcceptAbove(float.NegativeInfinity);
            var pushA = Steering2D.Separation(hash, a, new Vector2(2f, 2f), 0.5f, 1f, radii, masses, 0.5f, _buffer, ref filter);
            var pushB = Steering2D.Separation(hash, b, new Vector2(2f, 2f), 0.5f, 1f, radii, masses, 0.5f, _buffer, ref filter);
            Assert.AreEqual(0.5f, pushA.magnitude, 0.0001f);
            Assert.AreEqual(0f, (pushA + pushB).magnitude, 0.0001f);
        }

        [Test]
        public void ArriveSpeed_InsideOrOnTheStopDistance_IsZero()
        {
            Assert.AreEqual(0f, Steering2D.ArriveSpeed(0.4f, 5f, 0.5f, 1f, 0.3f));
            Assert.AreEqual(0f, Steering2D.ArriveSpeed(0.5f, 5f, 0.5f, 1f, 0.3f));
            Assert.AreEqual(0f, Steering2D.ArriveSpeed(float.NaN, 5f, 0.5f, 1f, 0.3f));
        }

        [Test]
        public void ArriveSpeed_PastTheSlowDistance_IsFullSpeed()
        {
            Assert.AreEqual(5f, Steering2D.ArriveSpeed(3f, 5f, 0.5f, 1f, 0.3f), 0.0001f);
        }

        [Test]
        public void ArriveSpeed_HalfwayThroughTheSlowDistance_IsHalfSpeed()
        {
            Assert.AreEqual(2.5f, Steering2D.ArriveSpeed(1f, 5f, 0.5f, 1f, 0.3f), 0.0001f);
        }

        [Test]
        public void ArriveSpeed_JustPastTheStop_IsTheMinimumShare()
        {
            Assert.AreEqual(1.5f, Steering2D.ArriveSpeed(0.55f, 5f, 0.5f, 1f, 0.3f), 0.0001f);
        }

        [Test]
        public void ArriveSpeed_ZeroSlowDistance_IsFullSpeedPastTheStop()
        {
            Assert.AreEqual(5f, Steering2D.ArriveSpeed(0.51f, 5f, 0.5f, 0f, 0f), 0.0001f);
        }

        [Test]
        public void Turn_SmallStep_TurnsTheExponentialShareOfTheAngle()
        {
            var turned = Steering2D.Turn(Vector2.right, Vector2.up, 10f, 0.05f);
            var angle = Mathf.PI * 0.5f * (1f - Mathf.Exp(-0.5f));
            Assert.AreEqual(Mathf.Cos(angle), turned.x, 0.0001f);
            Assert.AreEqual(Mathf.Sin(angle), turned.y, 0.0001f);
        }

        [Test]
        public void Turn_SameTimeInSmallerSteps_EndsAtTheSameHeading()
        {
            var once = Steering2D.Turn(Vector2.right, Vector2.up, 12f, 0.1f);
            var split = Vector2.right;
            for (var i = 0; i < 10; i++)
            {
                split = Steering2D.Turn(split, Vector2.up, 12f, 0.01f);
            }
            Assert.AreEqual(once.x, split.x, 0.0005f);
            Assert.AreEqual(once.y, split.y, 0.0005f);
            Assert.AreEqual(1f, split.magnitude, 0.0001f);
        }

        [Test]
        public void Turn_LongStep_EndsOnTheTarget()
        {
            var turned = Steering2D.Turn(Vector2.right, new Vector2(0f, 4f), 30f, 1f);
            Assert.AreEqual(0f, turned.x, 0.0001f);
            Assert.AreEqual(1f, turned.y, 0.0001f);
        }

        [Test]
        public void Turn_NearlyOpposite_SnapsToTheTarget()
        {
            var turned = Steering2D.Turn(Vector2.right, new Vector2(-1f, 0.1f), 1f, 0.01f);
            var expected = new Vector2(-1f, 0.1f).normalized;
            Assert.AreEqual(expected.x, turned.x, 0.0001f);
            Assert.AreEqual(expected.y, turned.y, 0.0001f);
        }

        [Test]
        public void Turn_ZeroTarget_KeepsTheFacing()
        {
            var facing = new Vector2(0.6f, 0.8f);
            Assert.AreEqual(facing, Steering2D.Turn(facing, Vector2.zero, 10f, 0.1f));
        }

        [Test]
        public void Turn_NegativeTime_DoesNotTurn()
        {
            var turned = Steering2D.Turn(Vector2.right, Vector2.up, 10f, -0.1f);
            Assert.AreEqual(1f, turned.x, 0.0001f);
            Assert.AreEqual(0f, turned.y, 0.0001f);
        }

        [Test]
        public void Turn_NoTimeOrRate_DoesNotSnapTowardTheBack()
        {
            var back = new Vector2(-1f, 0.1f);
            Assert.AreEqual(Vector2.right, Steering2D.Turn(Vector2.right, back, 10f, 0f));
            Assert.AreEqual(Vector2.right, Steering2D.Turn(Vector2.right, back, 10f, -0.1f));
            Assert.AreEqual(Vector2.right, Steering2D.Turn(Vector2.right, back, 0f, 0.1f));
        }

        [Test]
        public void Confine_InsideTheBounds_LeavesPositionAndVelocity()
        {
            var velocity = new Vector2(3f, -2f);
            var position = Steering2D.Confine(new Vector2(1f, 1f), Vector2.zero, new Vector2(5f, 5f), ref velocity);
            Assert.AreEqual(new Vector2(1f, 1f), position);
            Assert.AreEqual(new Vector2(3f, -2f), velocity);
        }

        [Test]
        public void Confine_OnTheEdge_KeepsTheVelocity()
        {
            var velocity = new Vector2(1f, 1f);
            var position = Steering2D.Confine(new Vector2(5f, 0f), Vector2.zero, new Vector2(5f, 5f), ref velocity);
            Assert.AreEqual(new Vector2(5f, 0f), position);
            Assert.AreEqual(new Vector2(1f, 1f), velocity);
        }

        [Test]
        public void Confine_PastTheRightEdge_ClampsAndStopsOnlyX()
        {
            var velocity = new Vector2(3f, -2f);
            var position = Steering2D.Confine(new Vector2(7f, 1f), Vector2.zero, new Vector2(5f, 5f), ref velocity);
            Assert.AreEqual(new Vector2(5f, 1f), position);
            Assert.AreEqual(new Vector2(0f, -2f), velocity);
        }

        [Test]
        public void Confine_SwappedCorners_StillConfines()
        {
            var velocity = Vector2.one;
            var position = Steering2D.Confine(new Vector2(-1f, 9f), new Vector2(5f, 5f), Vector2.zero, ref velocity);
            Assert.AreEqual(new Vector2(0f, 5f), position);
            Assert.AreEqual(Vector2.zero, velocity);
        }

        private Vector2 Weighted(Vector2 neighbor, float selfMass, float neighborMass, float minY)
        {
            var hash = new SpatialHash2D(1f);
            var self = hash.Insert(Vector2.zero);
            hash.Insert(neighbor);
            var radii = new[] { 0.5f, 0.5f };
            var masses = new[] { selfMass, neighborMass };
            var filter = new AcceptAbove(minY);
            return Steering2D.Separation(hash, self, Vector2.zero, 0.5f, selfMass, radii, masses, 2f, _buffer, ref filter);
        }
    }
}
