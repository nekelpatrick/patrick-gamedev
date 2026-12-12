using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class ScreenEdgeTests
    {
        private static readonly Vector2 Half = new Vector2(8f, 5f);

        [Test]
        public void TryPin_TargetInsideTheFrame_IsFalse()
        {
            Assert.IsFalse(ScreenEdge.TryPin(Vector2.zero, Half, new Vector2(7.9f, -4.9f), out _, out _));
        }

        [Test]
        public void TryPin_TargetOnTheEdge_CountsAsInside()
        {
            Assert.IsFalse(ScreenEdge.TryPin(Vector2.zero, Half, new Vector2(8f, 0f), out _, out _));
        }

        [Test]
        public void TryPin_TargetFarRight_PinsToTheRightEdgeFacingRight()
        {
            Assert.IsTrue(ScreenEdge.TryPin(Vector2.zero, Half, new Vector2(20f, 0f), out var position, out var degrees));
            Assert.AreEqual(8f, position.x, 0.0001f);
            Assert.AreEqual(0f, position.y, 0.0001f);
            Assert.AreEqual(0f, degrees, 0.0001f);
        }

        [Test]
        public void TryPin_TargetFarBelowAndLeft_PinsWhereTheLineLeavesTheFrame()
        {
            Assert.IsTrue(ScreenEdge.TryPin(Vector2.zero, Half, new Vector2(-10f, -20f), out var position, out var degrees));
            Assert.AreEqual(-2.5f, position.x, 0.0001f);
            Assert.AreEqual(-5f, position.y, 0.0001f);
            Assert.AreEqual(Mathf.Atan2(-20f, -10f) * Mathf.Rad2Deg, degrees, 0.0001f);
        }

        [Test]
        public void TryPin_CenterAwayFromTheOrigin_PinsAroundTheCenter()
        {
            Assert.IsTrue(ScreenEdge.TryPin(new Vector2(100f, 50f), Half, new Vector2(100f, 80f), out var position, out var degrees));
            Assert.AreEqual(100f, position.x, 0.0001f);
            Assert.AreEqual(55f, position.y, 0.0001f);
            Assert.AreEqual(90f, degrees, 0.0001f);
        }
    }
}
