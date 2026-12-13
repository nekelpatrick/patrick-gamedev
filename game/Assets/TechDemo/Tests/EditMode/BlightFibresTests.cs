using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class BlightFibresTests
    {
        [Test]
        public void ArcFrame_AnyHeadingAndTilt_IsOrthonormal()
        {
            for (var h = 0; h < 12; h++)
            {
                for (var t = -2; t <= 2; t++)
                {
                    BlightFibres.ArcFrame(h * 0.55f, t * 0.4f, out var side, out var up, out var axis);
                    Assert.AreEqual(1f, side.magnitude, 1e-4f);
                    Assert.AreEqual(1f, up.magnitude, 1e-4f);
                    Assert.AreEqual(1f, axis.magnitude, 1e-4f);
                    Assert.AreEqual(0f, Vector3.Dot(side, up), 1e-4f);
                    Assert.AreEqual(0f, Vector3.Dot(side, axis), 1e-4f);
                    Assert.AreEqual(0f, Vector3.Dot(up, axis), 1e-4f);
                }
            }
        }

        [Test]
        public void ArcDirection_HalfwayAlongTheArc_PassesOverTheTop()
        {
            for (var h = 0; h < 12; h++)
            {
                BlightFibres.ArcFrame(h * 0.55f, BlightFibres.MaxTilt * 3f, out var side, out var up, out var axis);
                var crown = BlightFibres.ArcDirection(side, up, axis, Mathf.PI * 0.5f, 0f);
                Assert.Greater(crown.y, Mathf.Cos(BlightFibres.MaxTilt) - 1e-4f);
                Assert.AreEqual(0f, side.y, 1e-4f);
            }
        }

        [Test]
        public void Tighten_AnyValues_NeverLowersAValue()
        {
            var values = new[] { 1f, 0.4f, 0.9f, 0.2f, 0.95f, 1.1f, 0.3f, 1f };
            var before = (float[])values.Clone();
            BlightFibres.Tighten(values, values.Length, 3);
            for (var i = 0; i < values.Length; i++)
            {
                Assert.GreaterOrEqual(values[i], before[i]);
            }
            Assert.AreEqual(before[0], values[0]);
            Assert.AreEqual(before[values.Length - 1], values[values.Length - 1]);
        }

        [Test]
        public void Tighten_ACreaseBetweenTwoLobes_IsBridged()
        {
            var values = new[] { 1f, 1f, 0.6f, 1f, 1f };
            BlightFibres.Tighten(values, values.Length, 1);
            Assert.AreEqual(1f, values[2], 1e-5f);
        }

        [Test]
        public void Taper_AlongATail_FallsFromFullToZero()
        {
            Assert.AreEqual(1f, BlightFibres.Taper(0f), 1e-5f);
            Assert.AreEqual(0f, BlightFibres.Taper(1f), 1e-5f);
            var last = 1f;
            for (var i = 1; i <= 10; i++)
            {
                var value = BlightFibres.Taper(i / 10f);
                Assert.Less(value, last);
                last = value;
            }
        }

        [Test]
        public void HookWeight_TowardTheTip_TurnsHarder()
        {
            Assert.Greater(BlightFibres.HookWeight(0.9f), BlightFibres.HookWeight(0.5f));
            Assert.Greater(BlightFibres.HookWeight(0.5f), 0f);
            Assert.Greater(BlightFibres.HookWeight(0f), 0f);
        }

        [Test]
        public void Hook_AnyCurl_StaysShortAndLow()
        {
            var builder = new MeshBuilder();
            var random = new SeededRandom(7);
            for (var curl = 40f; curl <= 330f; curl += 70f)
            {
                builder.Begin(1);
                const float length = 4f;
                var height = BlightFibres.Hook(builder, random, Vector3.zero, Vector3.right, length, 0.12f, curl, 5);
                Assert.Greater(height, 0f);
                Assert.LessOrEqual(height, length * BlightFibres.HookShare + 1e-4f);
                Assert.AreEqual((BlightFibres.HookSteps + 1) * 6, builder.VertexCount);
            }
        }

        [Test]
        public void Bind_AroundASac_KeepsEveryFibreOnTheGroundOrAbove()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            var random = new SeededRandom(11);
            BlightLumps.Begin(2, 0.24f, 0.08f);
            BlightLumps.Lobe(Vector3.zero, new Vector3(0.6f, 0.45f, 0.55f));
            BlightLumps.Lobe(new Vector3(0.3f, 0.1f, 0.1f), Vector3.one * 0.4f);
            var center = new Vector3(0f, 0.2f, 0f);
            const float radius = 0.03f;
            BlightFibres.Bind(builder, random, center, -0.2f, 12, radius, 0.3f, 0.8f, 4);
            Assert.Greater(builder.VertexCount, 12 * (BlightFibres.ArcSteps + 1) * 5);
            var mesh = builder.ToMesh("Fibres");
            try
            {
                foreach (var vertex in mesh.vertices)
                {
                    Assert.Greater(vertex.y, -radius * 3f);
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void FibreRadius_AnyMass_ReadsAsCordWithoutSwallowingTheMass()
        {
            for (var size = 0.05f; size < 4f; size += 0.15f)
            {
                var radius = BlightShapes.FibreRadius(size);
                Assert.GreaterOrEqual(radius, BlightShapes.MinFibre - 1e-6f);
                Assert.LessOrEqual(radius, BlightShapes.MaxFibre + 1e-6f);
                Assert.LessOrEqual(radius, Mathf.Max(size, 0.35f) * 0.11f + 1e-6f);
            }
        }

        [Test]
        public void CordWidth_AtThePlayCamera_SpansSixToFourteenPixels()
        {
            var pixelsPerMetre = 1080f / (2f * 27f * Mathf.Tan(14f * Mathf.Deg2Rad));
            Assert.GreaterOrEqual(BlightShapes.MinFibre * 2f * pixelsPerMetre, 6f, "the thinnest cord is a hairline at the game camera");
            Assert.LessOrEqual(BlightShapes.MaxFibre * 2f * pixelsPerMetre, 14f, "the thickest cord reads as a pipe");
        }

        [Test]
        public void SacCord_BiggerSac_BindsWithAThickerCordInsideTheBounds()
        {
            Assert.Greater(BlightShapes.SacCord(0.32f), BlightShapes.SacCord(0.2f));
            for (var bud = 0.02f; bud < 2f; bud += 0.07f)
            {
                var cord = BlightShapes.SacCord(bud);
                Assert.GreaterOrEqual(cord, BlightShapes.MinFibre - 1e-6f);
                Assert.LessOrEqual(cord, BlightShapes.MaxFibre + 1e-6f);
            }
        }

        [Test]
        public void HookBend_AnyCurl_StaysShortOfAHorn()
        {
            for (var curl = -400f; curl <= 400f; curl += 25f)
            {
                var bend = BlightFibres.HookBend(curl);
                Assert.GreaterOrEqual(bend, BlightFibres.MinHookBend);
                Assert.LessOrEqual(bend, BlightFibres.MaxHookBend);
            }
            Assert.Less(BlightFibres.MaxHookBend, 120f, "the root end curls back on itself like a horn");
        }

        [Test]
        public void HookTaper_TowardTheTip_NarrowsToABluntBrokenEnd()
        {
            Assert.AreEqual(1f, BlightFibres.HookTaper(0f), 1e-5f);
            Assert.AreEqual(0f, BlightFibres.HookTaper(1f), 1e-5f);
            var last = 1f;
            for (var i = 1; i < BlightFibres.HookSteps; i++)
            {
                var value = BlightFibres.HookTaper((float)i / BlightFibres.HookSteps);
                Assert.Less(value, last);
                last = value;
            }
            Assert.GreaterOrEqual(last, BlightFibres.BluntTip, "the root end sharpens to a spike");
        }

        [Test]
        public void Bundle_RootAtTheWall_TwistsSeveralStrandsInsteadOfOneHorn()
        {
            var tendril = new MeshBuilder();
            tendril.Begin(1);
            BlightShapes.Tendril(tendril, new SeededRandom(5), Vector3.zero, Vector3.forward, 4f, 0.3f, 80f, 6);
            var bundle = new MeshBuilder();
            bundle.Begin(1);
            var rise = BlightShapes.Bundle(bundle, new SeededRandom(5), Vector3.zero, Vector3.forward, 4f, 0.3f, 80f, 3, 6);
            Assert.Greater(rise, 2f, "the bundle does not rise like a root out of the wall");
            Assert.AreEqual(tendril.VertexCount * 3, bundle.VertexCount, "the bundle is not three strands");
            var mesh = bundle.ToMesh("Bundle");
            try
            {
                var bounds = mesh.bounds;
                Assert.Greater(bounds.size.x + bounds.size.z, 0.3f, "the strands do not wind apart");
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void BundleStrand_MoreStrands_EachThinnerButTogetherThicker()
        {
            Assert.Greater(BlightShapes.BundleStrandShare(2), BlightShapes.BundleStrandShare(3));
            Assert.Greater(BlightShapes.BundleStrandShare(3) * 3f, 1f, "three strands together are thinner than the horn they replace");
            Assert.Less(BlightShapes.BundleStrandShare(3), 0.62f);
        }

        [Test]
        public void FibreCount_MoreDetailOrSize_BindsWithMoreFibres()
        {
            Assert.Greater(BlightShapes.FibreCount(0.8f, 2), BlightShapes.FibreCount(0.8f, 0));
            Assert.Greater(BlightShapes.FibreCount(1.2f, 1), BlightShapes.FibreCount(0.3f, 1));
            Assert.GreaterOrEqual(BlightShapes.FibreCount(0.1f, -1), BlightShapes.MinFibres);
            Assert.LessOrEqual(BlightShapes.FibreCount(5f, 2), BlightShapes.MaxFibres);
            Assert.LessOrEqual(BlightShapes.MaxFibres, 8, "a mass bound by dozens of hairlines reads as fur, not cord");
        }

        [Test]
        public void SacCount_AnyMass_StaysUnderTheBuffer()
        {
            for (var size = 0.1f; size < 5f; size += 0.2f)
            {
                for (var detail = -1; detail <= 3; detail++)
                {
                    var count = BlightShapes.SacCount(size, detail);
                    Assert.GreaterOrEqual(count, 2);
                    Assert.LessOrEqual(count, BlightShapes.MaxSacs);
                }
            }
            Assert.Greater(BlightShapes.SacCount(1.2f, 1), BlightShapes.SacCount(0.3f, 1));
        }

        [Test]
        public void SacDirection_AnyRise_SitsOnTheUpperFlankAndSpreadsAround()
        {
            var sum = Vector3.zero;
            for (var i = 0; i < 8; i++)
            {
                var direction = BlightShapes.SacDirection(i, 0.4f, i / 7f);
                Assert.AreEqual(1f, direction.magnitude, 1e-4f);
                Assert.GreaterOrEqual(direction.y, Mathf.Sin(BlightShapes.MinSacElevation) - 1e-4f);
                Assert.LessOrEqual(direction.y, Mathf.Sin(BlightShapes.MaxSacElevation) + 1e-4f);
                sum += new Vector3(direction.x, 0f, direction.z);
            }
            Assert.Less(sum.magnitude / 8f, 0.25f, "the sacs bunch on one side");
        }
    }
}
