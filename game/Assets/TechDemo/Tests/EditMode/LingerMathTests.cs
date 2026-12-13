using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class LingerMathTests
    {
        private const float Break = 12f;
        private static readonly Vector3 From = new Vector3(4f, 0f, 30f);

        [Test]
        public void Breaks_CommanderInsideTheBreak_KeepsTheLinger()
        {
            Assert.IsFalse(LingerMath.Breaks(From + new Vector3(11.9f, 0f, 0f), From, Break));
            Assert.IsFalse(LingerMath.Breaks(From, From, Break));
        }

        [Test]
        public void Breaks_CommanderExactlyAtTheBreak_KeepsTheLinger()
        {
            Assert.IsFalse(LingerMath.Breaks(From + new Vector3(0f, 0f, -12f), From, Break));
        }

        [Test]
        public void Breaks_CommanderPastTheBreak_EndsTheLinger()
        {
            Assert.IsTrue(LingerMath.Breaks(From + new Vector3(0f, 0f, 12.1f), From, Break));
            Assert.IsTrue(LingerMath.Breaks(From + new Vector3(-9f, 0f, -9f), From, Break));
        }

        [Test]
        public void Breaks_CommanderOnlyHigher_IgnoresHeight()
        {
            Assert.IsFalse(LingerMath.Breaks(From + new Vector3(0f, 40f, 0f), From, Break));
        }

        [Test]
        public void CutSeconds_FullyEasedIn_EndsOneFadeOutLater()
        {
            Assert.AreEqual(3.1f, LingerMath.CutSeconds(2f, 5.6f, 0.8f, 1.1f), 1e-5f);
        }

        [Test]
        public void CutSeconds_HalfEasedIn_FadesOutInHalfTheTime()
        {
            Assert.AreEqual(0.4f + 0.55f, LingerMath.CutSeconds(0.4f, 5.6f, 0.8f, 1.1f), 1e-5f);
        }

        [Test]
        public void CutSeconds_CutLaterThanThePlannedEnd_KeepsThePlannedEnd()
        {
            Assert.AreEqual(5.6f, LingerMath.CutSeconds(5f, 5.6f, 0.8f, 1.1f), 1e-5f);
        }

        [Test]
        public void CutSeconds_NoFadeIn_CountsAsEasedIn()
        {
            Assert.AreEqual(2.5f, LingerMath.CutSeconds(1.5f, 5.6f, 0f, 1f), 1e-5f);
        }

        [Test]
        public void Toward_FullPullAndWeight_CentersOnThePointAtTheGoalHeight()
        {
            var goal = new Vector3(0f, 0.9f, 0f);
            var point = new Vector3(3f, 0.6f, -2f);
            var moved = LingerMath.Toward(goal, point, 1f, 1f);
            Assert.AreEqual(3f, moved.x, 1e-5f);
            Assert.AreEqual(-2f, moved.z, 1e-5f);
            Assert.AreEqual(0.9f, moved.y, 1e-5f, "the linger moved the camera's height");
        }

        [Test]
        public void Toward_NoWeight_StaysOnTheCommander()
        {
            var goal = new Vector3(1f, 0.9f, 2f);
            Assert.AreEqual(goal, LingerMath.Toward(goal, new Vector3(9f, 0f, 9f), 1f, 0f));
        }

        [Test]
        public void Toward_HalfWeight_MovesHalfway()
        {
            var moved = LingerMath.Toward(Vector3.zero, new Vector3(4f, 0f, 0f), 1f, 0.5f);
            Assert.AreEqual(2f, moved.x, 1e-5f);
        }
    }
}
