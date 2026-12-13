using NUnit.Framework;
using PatrickGamedev.Core.Rendering;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class OccluderFadeConeTests
    {
        private const float Tolerance = 0.0001f;

        private static readonly Vector3 Eye = Vector3.zero;
        private static readonly Vector3 Target = new Vector3(0f, 0f, 10f);
        private static readonly OccluderFadeCone Cone = new OccluderFadeCone(2f, 0.2f, 0.5f, 1f);

        [Test]
        public void Amount_PointOnAxisBeforeTheMargin_IsFull()
        {
            Assert.AreEqual(1f, Amount(new Vector3(0f, 0f, 5f)), Tolerance);
        }

        [Test]
        public void Discard_PointOnAxis_IsOneMinusKeep()
        {
            Assert.AreEqual(0.8f, Cone.Discard(Eye, Target, new Vector3(0f, 0f, 5f)), Tolerance);
        }

        [Test]
        public void Amount_PointBehindTheEye_IsZero()
        {
            Assert.AreEqual(0f, Amount(new Vector3(0f, 0f, -1f)));
        }

        [Test]
        public void Amount_PointPastTheMarginBeforeTheTarget_IsZero()
        {
            Assert.AreEqual(0f, Amount(new Vector3(0f, 0f, 9.5f)));
            Assert.AreEqual(0f, Amount(new Vector3(0f, 0f, 10.5f)));
        }

        [Test]
        public void Amount_PointInsideTheMarginBand_FadesPartly()
        {
            var amount = Amount(new Vector3(0f, 0f, 8.5f));
            Assert.Greater(amount, 0f);
            Assert.Less(amount, 1f);
        }

        [Test]
        public void Amount_PointWideOfTheCone_IsZero()
        {
            Assert.AreEqual(0f, Amount(new Vector3(3f, 0f, 5f)));
        }

        [Test]
        public void Amount_PointInTheSoftEdge_FadesPartly()
        {
            var amount = Amount(new Vector3(0.75f, 0f, 5f));
            Assert.Greater(amount, 0f);
            Assert.Less(amount, 1f);
        }

        [Test]
        public void Amount_SameOffsetFromTheAxis_FadesNearTheTargetButNotNearTheEye()
        {
            Assert.AreEqual(0f, Amount(new Vector3(0.6f, 0f, 2f)));
            Assert.AreEqual(1f, Amount(new Vector3(0.6f, 0f, 7f)), Tolerance);
        }

        [Test]
        public void Amount_ShapeOff_IsZero()
        {
            Assert.AreEqual(0f, OccluderFadeCone.Amount(Eye, Cone.Focus(Target), Vector4.zero, new Vector3(0f, 0f, 5f)));
        }

        [Test]
        public void Amount_TargetCloserThanTheMinimum_IsZero()
        {
            var target = new Vector3(0f, 0f, OccluderFadeCone.MinFocusDistance * 0.8f);
            Assert.AreEqual(0f, OccluderFadeCone.Amount(Eye, Cone.Focus(target), Cone.Shape, new Vector3(0f, 0f, 0.1f)));
        }

        [Test]
        public void Amount_InnerOfOne_CutsAHardEdgeAtTheRadius()
        {
            var cone = new OccluderFadeCone(2f, 0f, 1f, 1f);
            Assert.AreEqual(1f, cone.Discard(Eye, Target, new Vector3(0.99f, 0f, 5f)), Tolerance);
            Assert.AreEqual(0f, cone.Discard(Eye, Target, new Vector3(1.01f, 0f, 5f)));
        }

        [Test]
        public void Amount_ZeroMarginAtTheTarget_IsAFiniteNumber()
        {
            var cone = new OccluderFadeCone(2f, 0f, 0.5f, 0f);
            var amount = cone.Discard(Eye, Target, Target);
            Assert.IsFalse(float.IsNaN(amount));
            Assert.AreEqual(0f, amount);
            Assert.AreEqual(1f, cone.Discard(Eye, Target, new Vector3(0f, 0f, 9.9f)), Tolerance);
        }

        [Test]
        public void Amount_PointAtTheEye_IsAFiniteNumber()
        {
            Assert.IsFalse(float.IsNaN(Amount(Eye)));
        }

        [Test]
        public void Amount_NaNPoint_IsZero()
        {
            Assert.AreEqual(0f, Amount(new Vector3(float.NaN, 0f, 5f)));
        }

        [Test]
        public void Constructor_OutOfRangeValues_AreHeldInRange()
        {
            var cone = new OccluderFadeCone(-3f, 2f, -1f, float.NaN);
            Assert.AreEqual(0f, cone.Radius);
            Assert.AreEqual(1f, cone.Keep);
            Assert.AreEqual(0f, cone.Inner);
            Assert.AreEqual(0f, cone.Margin);
        }

        [Test]
        public void Shape_PacksOnStrengthInnerAndMargin()
        {
            var shape = Cone.Shape;
            Assert.AreEqual(1f, shape.x);
            Assert.AreEqual(0.8f, shape.y, Tolerance);
            Assert.AreEqual(0.5f, shape.z);
            Assert.AreEqual(1f, shape.w);
        }

        [Test]
        public void Focus_PacksTheTargetAndTheRadius()
        {
            Assert.AreEqual(new Vector4(1f, 2f, 3f, 2f), Cone.Focus(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void Step_FlatEdge_SwitchesAtTheEdge()
        {
            Assert.AreEqual(0f, OccluderFadeCone.Step(1f, 1f, 0.999f));
            Assert.AreEqual(1f, OccluderFadeCone.Step(1f, 1f, 1f));
        }

        [Test]
        public void Step_Midway_IsHalf()
        {
            Assert.AreEqual(0.5f, OccluderFadeCone.Step(0f, 2f, 1f), Tolerance);
        }

        private static float Amount(Vector3 point)
        {
            return OccluderFadeCone.Amount(Eye, Cone.Focus(Target), Cone.Shape, point);
        }
    }
}
