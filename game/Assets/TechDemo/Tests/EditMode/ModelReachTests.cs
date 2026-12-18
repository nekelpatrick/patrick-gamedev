using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class ModelReachTests
    {
        private GameObject _root;
        private Transform _upper;
        private Transform _lower;
        private Transform _hand;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Reach Root");
            _upper = new GameObject("Upper").transform;
            _upper.SetParent(_root.transform, false);
            _upper.localPosition = new Vector3(0f, 1.4f, 0f);
            _lower = new GameObject("Lower").transform;
            _lower.SetParent(_upper, false);
            _lower.localPosition = new Vector3(0.3f, 0f, 0f);
            _hand = new GameObject("Hand").transform;
            _hand.SetParent(_lower, false);
            _hand.localPosition = new Vector3(0.28f, 0f, 0f);
            var finger = new GameObject("Finger").transform;
            finger.SetParent(_hand, false);
            finger.localPosition = new Vector3(0.08f, 0f, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Solve_StraightArmToNearTarget_HandLandsOnTargetWithElbowDown()
        {
            var target = new Vector3(0.32f, 1.36f, 0.12f);
            ModelReach.Solve(_upper, _lower, _hand, target, Vector3.down, 1f);
            Assert.Less(Vector3.Distance(_hand.position, target), 1e-3f);
            Assert.AreEqual(0.3f, Vector3.Distance(_upper.position, _lower.position), 1e-4f);
            Assert.AreEqual(0.28f, Vector3.Distance(_lower.position, _hand.position), 1e-4f);
            var mid = Vector3.Lerp(_upper.position, target, 0.5f);
            Assert.Less(_lower.position.y, mid.y);
        }

        [Test]
        public void Solve_ZeroWeight_LeavesTheArmAsAnimated()
        {
            var before = _hand.position;
            ModelReach.Solve(_upper, _lower, _hand, new Vector3(0.2f, 1.2f, 0.1f), Vector3.down, 0f);
            Assert.Less(Vector3.Distance(_hand.position, before), 1e-5f);
        }

        [Test]
        public void Solve_TargetOutOfReach_StretchesStraightTowardIt()
        {
            var target = new Vector3(0f, 1.4f, 2f);
            ModelReach.Solve(_upper, _lower, _hand, target, Vector3.down, 1f);
            var toHand = (_hand.position - _upper.position).normalized;
            Assert.Greater(Vector3.Dot(toHand, Vector3.forward), 0.999f);
        }

        [Test]
        public void Point_FullWeight_LaysTheFingersAlongTheStock()
        {
            ModelReach.Point(_hand, _lower, Vector3.forward, 1f);
            var fingers = (_hand.GetChild(0).position - _hand.position).normalized;
            Assert.Greater(Vector3.Dot(fingers, Vector3.forward), 0.999f);
        }

        [Test]
        public void Weight_ShotWindow_RisesHoldsAndFallsToZeroAtTheEnd()
        {
            Assert.AreEqual(0f, ModelReach.Weight(-1f, 1f));
            Assert.AreEqual(0f, ModelReach.Weight(0f, 1f));
            Assert.AreEqual(1f, ModelReach.Weight(0.5f, 1f));
            Assert.AreEqual(0f, ModelReach.Weight(1f, 1f), 1e-5f);
            Assert.Greater(ModelReach.Weight(0.06f, 1f), 0f);
            Assert.Less(ModelReach.Weight(0.06f, 1f), 1f);
        }
    }
}
