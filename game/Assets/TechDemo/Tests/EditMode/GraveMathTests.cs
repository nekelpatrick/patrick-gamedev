using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class GraveMathTests
    {
        [Test]
        public void Arrival_InvertsTheCleanseFront_WaveReachesTheGraveWhenTheFrontDoes()
        {
            const float reach = 40f;
            const float seconds = 5f;
            for (var d = 0f; d < reach; d += 3.5f)
            {
                var t = GraveMath.Arrival(reach, seconds, d);
                Assert.AreEqual(d, RustGrid.FrontRadius(reach, seconds, t), 0.01f, "the grave at " + d + " m does not wait for the front");
            }
        }

        [Test]
        public void Arrival_InstantWave_StartsAtOnce()
        {
            Assert.AreEqual(0f, GraveMath.Arrival(40f, 0f, 30f));
        }

        [Test]
        public void Arrival_FarEdge_LandsWithinTheWave()
        {
            Assert.LessOrEqual(GraveMath.Arrival(40f, 5f, 80f), 5f);
            Assert.Greater(GraveMath.Arrival(40f, 5f, 39f), GraveMath.Arrival(40f, 5f, 10f), "a farther grave rises before a nearer one");
        }

        [Test]
        public void RowCount_CorpseHeap_LaysTwoOrThreeGraves()
        {
            Assert.AreEqual(2, GraveMath.RowCount(ArenaMaterials.DecalCorpses, 1f));
            Assert.AreEqual(3, GraveMath.RowCount(ArenaMaterials.DecalCorpses, 3f));
            Assert.AreEqual(GraveMath.MaxRow, GraveMath.RowCount(ArenaMaterials.DecalCorpses, 12f));
        }

        [Test]
        public void RowCount_TemplarOrBones_LaysOneGrave()
        {
            Assert.AreEqual(1, GraveMath.RowCount(ArenaMaterials.DecalTemplar, 3f));
            Assert.AreEqual(1, GraveMath.RowCount(ArenaMaterials.DecalBones, 3f));
        }

        [Test]
        public void RowOffset_AnyCount_CentresTheRowOnTheHeap()
        {
            for (var count = 1; count <= GraveMath.MaxRow; count++)
            {
                var sum = 0f;
                for (var k = 0; k < count; k++)
                {
                    sum += GraveMath.RowOffset(k, count, GraveMath.Spacing);
                }
                Assert.AreEqual(0f, sum, 1e-4f, "a row of " + count + " is off centre");
            }
            Assert.AreEqual(GraveMath.Spacing, GraveMath.RowOffset(1, 3, GraveMath.Spacing) - GraveMath.RowOffset(0, 3, GraveMath.Spacing), 1e-4f);
        }

        [Test]
        public void RowOffset_Spacing_KeepsNeighboursApart()
        {
            var a = new Vector2(GraveMath.RowOffset(0, 2, GraveMath.Spacing), 0f);
            var b = new Vector2(GraveMath.RowOffset(1, 2, GraveMath.Spacing), 0f);
            Assert.IsFalse(GraveMath.Overlaps(a, b), "two graves of one row overlap");
            Assert.IsTrue(GraveMath.Overlaps(a, a + new Vector2(0.3f, 0.5f)), "graves half a metre apart do not overlap");
        }

        [Test]
        public void LayYaw_Grave_LiesAcrossTheViewWithItsHeadToTheWest()
        {
            var along = Quaternion.Euler(0f, GraveMath.LayYaw, 0f) * Vector3.forward;
            Assert.Less(along.x, -0.95f, "the grave's head does not point west");
            var across = Quaternion.Euler(0f, GraveMath.LayYaw, 0f) * Vector3.right;
            var neighbour = across * GraveMath.Spacing;
            Assert.IsFalse(GraveMath.Overlaps(GraveMath.Footprint(Vector3.zero), GraveMath.Footprint(neighbour)), "two graves of a row overlap once laid east to west");
            Assert.IsTrue(GraveMath.Overlaps(GraveMath.Footprint(Vector3.zero), GraveMath.Footprint(along * GraveMath.HalfLength)), "a grave overlapping half another's length is let through");
        }

        [Test]
        public void MoundHeight_Barrow_StaysLowAndLong()
        {
            var length = GraveMath.HalfLength * 2f;
            Assert.That(length, Is.InRange(1.6f, 2f), "the grave is not the length of a man");
            Assert.That(GraveMath.MoundHeight, Is.InRange(0.25f, 0.4f), "the mound is not a low barrow");
            Assert.Less(GraveMath.HalfWidth * 2f, length * 0.55f, "the mound is as wide as it is long");
        }

        [Test]
        public void MarkerTurn_Cross_StillFacesTheCamera()
        {
            Assert.LessOrEqual(GraveMath.MarkerTurn, 15f, "the grave markers turn edge on to the camera");
        }

        [Test]
        public void GraveStart_LaterSlots_WaitTheirTurn()
        {
            Assert.Greater(GraveMath.GraveStart(1f, 0), 1f, "a grave rises before the wave passes");
            Assert.AreEqual(GraveMath.SlotStagger, GraveMath.GraveStart(1f, 1) - GraveMath.GraveStart(1f, 0), 1e-5f);
            Assert.Less(GraveMath.BodyStart(1f), GraveMath.GraveStart(1f, 0), "the dead are not taken before their grave rises");
        }

        [Test]
        public void Mound_OverTime_RisesFromNothingToFull()
        {
            Assert.AreEqual(0f, GraveMath.Mound(-1f));
            Assert.AreEqual(0f, GraveMath.Mound(0f));
            Assert.AreEqual(1f, GraveMath.Mound(GraveMath.MoundSeconds));
            var last = 0f;
            for (var t = 0f; t <= GraveMath.MoundSeconds; t += 0.1f)
            {
                var v = GraveMath.Mound(t);
                Assert.GreaterOrEqual(v, last, "the mound sinks while rising");
                last = v;
            }
        }

        [Test]
        public void Marker_BeforeItsDelay_StaysLying()
        {
            Assert.AreEqual(0f, GraveMath.Marker(0f));
            Assert.AreEqual(0f, GraveMath.Marker(GraveMath.MarkerDelay));
        }

        [Test]
        public void Marker_End_StandsUpright()
        {
            Assert.AreEqual(1f, GraveMath.Marker(GraveMath.MarkerDelay + GraveMath.MarkerSeconds), 1e-5f);
            Assert.AreEqual(1f, GraveMath.Marker(GraveMath.GraveEnd(0f) + 5f), 1e-5f);
            var peak = 0f;
            for (var t = GraveMath.MarkerDelay; t <= GraveMath.MarkerDelay + GraveMath.MarkerSeconds; t += 0.02f)
            {
                peak = Mathf.Max(peak, GraveMath.Marker(t));
            }
            Assert.Greater(peak, 1f, "the cross does not swing past upright before it settles");
            Assert.Less(peak, 1.2f, "the cross swings too far");
        }

        [Test]
        public void GraveEnd_Covers_MoundAndMarker()
        {
            var end = GraveMath.GraveEnd(2f);
            Assert.GreaterOrEqual(end, 2f + GraveMath.MoundSeconds);
            Assert.GreaterOrEqual(end, 2f + GraveMath.MarkerDelay + GraveMath.MarkerSeconds);
        }

        [Test]
        public void MoundVertex_Unrisen_HidesUnderTheGround()
        {
            var center = new Vector3(3f, 0f, 5f);
            var rest = new Vector3(3.4f, 0.22f, 5.8f);
            var low = GraveMath.MoundVertex(rest, center, 0f);
            Assert.Less(low.y, 0f, "an unrisen mound shows above the ground");
            Assert.Less(Vector2.Distance(new Vector2(low.x, low.z), new Vector2(center.x, center.z)), Vector2.Distance(new Vector2(rest.x, rest.z), new Vector2(center.x, center.z)), "the unrisen mound does not gather inward");
            var full = GraveMath.MoundVertex(rest, center, 1f);
            Assert.AreEqual(rest.x, full.x, 1e-5f);
            Assert.AreEqual(rest.y, full.y, 1e-5f);
            Assert.AreEqual(rest.z, full.z, 1e-5f);
        }

        [Test]
        public void MarkerVertex_Raised_KeepsItsRestPose()
        {
            var pivot = new Vector3(1f, 0f, 2f);
            var rest = new Vector3(1f, 1.2f, 2f);
            var tilt = GraveMath.MarkerTilt(Vector3.right, 1f);
            var v = GraveMath.MarkerVertex(rest, pivot, tilt, 1f);
            Assert.AreEqual(rest.x, v.x, 1e-4f);
            Assert.AreEqual(rest.y, v.y, 1e-4f);
            Assert.AreEqual(rest.z, v.z, 1e-4f);
        }

        [Test]
        public void MarkerVertex_Lying_TopStaysUnderTheGround()
        {
            var pivot = Vector3.zero;
            var top = new Vector3(0f, 1.3f, 0f);
            var tilt = GraveMath.MarkerTilt(Vector3.right, 0f);
            var v = GraveMath.MarkerVertex(top, pivot, tilt, 0f);
            Assert.Less(v.y, 0f, "a lying cross pokes out of the ground before its grave rises");
            Assert.Greater(v.z, 0f, "the cross lies across its own mound instead of away from it");
        }

        [Test]
        public void Body_OverTime_SinksFully()
        {
            Assert.AreEqual(0f, GraveMath.Body(0f));
            Assert.AreEqual(1f, GraveMath.Body(GraveMath.BodySeconds));
        }

        [TestCase("corpses")]
        [TestCase("bones")]
        [TestCase("deadtemplar")]
        public void Decal_OpaquePixels_StayOutOfTheRustBand(string name)
        {
            var path = System.IO.Path.Combine(Application.dataPath, "TechDemo/Resources/TechDemo/Decals/" + name + ".png");
            var texture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(texture.LoadImage(System.IO.File.ReadAllBytes(path)));
                var pixels = texture.GetPixels32();
                var rust = 0;
                var solid = 0;
                var lit = 0f;
                for (var i = 0; i < pixels.Length; i++)
                {
                    var p = pixels[i];
                    if (p.a <= 127)
                    {
                        continue;
                    }
                    solid++;
                    lit += 0.299f * p.r + 0.587f * p.g + 0.114f * p.b;
                    Color.RGBToHSV(p, out var hue, out var saturation, out _);
                    if (hue * 360f >= 8f && hue * 360f <= 35f && saturation > 0.35f)
                    {
                        rust++;
                    }
                }
                Assert.Greater(solid, 0);
                Assert.AreEqual(0, rust, name + " has rust-orange pixels");
                Assert.Less(lit / solid, 45f, name + " is lighter than the wet black-brown dead");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void Decal_Material_IsWetAndUntinted()
        {
            Assert.That(ArenaMaterials.DecalSmoothness, Is.InRange(0.35f, 0.45f), "a flat decal over 0.45 mirrors the sun as a pale sheet");
            Assert.AreEqual(Color.white, ArenaMaterials.DecalTint(ArenaMaterials.DecalTemplar));
        }

        [Test]
        public void Decal_Dull_DropsTheSunSheetAndTheSkyReflection()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            try
            {
                ArenaMaterials.Dull(material);
                Assert.IsTrue(material.IsKeywordEnabled(ArenaMaterials.NoSpecularKeyword));
                Assert.IsTrue(material.IsKeywordEnabled(ArenaMaterials.NoReflectionsKeyword));
                Assert.AreEqual(0f, material.GetFloat(ArenaMaterials.SpecularHighlightsId));
                Assert.AreEqual(0f, material.GetFloat(ArenaMaterials.EnvironmentReflectionsId));
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }
    }
}
