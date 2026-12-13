using System;
using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class CircleObstacles2DTests
    {
        [Test]
        public void Add_ZeroNegativeOrNaNRadius_IsRejected()
        {
            var obstacles = new CircleObstacles2D();
            Assert.IsFalse(obstacles.Add(Vector2.zero, 0f));
            Assert.IsFalse(obstacles.Add(Vector2.zero, -1f));
            Assert.IsFalse(obstacles.Add(Vector2.zero, float.NaN));
            Assert.IsFalse(obstacles.Add(Vector2.zero, float.PositiveInfinity));
            Assert.IsFalse(obstacles.Add(new Vector2(float.NaN, 0f), 1f));
            Assert.AreEqual(0, obstacles.Count);
        }

        [Test]
        public void Add_PastCapacity_Grows()
        {
            var obstacles = new CircleObstacles2D(1);
            obstacles.Add(new Vector2(1f, 0f), 0.5f);
            obstacles.Add(new Vector2(2f, 0f), 0.6f);
            obstacles.Add(new Vector2(3f, 0f), 0.7f);
            Assert.AreEqual(3, obstacles.Count);
            obstacles.Get(2, out var center, out var radius);
            Assert.AreEqual(new Vector2(3f, 0f), center);
            Assert.AreEqual(0.7f, radius);
        }

        [Test]
        public void Constructor_ZeroOrNegativeCapacity_StillAccepts()
        {
            var negative = new CircleObstacles2D(-5);
            var zero = new CircleObstacles2D(0);
            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(negative.Add(new Vector2(i, 0f), 1f));
                Assert.IsTrue(zero.Add(new Vector2(i, 0f), 1f));
            }
            Assert.AreEqual(3, negative.Count);
            Assert.AreEqual(3, zero.Count);
        }

        [Test]
        public void AddLine_ZeroLength_AddsOneCircle()
        {
            var obstacles = new CircleObstacles2D();
            Assert.AreEqual(1, obstacles.AddLine(Vector2.one, Vector2.one, 0.5f, 1f));
            Assert.AreEqual(1, obstacles.Count);
        }

        [Test]
        public void AddLine_WholeSteps_PlacesCirclesAtBothEndsAndBetween()
        {
            var obstacles = new CircleObstacles2D();
            Assert.AreEqual(4, obstacles.AddLine(Vector2.zero, new Vector2(3f, 0f), 0.4f, 1f));
            for (var i = 0; i < 4; i++)
            {
                obstacles.Get(i, out var center, out var radius);
                Assert.AreEqual(i, center.x, 0.0001f);
                Assert.AreEqual(0.4f, radius);
            }
        }

        [Test]
        public void AddLine_LengthNotAMultiple_KeepsEveryGapWithinTheSpacing()
        {
            var obstacles = new CircleObstacles2D();
            Assert.AreEqual(4, obstacles.AddLine(Vector2.zero, new Vector2(0f, 2.5f), 0.4f, 1f));
            obstacles.Get(0, out var first, out _);
            obstacles.Get(3, out var last, out _);
            Assert.AreEqual(0f, first.y, 0.0001f);
            Assert.AreEqual(2.5f, last.y, 0.0001f);
            for (var i = 1; i < obstacles.Count; i++)
            {
                obstacles.Get(i - 1, out var previous, out _);
                obstacles.Get(i, out var next, out _);
                Assert.AreEqual(2.5f / 3f, Vector2.Distance(previous, next), 0.0001f);
            }
        }

        [Test]
        public void AddLine_ZeroRadius_AddsNothing()
        {
            var obstacles = new CircleObstacles2D();
            Assert.AreEqual(0, obstacles.AddLine(Vector2.zero, Vector2.one, 0f, 0.5f));
            Assert.AreEqual(0, obstacles.Count);
        }

        [Test]
        public void AddLine_ZeroNegativeOrNonFiniteSpacing_Throws()
        {
            var obstacles = new CircleObstacles2D();
            Assert.Throws<ArgumentOutOfRangeException>(() => obstacles.AddLine(Vector2.zero, Vector2.one, 1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => obstacles.AddLine(Vector2.zero, Vector2.one, 1f, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => obstacles.AddLine(Vector2.zero, Vector2.one, 1f, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => obstacles.AddLine(Vector2.zero, Vector2.one, 1f, float.NaN));
            Assert.AreEqual(0, obstacles.Count);
        }

        [Test]
        public void AddLine_NonFiniteEndpoint_AddsNothing()
        {
            var obstacles = new CircleObstacles2D();
            Assert.AreEqual(0, obstacles.AddLine(new Vector2(float.NaN, 0f), Vector2.one, 0.5f, 1f));
            Assert.AreEqual(0, obstacles.AddLine(Vector2.zero, new Vector2(float.PositiveInfinity, 0f), 0.5f, 1f));
            Assert.AreEqual(0, obstacles.Count);
        }

        [Test]
        public void AddLine_TooManyCirclesForTheSpacing_Throws()
        {
            var obstacles = new CircleObstacles2D();
            Assert.Throws<ArgumentOutOfRangeException>(() => obstacles.AddLine(Vector2.zero, new Vector2(1000f, 0f), 0.5f, 0.001f));
            Assert.Throws<ArgumentOutOfRangeException>(() => obstacles.AddLine(new Vector2(-3e38f, 0f), new Vector2(3e38f, 0f), 0.5f, 1f));
            Assert.AreEqual(0, obstacles.Count);
        }

        [Test]
        public void Get_IndexOutOfRange_Throws()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => obstacles.Get(1, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => obstacles.Get(-1, out _, out _));
        }

        [Test]
        public void Clear_AfterAdds_EmptiesTheSet()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            obstacles.Clear();
            Assert.AreEqual(0, obstacles.Count);
            Assert.AreEqual(new Vector2(0.2f, 0f), obstacles.PushOut(new Vector2(0.2f, 0f), 0.5f));
        }

        [Test]
        public void PushOut_InsideACircle_MovesOutToTheRim()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            var pushed = obstacles.PushOut(new Vector2(0.5f, 0f), 0.5f);
            Assert.AreEqual(1.5f, pushed.x, 0.0001f);
            Assert.AreEqual(0f, pushed.y, 0.0001f);
        }

        [Test]
        public void PushOut_Outside_IsUnchanged()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            var position = new Vector2(0f, 1.6f);
            Assert.AreEqual(position, obstacles.PushOut(position, 0.5f));
        }

        [Test]
        public void PushOut_OnTheCenter_PushesAlongPositiveX()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(2f, 2f), 1f);
            var pushed = obstacles.PushOut(new Vector2(2f, 2f), 0.25f);
            Assert.AreEqual(3.25f, pushed.x, 0.0001f);
            Assert.AreEqual(2f, pushed.y, 0.0001f);
        }

        [Test]
        public void PushOut_NegativeBodyRadius_CountsAsAPoint()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            var pushed = obstacles.PushOut(new Vector2(0f, 0.5f), -3f);
            Assert.AreEqual(0f, pushed.x, 0.0001f);
            Assert.AreEqual(1f, pushed.y, 0.0001f);
        }

        [Test]
        public void PushOut_VelocityIntoTheCircle_ReflectsByTheBounce()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            var velocity = new Vector2(-2f, 1f);
            obstacles.PushOut(new Vector2(0.5f, 0f), 0.5f, ref velocity, 0.5f);
            Assert.AreEqual(1f, velocity.x, 0.0001f);
            Assert.AreEqual(1f, velocity.y, 0.0001f);
        }

        [Test]
        public void PushOut_NegativeBounce_SlidesAlongTheRim()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            var velocity = new Vector2(-2f, 1f);
            obstacles.PushOut(new Vector2(0.5f, 0f), 0.5f, ref velocity, -3f);
            Assert.AreEqual(0f, velocity.x, 0.0001f);
            Assert.AreEqual(1f, velocity.y, 0.0001f);
        }

        [Test]
        public void PushOut_NaNRadiusAndBounce_ActAsZero()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            var velocity = new Vector2(-2f, 1f);
            var pushed = obstacles.PushOut(new Vector2(0.5f, 0f), float.NaN, ref velocity, float.NaN);
            Assert.AreEqual(1f, pushed.x, 0.0001f);
            Assert.AreEqual(0f, pushed.y, 0.0001f);
            Assert.AreEqual(0f, velocity.x, 0.0001f);
            Assert.AreEqual(1f, velocity.y, 0.0001f);
        }

        [Test]
        public void PushOut_DeepInsideTwoOverlappingCircles_EndsOutsideBoth()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            obstacles.Add(new Vector2(1.2f, 0f), 1f);
            var pushed = obstacles.PushOut(new Vector2(0.5f, 0.01f), 0f);
            Assert.GreaterOrEqual(pushed.magnitude, 0.999f);
            Assert.GreaterOrEqual(Vector2.Distance(pushed, new Vector2(1.2f, 0f)), 0.999f);
        }

        [Test]
        public void PushOut_VelocityAwayFromTheCircle_IsKept()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            var velocity = new Vector2(3f, -1f);
            obstacles.PushOut(new Vector2(0.5f, 0f), 0.5f, ref velocity, 0.5f);
            Assert.AreEqual(new Vector2(3f, -1f), velocity);
        }

        [Test]
        public void Steer_NoObstacles_ReturnsTheDirectionAtUnitLength()
        {
            var obstacles = new CircleObstacles2D();
            var steered = obstacles.Steer(Vector2.zero, new Vector2(3f, 0f), 0.5f, 0.2f, 2f, 2f);
            Assert.AreEqual(1f, steered.x, 0.0001f);
            Assert.AreEqual(0f, steered.y, 0.0001f);
        }

        [Test]
        public void Steer_ZeroDirection_ReturnsZero()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(1f, 0f), 1f);
            Assert.AreEqual(Vector2.zero, obstacles.Steer(Vector2.zero, Vector2.zero, 0.5f, 0.2f, 2f, 2f));
        }

        [Test]
        public void Steer_ObstacleDeadAhead_TurnsLeftAtUnitLength()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(2f, 0f), 1f);
            var steered = obstacles.Steer(Vector2.zero, Vector2.right, 0.5f, 0.2f, 2f, 2f);
            Assert.Greater(steered.y, 0f);
            Assert.AreEqual(1f, steered.magnitude, 0.0001f);
        }

        [Test]
        public void Steer_ObstacleAheadOnTheRight_TurnsLeft()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(2f, -0.5f), 1f);
            Assert.Greater(obstacles.Steer(Vector2.zero, Vector2.right, 0.5f, 0.2f, 2f, 2f).y, 0f);
        }

        [Test]
        public void Steer_ObstacleAheadOnTheLeft_TurnsRight()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(2f, 0.5f), 1f);
            Assert.Less(obstacles.Steer(Vector2.zero, Vector2.right, 0.5f, 0.2f, 2f, 2f).y, 0f);
        }

        [Test]
        public void Steer_StrongerStrength_TurnsHarder()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(2f, -0.5f), 1f);
            var gentle = obstacles.Steer(Vector2.zero, Vector2.right, 0.5f, 0.2f, 2f, 1f);
            var hard = obstacles.Steer(Vector2.zero, Vector2.right, 0.5f, 0.2f, 2f, 4f);
            Assert.Greater(hard.y, gentle.y);
        }

        [Test]
        public void Steer_ObstacleBehind_IsIgnored()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(-2f, 0f), 1f);
            var steered = obstacles.Steer(Vector2.zero, Vector2.right, 0.5f, 0.2f, 2f, 2f);
            Assert.AreEqual(1f, steered.x, 0.0001f);
            Assert.AreEqual(0f, steered.y, 0.0001f);
        }

        [Test]
        public void Steer_ObstacleBeyondTheLookAhead_IsIgnored()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(4f, 0f), 1f);
            var steered = obstacles.Steer(Vector2.zero, Vector2.right, 0.5f, 0.2f, 2f, 2f);
            Assert.AreEqual(1f, steered.x, 0.0001f);
            Assert.AreEqual(0f, steered.y, 0.0001f);
        }

        [Test]
        public void Steer_ObstacleWideOfThePath_IsIgnored()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(2f, 3f), 1f);
            var steered = obstacles.Steer(Vector2.zero, Vector2.right, 0.5f, 0.2f, 2f, 2f);
            Assert.AreEqual(1f, steered.x, 0.0001f);
            Assert.AreEqual(0f, steered.y, 0.0001f);
        }

        [Test]
        public void PushOut_CrotchOfTwoBarelyOverlappingCircles_EndsOnTheirMeetingPoint()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            obstacles.Add(new Vector2(1.8f, 0f), 1f);
            for (var step = 0; step < 3; step++)
            {
                var pushed = obstacles.PushOut(new Vector2(0.9f, step * 0.05f), 0f);
                Assert.GreaterOrEqual(pushed.magnitude, 0.999f, "inside the first circle from height " + step * 0.05f);
                Assert.GreaterOrEqual(Vector2.Distance(pushed, new Vector2(1.8f, 0f)), 0.999f, "inside the second circle from height " + step * 0.05f);
                Assert.AreEqual(0.9f, pushed.x, 0.001f);
                Assert.AreEqual(Mathf.Sqrt(0.19f), Mathf.Abs(pushed.y), 0.001f);
            }
        }

        [Test]
        public void PushOut_BodyInsideALineOfCircles_EndsClearOfEveryCircle()
        {
            var obstacles = new CircleObstacles2D();
            Assert.AreEqual(4, obstacles.AddLine(Vector2.zero, new Vector2(6f, 0f), 1f, 2f));
            var pushed = obstacles.PushOut(new Vector2(3f, 0.05f), 0.2f);
            Assert.IsTrue(obstacles.IsClear(pushed, 0.2f), "still inside at " + pushed);
            Assert.AreEqual(3f, pushed.x, 0.001f);
            Assert.AreEqual(Mathf.Sqrt(0.44f), pushed.y, 0.001f);
        }

        [Test]
        public void IsClear_PointInsideOrOutsideTheReach_AnswersByTheBodyRadius()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(Vector2.zero, 1f);
            Assert.IsFalse(obstacles.IsClear(new Vector2(0.5f, 0f), 0f));
            Assert.IsTrue(obstacles.IsClear(new Vector2(1.2f, 0f), 0f));
            Assert.IsFalse(obstacles.IsClear(new Vector2(1.2f, 0f), 0.5f));
            Assert.IsTrue(obstacles.IsClear(new Vector2(1f, 0f), float.NaN));
        }

        [Test]
        public void Steer_TwoCirclesClosingThePathSymmetrically_TurnsToOneSide()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(2f, 0.4f), 0.5f);
            obstacles.Add(new Vector2(2f, -0.4f), 0.5f);
            var steered = obstacles.Steer(Vector2.zero, Vector2.right, 0.3f, 0.2f, 2f, 2f);
            Assert.Greater(steered.y, 0.3f, "the pushes cancelled and the body heads straight into the pair");
            Assert.AreEqual(1f, steered.magnitude, 0.0001f);
        }

        [TestCase(0.41f, 1f)]
        [TestCase(-0.41f, -1f)]
        public void Steer_TwoCirclesClosingThePathNearlySymmetrically_TurnsTheWayTheNetPushLeans(float upperY, float side)
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(2f, upperY), 0.5f);
            obstacles.Add(new Vector2(2f, -upperY + 0.02f * side), 0.5f);
            var steered = obstacles.Steer(Vector2.zero, Vector2.right, 0.3f, 0.2f, 2f, 2f);
            Assert.Greater(steered.y * side, 0.3f);
        }

        [Test]
        public void Steer_SymmetricGapTheBodyFits_KeepsTheHeading()
        {
            var obstacles = new CircleObstacles2D();
            obstacles.Add(new Vector2(2f, 1f), 0.5f);
            obstacles.Add(new Vector2(2f, -1f), 0.5f);
            var steered = obstacles.Steer(Vector2.zero, Vector2.right, 0.3f, 0.3f, 2f, 2f);
            Assert.AreEqual(1f, steered.x, 0.0001f);
            Assert.AreEqual(0f, steered.y, 0.0001f);
        }
    }
}
