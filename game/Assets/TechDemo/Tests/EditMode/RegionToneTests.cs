using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class RegionToneTests
    {
        private const float Width = 10f;
        private const float GlobalShare = 0.5f;
        private const float LocalFloor = 0.5f;

        [Test]
        public void RevealLight_HalfwayWithLeadTwo_IsFullyLit()
        {
            Assert.AreEqual(1f, RegionTone.RevealLight(0.5f, 2f), 1e-5f);
        }

        [Test]
        public void RevealLight_BeforeTheFront_IsDark()
        {
            Assert.AreEqual(0f, RegionTone.RevealLight(-0.3f, 2f), 1e-5f);
        }

        [Test]
        public void RevealLight_LeadBelowOne_FollowsTheProgress()
        {
            Assert.AreEqual(RegionTone.RevealLight(0.4f, 1f), RegionTone.RevealLight(0.4f, 0.2f), 1e-5f);
        }

        [Test]
        public void RegionTone_Share_SumsToOneEverywhere()
        {
            for (var z = WorldLayout.SouthZ - 10f; z <= WorldLayout.NorthZ + 10f; z += 0.5f)
            {
                var sum = 0f;
                for (var r = 0; r < WorldLayout.RegionCount; r++)
                {
                    sum += RegionTone.Share(z, r, Width);
                }
                Assert.AreEqual(1f, sum, 1e-5f, "shares at z " + z);
            }
        }

        [Test]
        public void RegionTone_Share_IsWholeAtRegionCenters()
        {
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                Assert.AreEqual(1f, RegionTone.Share(WorldLayout.RegionCenter(r).z, r, Width), 1e-5f);
                Assert.AreEqual(1f, RegionTone.Share(WorldLayout.MouthPosition(r).z, r, Width), 1e-5f, "mouth of region " + r);
            }
        }

        [Test]
        public void RegionTone_Share_SplitsEvenlyAtAWall()
        {
            var wall = WorldLayout.WallZ(0);
            Assert.AreEqual(0.5f, RegionTone.Share(wall, 0, Width), 1e-5f);
            Assert.AreEqual(0.5f, RegionTone.Share(wall, 1, Width), 1e-5f);
            Assert.AreEqual(0f, RegionTone.Share(wall, 2, Width), 1e-5f);
        }

        [Test]
        public void SplitHighlights_TakenGrade_NeutralNotCopper()
        {
            var tint = LightingPalette.SplitHighlights;
            Assert.LessOrEqual(tint.r - tint.b, 0.03f);
            Assert.GreaterOrEqual(tint.r, tint.g);
            Assert.GreaterOrEqual(tint.g, tint.b);
            Assert.AreEqual(tint.r, LightingPalette.Campos.Highlights.r, 1e-5f);
        }

        [Test]
        public void TakenAmbient_GloomAndCold_NeutralAndLiftedForWetMud()
        {
            var looks = new[] { LightingPalette.Gloom, LightingPalette.Cold };
            for (var i = 0; i < looks.Length; i++)
            {
                var look = looks[i];
                Assert.Less(look.Sky.maxColorComponent - look.Sky.b, 0.03f, "look " + i + " sky warms the blight to copper");
                Assert.Less(look.Equator.maxColorComponent - look.Equator.b, 0.03f, "look " + i + " equator warms the blight to copper");
                Assert.Greater(Luma(look.Sky), 1f, "look " + i + " leaves the mud a void");
                Assert.GreaterOrEqual(look.Exposure, 0.95f, "look " + i + " crushes the mud");
            }
        }

        [Test]
        public void Lantern_Light_StaysGoldButSoft()
        {
            var lantern = GamePalette.Lantern;
            Color.RGBToHSV(lantern, out var hue, out var saturation, out _);
            Assert.Greater(lantern.r, lantern.b, "the lantern lost its gold");
            Assert.LessOrEqual(saturation, 0.4f, "the lantern paints the roots copper");
            Assert.Greater(hue * 360f, 25f);
        }

        [Test]
        public void RegionTone_Blend_InsideTheAldeia_IsTheAldeiaMood()
        {
            var moods = LightingPalette.TakenMoods();
            var mood = RegionTone.Blend(moods, WorldLayout.RegionCenter(AldeiaGloom.Region).z, Width);
            var cold = LightingPalette.Aldeia;
            Assert.AreEqual(cold.Look.Temperature, mood.Look.Temperature, 1e-4f);
            AssertColor(cold.Look.Fog, mood.Look.Fog);
            AssertColor(cold.Sun, mood.Sun);
            Assert.AreEqual(0f, mood.Reach, 1e-5f);
        }

        [Test]
        public void RegionTone_Blend_AcrossTheWall_CoolsSteadily()
        {
            var moods = LightingPalette.TakenMoods();
            var wall = WorldLayout.WallZ(0);
            var previous = float.MaxValue;
            for (var z = wall - 8f; z <= wall + 8f; z += 0.25f)
            {
                var temperature = RegionTone.Blend(moods, z, Width).Look.Temperature;
                Assert.LessOrEqual(temperature, previous + 1e-5f, "warmer again at z " + z);
                previous = temperature;
            }
            Assert.AreEqual(LightingPalette.Campos.Look.Temperature, RegionTone.Blend(moods, wall - 8f, Width).Look.Temperature, 1e-4f);
            Assert.AreEqual(LightingPalette.Aldeia.Look.Temperature, RegionTone.Blend(moods, wall + 8f, Width).Look.Temperature, 1e-4f);
        }

        [Test]
        public void RegionTone_DayAmount_TakenAldeia_IgnoresTheValleysLight()
        {
            Assert.AreEqual(0f, RegionTone.DayAmount(2f / 3f, GlobalShare, LightingPalette.Aldeia.Reach, LocalFloor, 0f), 1e-5f);
            Assert.AreEqual(0f, RegionTone.SunReach(2f / 3f, LightingPalette.Aldeia.Reach, 0f), 1e-5f);
        }

        [Test]
        public void RegionTone_DayAmount_TakenCampos_GetsTheValleyShare()
        {
            Assert.AreEqual(GlobalShare / 3f, RegionTone.DayAmount(1f / 3f, GlobalShare, LightingPalette.Campos.Reach, LocalFloor, 0f), 1e-5f);
            var taken = 2f / 3f;
            Assert.AreEqual(1f - taken * taken * taken, RegionTone.SunReach(1f / 3f, LightingPalette.Campos.Reach, 0f), 1e-5f);
        }

        [Test]
        public void RegionTone_DayAmount_Cleansed_ReachesTheCleanLookWhateverTheReach()
        {
            var daylight = 2f / 3f;
            var clean = LocalFloor + (1f - LocalFloor) * daylight;
            Assert.AreEqual(clean, RegionTone.DayAmount(daylight, GlobalShare, 0f, LocalFloor, 1f), 1e-5f);
            Assert.AreEqual(clean, RegionTone.DayAmount(daylight, GlobalShare, 1f, LocalFloor, 1f), 1e-5f);
            Assert.AreEqual(1f, RegionTone.SunReach(daylight, 0f, 1f), 1e-5f);
        }

        [Test]
        public void RegionTone_Look_CleansingTheAldeia_FadesFromColdToTheCleanLook()
        {
            var cold = LightingPalette.Aldeia;
            var day = LightingPalette.Day;
            var nightTaken = LightingPalette.NightTaken;
            var night = LightingPalette.Night;
            var taken = RegionTone.Look(cold, day, nightTaken, night, 0f, 0f);
            var clean = RegionTone.Look(cold, day, nightTaken, night, 1f, 0f);
            Assert.AreEqual(cold.Look.Temperature, taken.Temperature, 1e-4f);
            Assert.AreEqual(day.Temperature, clean.Temperature, 1e-4f);
            var previous = taken.Temperature;
            for (var t = 0.1f; t <= 1f; t += 0.1f)
            {
                var step = RegionTone.Look(cold, day, nightTaken, night, t, 0f).Temperature;
                Assert.GreaterOrEqual(step, previous - 1e-5f);
                previous = step;
            }
        }

        [Test]
        public void RegionTone_Look_AtNight_IsTheNightLookInEveryRegion()
        {
            var campos = RegionTone.Look(LightingPalette.Campos, LightingPalette.Day, LightingPalette.NightTaken, LightingPalette.Night, 0f, 1f);
            var aldeia = RegionTone.Look(LightingPalette.Aldeia, LightingPalette.Day, LightingPalette.NightTaken, LightingPalette.Night, 0f, 1f);
            AssertColor(LightingPalette.NightTaken.Fog, campos.Fog);
            AssertColor(LightingPalette.NightTaken.Fog, aldeia.Fog);
        }

        [Test]
        public void LightingPalette_TakenCampos_ReadsAsDayNotNight()
        {
            var day = LightingPalette.Gloom;
            var night = LightingPalette.NightTaken;
            Assert.Greater(Luma(day.Sky), 2.5f * Luma(night.Sky));
            Assert.Greater(Luma(day.Fog), 4f * Luma(night.Fog));
            Assert.Greater(day.Exposure, night.Exposure + 0.3f);
            Assert.Less(day.Vignette, night.Vignette);
            Assert.GreaterOrEqual(LightingPalette.Campos.SunIntensity, 0.9f);
        }

        [Test]
        public void LightingPalette_Aldeia_IsDarkerAndHarderThanTheCamposWithoutBlue()
        {
            var campos = LightingPalette.Campos;
            var aldeia = LightingPalette.Aldeia;
            Assert.LessOrEqual(aldeia.Look.Temperature, campos.Look.Temperature);
            Assert.Greater(aldeia.Look.Temperature, -6f, "the taken Aldeia is graded blue");
            Assert.Less(Luma(aldeia.Look.Sky), Luma(campos.Look.Sky));
            Assert.Greater(Luma(aldeia.Look.Sky), Luma(LightingPalette.NightTaken.Sky));
            Assert.Greater(aldeia.ShadowStrength, campos.ShadowStrength);
            Assert.Less(aldeia.FillIntensity, campos.FillIntensity);
            AssertNeutral(aldeia.Look.Sky, "sky");
            AssertNeutral(aldeia.Look.Fog, "fog");
            AssertNeutral(aldeia.Look.Filter, "filter");
            AssertNeutral(aldeia.Sun, "sun");
            AssertNeutral(aldeia.Fill, "fill");
            AssertNeutral(aldeia.Highlights, "highlights");
            Assert.GreaterOrEqual(campos.Look.Fog.r, campos.Look.Fog.b, "the Campos fog turned blue");
            Assert.GreaterOrEqual(campos.Sun.r, campos.Sun.b, "the Campos sun turned blue");
        }

        [Test]
        public void LightingPalette_EveryLook_StartsItsFogBehindTheCommander()
        {
            var looks = new[] { LightingPalette.Gloom, LightingPalette.Cold, LightingPalette.Day, LightingPalette.NightTaken, LightingPalette.Night };
            for (var i = 0; i < looks.Length; i++)
            {
                Assert.GreaterOrEqual(looks[i].FogStart, LightingPalette.MinFogStart, "look " + i + " fogs the commander");
                Assert.Greater(looks[i].FogEnd, looks[i].FogStart, "look " + i);
            }
            Assert.Greater(LightingPalette.MinFogStart, 1f);
        }

        [Test]
        public void LightingPalette_Night_IsMoonGreyNotBlueWhite()
        {
            AssertNeutral(LightingPalette.MoonColor, "moon");
            AssertNeutral(LightingPalette.NightFillColor, "night fill");
            AssertNeutral(LightingPalette.NightTaken.Fog, "taken night fog");
            AssertNeutral(LightingPalette.Night.Fog, "clean night fog");
            AssertNeutral(LightingPalette.SplitShadows, "shadow split tone");
            Assert.Less(Luma(LightingPalette.MoonColor), 0.75f, "the moon blows pale figures out");
            Assert.Greater(Luma(LightingPalette.NightTaken.Ground), 0.07f, "the taken night ground is too black to read a silhouette on");
        }

        [Test]
        public void LightingPalette_Night_KeepsItsShadowsOpen()
        {
            var looks = new[] { LightingPalette.NightTaken, LightingPalette.Night };
            for (var i = 0; i < looks.Length; i++)
            {
                Assert.Less(looks[i].Contrast, LightingPalette.Gloom.Contrast, "night look " + i + " crushes the ground into black");
                Assert.LessOrEqual(looks[i].Vignette, 0.32f, "night look " + i + " darkens the edges where the horde comes from");
            }
        }

        [Test]
        public void DemoLighting_Aperture_PlayLensKeepsTheFieldSharp()
        {
            var focus = LightingPalette.DefaultFocusDistance;
            Assert.AreEqual(5.6f, DemoLighting.Aperture(300f, 0.6f, focus), 0.1f);
            Assert.AreEqual(1.7f, DemoLighting.Aperture(300f, 2f, focus), 0.1f);
            Assert.Greater(DemoLighting.Aperture(300f, 0.6f, focus), DemoLighting.Aperture(300f, 2f, focus) * 3f);
        }

        [Test]
        public void DemoLighting_ChromaticAberration_OffSoWetEdgesDoNotFringeCopper()
        {
            var host = new GameObject("Lens");
            try
            {
                var data = new UnityEditor.SerializedObject(host.AddComponent<DemoLighting>());
                Assert.AreEqual(0f, data.FindProperty("_chromaticAberration").floatValue, "the lens splits glossy blight edges into copper and blue");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void LightingPalette_ColdLight_IsNeverPurple()
        {
            var aldeia = LightingPalette.Aldeia;
            AssertNotPurple(aldeia.Look.Sky);
            AssertNotPurple(aldeia.Look.Equator);
            AssertNotPurple(aldeia.Look.Ground);
            AssertNotPurple(aldeia.Look.Fog);
            AssertNotPurple(aldeia.Look.Filter);
            AssertNotPurple(aldeia.Sun);
            AssertNotPurple(aldeia.Fill);
            AssertNotPurple(aldeia.Highlights);
        }

        [Test]
        public void LightingPalette_TakenMoods_FollowTheRegionOrder()
        {
            var moods = LightingPalette.TakenMoods();
            Assert.AreEqual(WorldLayout.RegionCount, moods.Length);
            Assert.AreEqual(0f, moods[AldeiaGloom.Region].Reach, 1e-5f, "the valley's light reaches into the taken Aldeia");
            Assert.AreEqual(1f, moods[0].Reach, 1e-5f);
            Assert.AreEqual(LightingPalette.Aldeia.Look.Temperature, moods[AldeiaGloom.Region].Look.Temperature, 1e-5f);
        }

        private static float Luma(Color color)
        {
            return 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b;
        }

        private static void AssertColor(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-5f, "red");
            Assert.AreEqual(expected.g, actual.g, 1e-5f, "green");
            Assert.AreEqual(expected.b, actual.b, 1e-5f, "blue");
        }

        private static void AssertNeutral(Color color, string label)
        {
            Assert.Less(color.b - color.r, 0.16f * Mathf.Max(0.05f, Mathf.Max(color.r, Mathf.Max(color.g, color.b))) + 0.002f, label + " leans blue");
            Assert.Less(Mathf.Abs(color.g - color.r), 0.06f, label + " leans green or red");
        }

        private static void AssertNotPurple(Color color)
        {
            Color.RGBToHSV(color, out var hue, out var saturation, out _);
            var degrees = hue * 360f;
            Assert.IsTrue(saturation < 0.02f || degrees < 245f || degrees > 340f, "hue " + degrees + " leans purple");
        }
    }
}
