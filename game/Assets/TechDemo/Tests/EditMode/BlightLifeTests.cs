using NUnit.Framework;

namespace TechDemo.Tests
{
    public sealed class BlightLifeTests
    {
        private const int Samples = 2000;

        [TestCase(BlightMaterials.FleshPath)]
        [TestCase(BlightMaterials.BonePath)]
        [TestCase(BlightMaterials.SinewPath)]
        [TestCase(BlightMaterials.CrustPath)]
        public void LivingGrowth_Material_KeepsRedOffItsSkin(string resourcePath)
        {
            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/TechDemo/Resources/" + resourcePath + ".mat");
            Assert.IsNotNull(material, resourcePath + " is missing");
            Assert.AreEqual(0f, material.GetFloat("_VeinAmount"), 1e-4f, resourcePath + " draws red veins on the growth");
            Assert.LessOrEqual(material.GetFloat("_CreaseGlow"), TechDemo.Editor.BlightAssets.LivingCreaseGlow + 1e-4f, resourcePath + " glows red in every crease");
            Assert.LessOrEqual(material.GetFloat("_HeatReach"), TechDemo.Editor.BlightAssets.LivingHeatReach + 1e-4f, resourcePath + " carries the mouth's heat too far");
        }

        [TestCase(BlightMaterials.FleshPath)]
        [TestCase(BlightMaterials.BonePath)]
        [TestCase(BlightMaterials.SinewPath)]
        [TestCase(BlightMaterials.CrustPath)]
        public void FleshPad_LivingMaterial_CoversItsHeartbeatSwell(string resourcePath)
        {
            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/TechDemo/Resources/" + resourcePath + ".mat");
            Assert.IsNotNull(material, resourcePath + " is missing");
            var swell = material.GetFloat("_SwellSize") * (material.GetFloat("_Breath") + (1f + BlightLife.DubStrength) * material.GetFloat("_HeartSwell"));
            Assert.LessOrEqual(swell, BlightLife.SwellPad + 1e-4f, resourcePath + " swells past its padded bounds and pops out of view");
        }

