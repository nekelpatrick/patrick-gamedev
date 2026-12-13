using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public sealed class BlightLumpsTests
    {
        private static readonly Vector3[] Directions =
        {
            Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back,
            new Vector3(1f, 1f, 1f).normalized, new Vector3(-1f, 0.4f, 0.7f).normalized, new Vector3(0.2f, -0.9f, -0.3f).normalized
        };

        [Test]
        public void Sphere_EachLevel_HasTheIcosphereCounts()
        {
            var points = new[] { 12, 42, 162, 642 };
            var faces = new[] { 20, 80, 320, 1280 };
            for (var level = 0; level <= BlightLumps.MaxLevel; level++)
            {
                Assert.AreEqual(points[level], BlightLumps.PointCount(level));
                Assert.AreEqual(faces[level], BlightLumps.FaceCount(level));
            }
        }

        [Test]
        public void Sphere_EveryPoint_IsUnitLength()
        {
            for (var i = 0; i < BlightLumps.PointCount(BlightLumps.MaxLevel); i++)
            {
                Assert.AreEqual(1f, BlightLumps.Point(BlightLumps.MaxLevel, i).magnitude, 1e-4f);
            }
        }

        [Test]
        public void Sphere_EveryFace_FacesOutward()
        {
            for (var level = 0; level <= BlightLumps.MaxLevel; level++)
            {
                for (var f = 0; f < BlightLumps.FaceCount(level); f++)
                {
                    var a = BlightLumps.Point(level, BlightLumps.Corner(level, f, 0));
                    var b = BlightLumps.Point(level, BlightLumps.Corner(level, f, 1));
                    var c = BlightLumps.Point(level, BlightLumps.Corner(level, f, 2));
                    Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c), 0f, "face " + f + " at level " + level);
                }
            }
        }

        [Test]
        public void Sphere_EveryEdge_IsSharedByTwoOpposedFaces()
        {
            for (var level = 0; level <= BlightLumps.MaxLevel; level++)
            {
                var edges = new HashSet<long>();
                for (var f = 0; f < BlightLumps.FaceCount(level); f++)
                {
                    for (var k = 0; k < 3; k++)
                    {
                        long from = BlightLumps.Corner(level, f, k);
                        long to = BlightLumps.Corner(level, f, (k + 1) % 3);
                        Assert.IsTrue(edges.Add((from << 32) | to), "edge used twice in one direction at level " + level);
                    }
                }
                foreach (var edge in edges)
                {
                    var reverse = ((edge & 0xffffffffL) << 32) | (edge >> 32);
                    Assert.IsTrue(edges.Contains(reverse), "open edge at level " + level);
                }
            }
        }

        [Test]
        public void Reach_CenteredSphere_EqualsTheRadius()
        {
            foreach (var direction in Directions)
            {
                Assert.AreEqual(0.7f, BlightLumps.Reach(direction, Vector3.zero, Vector3.one * 0.7f), 1e-4f);
            }
        }

        [Test]
        public void Lobe_CenterOutsideItsOwnShell_IsPulledBackOverTheOrigin()
        {
            BlightLumps.Begin(1, 0f, 0f);
            var center = BlightLumps.Lobe(new Vector3(3f, 0f, 0f), Vector3.one);
            Assert.LessOrEqual(center.magnitude, BlightLumps.Inside + 1e-4f);
            foreach (var direction in Directions)
            {
                Assert.Greater(BlightLumps.Reach(direction, center, Vector3.one), 0f);
            }
        }

        [Test]
        public void Lobe_PastTheCap_IsIgnored()
        {
            BlightLumps.Begin(1, 0f, 0f);
            for (var i = 0; i < BlightLumps.MaxLobes + 3; i++)
            {
                BlightLumps.Lobe(Vector3.zero, Vector3.one);
            }
            Assert.AreEqual(BlightLumps.MaxLobes, BlightLumps.LobeCount);
        }

        [Test]
        public void Hull_AnyDirection_StaysBetweenTheCreaseFloorAndTheWidestLobe()
        {
            var a = new Vector3(0.3f, 0.1f, 0f);
            var b = new Vector3(-0.25f, 0f, 0.2f);
            var ra = new Vector3(0.6f, 0.5f, 0.55f);
            var rb = new Vector3(0.5f, 0.45f, 0.6f);
            BlightLumps.Begin(1, 0f, 0f);
            a = BlightLumps.Lobe(a, ra);
            b = BlightLumps.Lobe(b, rb);
            for (var i = 0; i < BlightLumps.PointCount(2); i++)
            {
                var d = BlightLumps.Point(2, i);
                var widest = Mathf.Max(BlightLumps.Reach(d, a, ra), BlightLumps.Reach(d, b, rb));
                var hull = BlightLumps.Hull(d);
                Assert.LessOrEqual(hull, widest + 1e-5f);
                Assert.GreaterOrEqual(hull, widest * (1f - BlightLumps.CreaseDepth) - 1e-5f);
            }
        }

        [Test]
        public void Hull_WhereTwoEqualLobesMeet_DipsIntoACrease()
        {
            BlightLumps.Begin(1, 0f, 0f);
            BlightLumps.Lobe(new Vector3(0.3f, 0f, 0f), Vector3.one * 0.5f);
            BlightLumps.Lobe(new Vector3(-0.3f, 0f, 0f), Vector3.one * 0.5f);
            var seam = BlightLumps.Hull(Vector3.forward);
            var crown = BlightLumps.Hull(Vector3.right);
            var widest = BlightLumps.Reach(Vector3.forward, new Vector3(0.3f, 0f, 0f), Vector3.one * 0.5f);
            Assert.Less(seam, widest * (1f - BlightLumps.CreaseDepth * 0.9f));
            Assert.AreEqual(0.8f, crown, 1e-3f);
        }

        [Test]
        public void Billow_AnyDirection_StaysInTheUnitRange()
        {
            for (var i = 0; i < BlightLumps.PointCount(3); i++)
            {
                var value = BlightLumps.Billow(BlightLumps.Point(3, i), 17, BlightLumps.CoarseFrequency);
                Assert.GreaterOrEqual(value, 0f);
                Assert.LessOrEqual(value, 1f);
            }
        }

        [Test]
        public void Radius_WithNoise_StaysInsideTheNoiseBand()
        {
            const float coarse = 0.24f;
            const float fine = 0.08f;
            BlightLumps.Begin(5, coarse, fine);
            BlightLumps.Lobe(Vector3.zero, new Vector3(0.8f, 0.6f, 0.7f));
            BlightLumps.Lobe(new Vector3(0.3f, 0.2f, 0f), Vector3.one * 0.5f);
            for (var i = 0; i < BlightLumps.PointCount(3); i++)
            {
                var d = BlightLumps.Point(3, i);
                var hull = BlightLumps.Hull(d);
                var radius = BlightLumps.Radius(d);
                Assert.GreaterOrEqual(radius, hull * (1f - (coarse + fine) * 0.5f) - 1e-5f);
                Assert.LessOrEqual(radius, hull * (1f + (coarse + fine) * 0.5f) + 1e-5f);
                Assert.Greater(radius, 0f);
            }
        }

        [Test]
        public void Sac_OnAFloor_SquashesTheUnderside()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            BlightLumps.Begin(3, 0.2f, 0.05f);
            BlightLumps.Lobe(Vector3.zero, Vector3.one * 0.5f);
            const float floor = -0.2f;
            var center = new Vector3(1f, 2f, 3f);
            var top = BlightLumps.Sac(builder, center, floor, 2);
            Assert.AreEqual(BlightLumps.PointCount(2), builder.VertexCount);
            var mesh = builder.ToMesh("Sac");
            try
            {
                var lowest = float.MaxValue;
                var highest = float.MinValue;
                foreach (var vertex in mesh.vertices)
                {
                    lowest = Mathf.Min(lowest, vertex.y);
                    highest = Mathf.Max(highest, vertex.y);
                }
                Assert.AreEqual(highest, top, 1e-4f);
                Assert.Greater(lowest, center.y + floor - 0.5f * 0.2f);
                Assert.AreEqual(BlightLumps.FaceCount(2) * 3, mesh.triangles.Length);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
