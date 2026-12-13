using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class StageRingTests
    {
        private const float Depth = 3f;
        private const float HalfWidth = 1f;
        private const float Clear = 60f;
        private static readonly Vector2 Center = new Vector2(10f, 20f);
        private static readonly Vector2 ToCamera = Vector2.down;

        [Test]
        public void InLine_AllyBetweenCameraAndHim_IsInTheWay()
        {
            Assert.IsTrue(StageRing.InLine(Center, ToCamera, Center + new Vector2(0.4f, -1.5f), Depth, HalfWidth));
        }

        [Test]
        public void InLine_AllyBehindBesideOrFarOff_IsClear()
        {
            Assert.IsFalse(StageRing.InLine(Center, ToCamera, Center + new Vector2(0f, 1.5f), Depth, HalfWidth), "behind him");
            Assert.IsFalse(StageRing.InLine(Center, ToCamera, Center + new Vector2(1.6f, -1f), Depth, HalfWidth), "beside the line");
            Assert.IsFalse(StageRing.InLine(Center, ToCamera, Center + new Vector2(0f, -4f), Depth, HalfWidth), "past the depth");
        }

        [Test]
        public void Spot_AllyInFrontOfHim_StepsOutOfTheLine()
        {
            var spot = StageRing.Spot(Center, ToCamera, Center + new Vector2(0.1f, -1.2f), 2.4f, Clear);
            Assert.IsFalse(StageRing.InLine(Center, ToCamera, spot, Depth, HalfWidth), "the spot still blocks him");
            Assert.AreEqual(2.4f, Vector2.Distance(spot, Center), 1e-4f, "the spot leaves the ring");
            Assert.Greater(spot.x, Center.x, "he crosses to the far side instead of the near one");
        }

        [Test]
        public void Spot_AllyAlreadyBeside_KeepsHisBearing()
        {
            var from = Center + new Vector2(-3f, 0.5f);
            var spot = StageRing.Spot(Center, ToCamera, from, 2.4f, Clear);
            var expected = Center + (from - Center).normalized * 2.4f;
            Assert.AreEqual(expected.x, spot.x, 1e-4f);
            Assert.AreEqual(expected.y, spot.y, 1e-4f);
        }

        [Test]
        public void Spot_AllyOnHisFeet_StillGetsAClearSpot()
        {
            var spot = StageRing.Spot(Center, ToCamera, Center, 2.4f, Clear);
            Assert.IsFalse(StageRing.InLine(Center, ToCamera, spot, Depth, HalfWidth));
            Assert.AreEqual(2.4f, Vector2.Distance(spot, Center), 1e-4f);
        }

        [Test]
        public void Spot_RingSpotsAtTheClearEdge_StayOutsideTheLine()
        {
            for (var radius = 1.2f; radius <= 4f; radius += 0.4f)
            {
                for (var x = -0.9f; x <= 0.9f; x += 0.3f)
                {
                    var spot = StageRing.Spot(Center, ToCamera, Center + new Vector2(x, -1f), radius, Clear);
                    Assert.IsFalse(StageRing.InLine(Center, ToCamera, spot, Depth, HalfWidth), "radius " + radius + " from x " + x);
                }
            }
        }

        [Test]
        public void Aside_CommanderBetweenCameraAndHim_GetsASpotOffTheLine()
        {
            var from = Center + new Vector2(0.2f, -1.6f);
            Assert.IsTrue(StageRing.Aside(Center, ToCamera, from, 3.5f, 1.1f, 2.8f, 64f, out var spot), "a commander in the line was left there");
            Assert.IsFalse(StageRing.InLine(Center, ToCamera, spot, 3.5f, 1.1f), "the spot still blocks him");
            Assert.AreEqual(2.8f, Vector2.Distance(spot, Center), 1e-4f);
            Assert.Greater(Mathf.Abs(spot.x - Center.x), 2f, "the spot is not far enough to the side to clear his card");
        }

        [Test]
        public void Aside_CommanderAlreadyBesideOrBehind_StaysPut()
        {
            var beside = Center + new Vector2(2.5f, -0.5f);
            Assert.IsFalse(StageRing.Aside(Center, ToCamera, beside, 3.5f, 1.1f, 2.8f, 64f, out var spot));
            Assert.AreEqual(beside, spot);
            var behind = Center + new Vector2(0f, 1.5f);
            Assert.IsFalse(StageRing.Aside(Center, ToCamera, behind, 3.5f, 1.1f, 2.8f, 64f, out spot));
            Assert.AreEqual(behind, spot);
        }

        [Test]
        public void ShoveSpeed_UnderGroundFriction_StopsAfterTheDistance()
        {
            const float friction = 22f;
            var speed = StageRing.ShoveSpeed(2.5f, friction);
            Assert.AreEqual(2.5f, speed * speed / (2f * friction), 1e-4f);
            Assert.AreEqual(0f, StageRing.ShoveSpeed(-1f, friction));
            Assert.AreEqual(0f, StageRing.ShoveSpeed(2f, -5f));
        }

        [Test]
        public void Radius_RobedChaplain_KeepsHisDistanceFromTheKneelingMan()
        {
            Assert.IsTrue(StageRing.Robed(UnitKind.Chaplain));
            Assert.IsFalse(StageRing.Robed(UnitKind.Templar));
            Assert.AreEqual(5.5f, StageRing.Radius(UnitKind.Chaplain, 0, 2.5f, 0.8f, 5.5f), 1e-5f);
            Assert.AreEqual(5.5f, StageRing.Radius(UnitKind.Chaplain, 1, 2.5f, 0.8f, 5.5f), 1e-5f);
        }

        [Test]
        public void Radius_Others_AlternateOnTheStagger()
        {
            Assert.AreEqual(2.5f, StageRing.Radius(UnitKind.Templar, 0, 2.5f, 0.8f, 5.5f), 1e-5f);
            Assert.AreEqual(3.3f, StageRing.Radius(UnitKind.Crossbowman, 1, 2.5f, 0.8f, 5.5f), 1e-5f);
        }

        [Test]
        public void Watch_StagedAlly_FacesAwayFromTheKneelingMan()
        {
            var facing = StageRing.Watch(Center, Center + new Vector2(-2f, 1f), Vector2.up);
            Assert.Less(facing.x, 0f, "he turns toward the kneeling man instead of keeping watch");
            Assert.AreEqual(1f, facing.magnitude, 1e-4f);
            Assert.AreEqual(Vector2.up, StageRing.Watch(Center, Center, Vector2.up), "an ally on his spot has no facing");
        }
    }
}