        [Test]
        public void MaterialReset_DriftedState_ReturnsToTheShaderState()
        {
            var shader = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Shader>(TechDemo.Editor.BlightAssets.ShaderPath);
            Assert.IsNotNull(shader, "the blight shader is missing");
            var material = new UnityEngine.Material(shader);
            try
            {
                material.renderQueue = 3000;
                material.EnableKeyword("_STRAY_KEYWORD");
                material.SetShaderPassEnabled("ShadowCaster", false);
                material.SetOverrideTag("StrayTag", "Stray");
                TechDemo.Editor.BlightAssets.ResetMaterialState(material);
                Assert.AreEqual(shader.renderQueue, material.renderQueue, "the queue stayed overridden");
                Assert.AreEqual(0, material.shaderKeywords.Length, "a stray keyword survived");
                Assert.IsTrue(material.GetShaderPassEnabled("ShadowCaster"), "the shadow pass stayed off");
                Assert.AreEqual(string.Empty, material.GetTag("StrayTag", false, string.Empty), "the override tag survived");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void HeartSwell_Crust_MovesFarEnoughToReadAtTheCamera()
        {
            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/TechDemo/Resources/" + BlightMaterials.CrustPath + ".mat");
            Assert.IsNotNull(material, "the crust material is missing");
            var beat = material.GetFloat("_SwellSize") * (1f + BlightLife.DubStrength) * material.GetFloat("_HeartSwell");
            Assert.GreaterOrEqual(beat, 0.3f, "the crust's heartbeat moves it less than a third of a metre, so only its colour can show it is alive");
        }

        [Test]
        public void FleshPad_MassWithoutTendrils_CoversHeaveAndSwell()
        {
            var pad = BlightLife.FleshPad(0f, 1.2f);
            Assert.GreaterOrEqual(pad, BlightLife.HeaveCap + BlightLife.SwellPad - 0.0001f, "a mass heaves past its bounds");
            Assert.Less(pad, 1f, "a mass without tendrils is padded like a tendril");
        }

        [Test]
        public void FleshPad_LongerTendril_PadsFurther()
        {
            var share = BlightLife.DeformShare(0.06f, 0.75f, 0.35f);
            var shortPad = BlightLife.FleshPad(1f, share);
            var longPad = BlightLife.FleshPad(3f, share);
            Assert.Greater(longPad, shortPad, "a longer tendril reaches no further");
            Assert.GreaterOrEqual(longPad - shortPad, 2f * share - 0.0001f, "the pad does not grow with the tendril's reach");
        }

        [Test]
        public void Padded_Bounds_GrowByThePadOnEverySide()
        {
            var bounds = new UnityEngine.Bounds(new UnityEngine.Vector3(1f, 2f, 3f), new UnityEngine.Vector3(2f, 4f, 6f));
            var padded = BlightLife.Padded(bounds, 0.5f);
            Assert.AreEqual(bounds.center, padded.center, "padding moved the bounds");
            Assert.AreEqual(bounds.extents.x + 0.5f, padded.extents.x, 0.0001f);
            Assert.AreEqual(bounds.extents.y + 0.5f, padded.extents.y, 0.0001f);
            Assert.AreEqual(bounds.extents.z + 0.5f, padded.extents.z, 0.0001f);
            Assert.AreEqual(bounds.extents.x, BlightLife.Padded(bounds, -1f).extents.x, 0.0001f, "a negative pad shrank the bounds");
        }

        [Test]
        public void Heartbeat_OnePeriod_HasTwoBeatsWithTheSecondWeaker()
        {
            var peaks = 0;
            var first = 0f;
            var second = 0f;
            var previous = BlightLife.Heartbeat(0f);
            var current = BlightLife.Heartbeat(1f / Samples);
            for (var i = 2; i <= Samples; i++)
            {
                var next = BlightLife.Heartbeat((float)i / Samples);
                if (current > previous && current >= next && current > 0.3f)
                {
                    peaks++;
                    if (peaks == 1)
                    {
                        first = current;
                    }
                    else if (peaks == 2)
                    {
                        second = current;
                    }
                }
                previous = current;
                current = next;
            }
            Assert.AreEqual(2, peaks, "a heartbeat is a lub and a dub");
            Assert.Greater(first, second, "the dub follows weaker than the lub");
            Assert.Greater(second, 0.4f, "the dub still reads");
        }

        [Test]
        public void Heartbeat_BetweenBeats_RestsNearZero()
        {
            Assert.Less(BlightLife.Heartbeat(0.6f), 0.02f);
            Assert.Less(BlightLife.Heartbeat(0.9f), 0.02f);
            Assert.Less(BlightLife.Heartbeat(0f), 0.02f);
        }

        [Test]
        public void Heartbeat_AcrossThePeriodWrap_HasNoJump()
        {
            Assert.AreEqual(BlightLife.Heartbeat(0.9999f), BlightLife.Heartbeat(0f), 0.01f);
        }

        [Test]
        public void Wave_FartherFromTheMouth_ArrivesLater()
        {
            var distance = 6f;
            var delay = distance / BlightLife.BeatWavelength * BlightLife.BeatPeriod;
            for (var i = 0; i < 20; i++)
            {
                var time = 3f + i * 0.083f;
                Assert.AreEqual(BlightLife.Wave(time, 0f), BlightLife.Wave(time + delay, distance), 1e-3f);
            }
        }

        [Test]
        public void Wave_OnePeriodLater_Repeats()
        {
            for (var i = 0; i < 20; i++)
            {
                var time = 1f + i * 0.13f;
                Assert.AreEqual(BlightLife.Wave(time, 4f), BlightLife.Wave(time + BlightLife.BeatPeriod, 4f), 1e-3f);
            }
        }

        [Test]
        public void Breath_AnyPlaceAndTime_StaysWithinUnitSwing()
        {
            for (var i = 0; i < 200; i++)
            {
                var value = BlightLife.Breath(i * 0.37f, i * 1.3f - 40f, 60f - i * 0.9f);
                Assert.LessOrEqual(value, 1f);
                Assert.GreaterOrEqual(value, -1f);
            }
        }

        [Test]
        public void Breath_NeighbouringMasses_AreOutOfPhase()
        {
            Assert.Greater(System.Math.Abs(BlightLife.Breath(2f, 0f, 0f) - BlightLife.Breath(2f, 5f, 3f)), 0.05f);
        }

        [Test]
        public void Reach_TargetBeyondRange_StaysStill()
        {
            Assert.AreEqual(0f, BlightLife.Reach(4.5f, 4f, 1f));
            Assert.AreEqual(0f, BlightLife.Reach(4f, 4f, 1f));
        }

        [Test]
        public void Reach_TargetInsideRange_NeverCrossesTheGap()
        {
            for (var i = 1; i < 40; i++)
            {
                var distance = i * 0.1f;
                var reach = BlightLife.Reach(distance, 4f, 3f);
                Assert.LessOrEqual(reach, distance * BlightLife.ReachShare + 1e-5f);
                Assert.GreaterOrEqual(reach, 0f);
            }
        }

        [Test]
        public void Reach_CloserTarget_PullsHarderUpToTheCap()
        {
            Assert.Greater(BlightLife.Reach(2f, 4f, 0.8f), BlightLife.Reach(3.5f, 4f, 0.8f));
            Assert.LessOrEqual(BlightLife.Reach(2f, 4f, 0.8f), 0.8f);
        }

        [Test]
        public void Heave_AtThePivot_StaysPut()
        {
            Assert.AreEqual(0f, BlightLife.Heave(0f, 0.1f), 1e-6f);
            Assert.AreEqual(0f, BlightLife.Heave(2f, 0f), 1e-6f);
        }

        [Test]
        public void Heave_SmallMass_ScalesWithItsSize()
        {
            Assert.AreEqual(0.08f, BlightLife.Heave(1f, 0.08f), 1e-5f);
            Assert.AreEqual(-0.04f, BlightLife.Heave(0.5f, -0.08f), 1e-5f);
        }

        [Test]
        public void Heave_LongRoots_NeverSlideFartherThanTheCap()
        {
            for (var i = 0; i < 50; i++)
            {
                var value = BlightLife.Heave(i * 0.4f, 0.12f);
                Assert.LessOrEqual(value, BlightLife.HeaveCap + 1e-6f);
            }
            Assert.Greater(BlightLife.HeaveCap, 0.1f, "a breath under a tenth of a metre does not read at the game camera");
        }

        [Test]
        public void Heave_FarFromThePivot_FadesToRest()
        {
            Assert.AreEqual(0f, BlightLife.Heave(BlightLife.HeaveReach * 1.6f, 0.1f), 1e-6f);
            Assert.AreEqual(0f, BlightLife.Heave(40f, 0.1f), 1e-6f);
            Assert.Greater(BlightLife.Heave(BlightLife.HeaveReach * 1.2f, 0.1f), 0f);
        }

        [Test]
        public void Recoil_AtImpact_SnapsShutWithinSnapTime()
        {
            Assert.AreEqual(0f, BlightLife.Recoil(-0.1f));
            Assert.AreEqual(0f, BlightLife.Recoil(0f));
            Assert.AreEqual(1f, BlightLife.Recoil(BlightLife.SnapSeconds), 1e-4f);
            Assert.Less(BlightLife.SnapSeconds, 0.15f, "a flinch is sharp");
        }

        [Test]
        public void Recoil_AfterRecovery_ReturnsToRest()
        {
            Assert.AreEqual(0f, BlightLife.Recoil(BlightLife.SnapSeconds + BlightLife.RecoverSeconds));
            Assert.AreEqual(0f, BlightLife.Recoil(10f));
        }

        [Test]
        public void Recoil_DuringRecovery_EasesBackMonotonically()
        {
            var previous = BlightLife.Recoil(BlightLife.SnapSeconds);
            for (var i = 1; i <= 50; i++)
            {
                var value = BlightLife.Recoil(BlightLife.SnapSeconds + BlightLife.RecoverSeconds * i / 50f);
                Assert.LessOrEqual(value, previous);
                previous = value;
            }
        }

        [Test]
        public void Flash_AfterBurn_StartsBrightAndFadesWithinASecond()
        {
            Assert.AreEqual(1f, BlightLife.Flash(0f), 1e-5f);
            Assert.Less(BlightLife.Flash(1f), 0.01f);
            Assert.AreEqual(0f, BlightLife.Flash(-1f));
            Assert.Greater(BlightLife.Flash(0.1f), BlightLife.Flash(0.3f));
        }

        [Test]
        public void TendrilReach_NoDeform_IsTheRestReachPlusTheHeaveCap()
        {
            Assert.AreEqual(2f + BlightLife.HeaveCap, BlightLife.TendrilReach(2f, 0f), 1e-5f);
            Assert.AreEqual(BlightLife.HeaveCap, BlightLife.TendrilReach(-1f, -3f), 1e-5f);
        }

        [Test]
        public void TendrilReach_FullDeform_CoversSwayReachAndRecoil()
        {
            var share = BlightLife.DeformShare(0.06f, 0.75f, 0.35f);
            Assert.AreEqual(BlightLife.SwayPeak * 0.06f + 0.75f + 0.35f, share, 1e-5f);
            var span = 1.9f;
            var push = BlightLife.SwayPeak * 0.06f * span + 0.75f * span + 0.35f * span;
            Assert.GreaterOrEqual(BlightLife.TendrilReach(span, share), span + push + BlightLife.HeaveCap - 1e-4f);
        }
    }
}
