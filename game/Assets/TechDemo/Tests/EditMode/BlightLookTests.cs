using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class BlightLookTests
    {
        private const int Seed = 1207;

        [Test]
        public void Palette_RestingCyst_IsNearBlackCrimson()
        {
            Color.RGBToHSV(RootPalette.CystRest, out var hue, out _, out var value);
            Assert.That(Degrees(hue), Is.LessThan(12f).Or.GreaterThan(355f), "the resting cyst left crimson");
            Assert.Less(value, 0.12f, "the resting cyst reads as a light");
            Assert.AreEqual(0.85f, RootPalette.CystSmoothness, 1e-4f);
        }

        [Test]
        public void Palette_PulseVeins_StayCrimsonNotRust()
        {
            Color.RGBToHSV(RootPalette.CystVein, out var hue, out _, out _);
            Assert.That(Degrees(hue), Is.LessThanOrEqualTo(3.5f).Or.GreaterThan(357f), "the pulse veins drift toward rust");
        }

        [Test]
        public void Palette_Values_TendrilsDarkestAndSacsBrightest()
        {
            Assert.Less(RootPalette.Luma(RootPalette.Crease), RootPalette.Luma(RootPalette.Body));
            Assert.Less(RootPalette.Luma(RootPalette.Body), RootPalette.Luma(RootPalette.Mud), "the tendrils read lighter than the mud");
            Assert.Less(RootPalette.Luma(RootPalette.Blood), RootPalette.Luma(RootPalette.Body) + 0.01f, "the blood pools read lighter than the roots");
            Assert.Greater(RootPalette.Luma(RootPalette.Sac), RootPalette.Luma(RootPalette.MudLight), "the sacs are not the brightest blight");
            Assert.Less(RootPalette.WetSmoothness, 0.8f);
            Assert.GreaterOrEqual(RootPalette.TopSmoothness, 0.6f, "the tendril tops read dry");
        }

        [Test]
        public void Palette_EveryBlightColor_CarriesNoGrey()
        {
            for (var i = 0; i < RootPalette.All.Length; i++)
            {
                var color = RootPalette.All[i];
                Assert.Greater(color.r - color.b, 0.004f, "palette colour " + i + " " + color + " reads as neutral grey");
            }
        }

        [Test]
        public void MeshWriter_Bands_RoundTripToTheirFlags()
        {
            Assert.AreEqual(RootMeshWriter.SmoothFlag, RootMeshWriter.BandOf(RootMeshWriter.SmoothBand + 0.95f));
            Assert.AreEqual(RootMeshWriter.RibbedFlag, RootMeshWriter.BandOf(RootMeshWriter.RibbedBand + 0.5f));
            Assert.AreEqual(RootMeshWriter.SacFlag, RootMeshWriter.BandOf(RootMeshWriter.SacBand));
            Assert.AreEqual(RootMeshWriter.MudFlag, RootMeshWriter.BandOf(RootMeshWriter.MudBand + 0.75f));
        }

        [Test]
        public void MeshWriter_Twigs_StaySmoothAndTrunksMostlyRibbed()
        {
            var ribbed = 0;
            for (var i = 0; i < 200; i++)
            {
                Assert.IsFalse(RootMeshWriter.Ribbed(RootStrand.Twig, i * 0.37f), "a twig came out ribbed");
                if (RootMeshWriter.Ribbed(RootStrand.Trunk, i * 0.37f))
                {
                    ribbed++;
                }
            }
            Assert.That(ribbed, Is.InRange(90, 160), "ribbed trunks out of the two material mix");
        }

        [Test]
        public void LandmarkPeak_EveryRegionAndSeed_StaysBetweenMinAndMax()
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                for (var seed = 0; seed < 20; seed++)
                {
                    var peak = RootMesher.LandmarkPeak(region, seed);
                    Assert.That(peak, Is.InRange(RootMesher.LandmarkPeakMin, RootMesher.LandmarkPeakMax), "region " + region + " seed " + seed);
                }
            }
        }

        [Test]
        public void Heaps_EverySpot_StaysOffTheLanesAndApart()
        {
            var network = new RootNetwork(RootTestSites.Field(Seed));
            var spots = RootMesher.HeapSpots(network, Seed);
            Assert.Greater(spots.Count, 0, "no sac heaps where the tendrils meet something");
            Assert.LessOrEqual(spots.Count, RootMesher.MaxHeaps);
            for (var i = 0; i < spots.Count; i++)
            {
                Assert.GreaterOrEqual(network.LaneClearance(spots[i]), RootMesher.HeapLaneGap - 1e-3f, "a heap sits in a lane at " + spots[i]);
                Assert.IsFalse(WorldLayout.InCamp(new Vector3(spots[i].x, 0f, spots[i].y)), "a heap sits in the camp");
                for (var j = 0; j < i; j++)
                {
                    Assert.GreaterOrEqual((spots[i] - spots[j]).magnitude, RootMesher.HeapSpacing - 1e-3f, "two heaps overlap at " + spots[i]);
                }
            }
        }

        [Test]
        public void Haze_TakenRegions_AreUmberNotGreyOrBlue()
        {
            var fogs = new[] { LightingPalette.Campos.Look.Fog, LightingPalette.Aldeia.Look.Fog, LightingPalette.Abadia.Look.Fog };
            for (var i = 0; i < fogs.Length; i++)
            {
                var fog = fogs[i];
                Assert.Greater(fog.r, fog.b + 0.02f, "region " + i + " fog reads grey or blue");
                Assert.GreaterOrEqual(fog.g, fog.b, "region " + i + " fog leans purple");
                Assert.Less(fog.maxColorComponent, 0.19f, "region " + i + " fog is a pale haze");
            }
            Assert.Greater(AldeiaGloom.Fog.r, AldeiaGloom.Fog.b, "the Aldeia fog bank reads grey or blue");
        }

        [Test]
        public void Fx_ReleaseAndKickedDust_CarryNoGreyOrRust()
        {
            var tones = new[] { FxPalette.Dust, FxPalette.DustDark, FxPalette.Stone, FxPalette.GraveDust, FxPalette.ThornDust, FxPalette.Char, FxPalette.CharDark, FxPalette.Sac };
            for (var i = 0; i < tones.Length; i++)
            {
                Assert.Greater(tones[i].r - tones[i].b, 0.015f, "fx tone " + i + " reads as grey");
                Color.RGBToHSV(tones[i], out _, out var saturation, out _);
                Assert.Less(saturation, 0.4f, "fx tone " + i + " reads as rust");
            }
            Color.RGBToHSV(FxPalette.Rot, out var rotHue, out _, out var rotValue);
            Assert.Less(Degrees(rotHue), 12f, "the rot reads as rust");
            Assert.Less(rotValue, 0.2f);
        }

        [Test]
        public void Fx_ClawSlash_NeverBlendsToPink()
        {
            var blends = new[]
            {
                Color.Lerp(VfxLibrary.ClawCore, VfxLibrary.ClawEdge, 0.5f),
                Color.Lerp(VfxLibrary.ClawCore, VfxLibrary.ClawInner, 0.5f),
                Color.Lerp(VfxLibrary.ClawCore, VfxLibrary.ClawEdge, 0.25f),
                Color.Lerp(VfxLibrary.ClawCore, VfxLibrary.ClawInner, 0.75f)
            };
            for (var i = 0; i < blends.Length; i++)
            {
                Color.RGBToHSV(blends[i], out _, out var saturation, out var value);
                Assert.IsTrue(saturation < 0.35f || value < 0.25f, "claw blend " + i + " reads salmon pink");
            }
        }

        private static float Degrees(float hue)
        {
            return hue * 360f;
        }
    }
}
