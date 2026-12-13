using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace PatrickGamedev.Core.Tests
{
    public class MeshBuilderTests
    {
        private const float Tolerance = 1e-5f;

        private readonly List<Mesh> _meshes = new List<Mesh>();

        [TearDown]
        public void DestroyMeshes()
        {
            foreach (var mesh in _meshes)
            {
                Object.DestroyImmediate(mesh);
            }
            _meshes.Clear();
        }

        [TestCase(true, 24, 36)]
        [TestCase(false, 20, 30)]
        public void Box_BottomFlag_EmitsSixOrFiveFaces(bool bottom, int vertices, int indices)
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Box(new Vector3(1f, 2f, -3f), new Vector3(2f, 1f, 3f), bottom);
            var mesh = Build(builder, "box");
            Assert.AreEqual(vertices, mesh.vertexCount);
            Assert.AreEqual(indices, mesh.GetIndices(0).Length);
        }

        [Test]
        public void Box_AnyFace_PointsAwayFromCenter()
        {
            var center = new Vector3(1f, 2f, -3f);
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Box(center, new Vector3(2f, 1f, 3f), true);
            AssertFacesPointAwayFrom(Build(builder, "box"), center);
        }

        [TestCase(0.1f, 1f, 0.05f)]
        [TestCase(0f, -1f, 0.12f)]
        [TestCase(0f, 1f, 0f)]
        [TestCase(1f, 0.2f, 0f)]
        public void Spike_NearVerticalAxis_KeepsItsBaseRingSquareToTheAxis(float x, float y, float z)
        {
            var up = new Vector3(x, y, z).normalized;
            var basePosition = new Vector3(2f, 1f, -1f);
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Spike(basePosition, up, 3f, 0.5f, 0f, 6, 0.3f, false);
            var mesh = Build(builder, "spike");
            var tip = basePosition + up * 3f;
            var ring = 0;
            foreach (var vertex in mesh.vertices)
            {
                if ((vertex - tip).sqrMagnitude < 1e-6f)
                {
                    continue;
                }
                ring++;
                var offset = vertex - basePosition;
                Assert.AreEqual(0f, Vector3.Dot(offset, up), 1e-4f, "a base ring vertex leaves the plane square to the axis");
                Assert.AreEqual(0.5f, offset.magnitude, 1e-4f, "a base ring vertex is off the radius");
            }
            Assert.Greater(ring, 0);
        }

        [Test]
        public void Beam_NearVerticalAxis_KeepsItsWidth()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Beam(Vector3.zero, new Vector3(0.05f, 2f, 0.2f), 0.4f, 0.4f);
            var mesh = Build(builder, "beam");
            var up = new Vector3(0.05f, 2f, 0.2f).normalized;
            foreach (var vertex in mesh.vertices)
            {
                var along = Vector3.Dot(vertex, up);
                var across = vertex - up * along;
                var atBase = Mathf.Abs(along) < 1e-3f;
                var atTop = Mathf.Abs(along - new Vector3(0.05f, 2f, 0.2f).magnitude) < 1e-3f;
                Assert.IsTrue(atBase || atTop, "a beam corner is off its end planes");
                Assert.AreEqual(0.2f * Mathf.Sqrt(2f), across.magnitude, 1e-4f, "a beam corner is off its half diagonal");
            }
        }

        [Test]
        public void QuadAndTriangle_DegenerateCorners_AddNothing()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            var point = new Vector3(1f, 2f, 3f);
            builder.Quad(point, point, point, point);
            builder.Quad(Vector3.zero, Vector3.right, Vector3.right * 2f, Vector3.right * 3f);
            builder.Triangle(Vector3.zero, Vector3.up, Vector3.up * 2f);
            Assert.AreEqual(0, builder.VertexCount);
        }

        [Test]
        public void Quad_PlacedAndTiled_ProjectsUvFromLocalPosition()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Tile(4f);
            builder.Offset(new Vector2(0.25f, 0.5f));
            builder.Place(new Vector3(10f, 0f, 10f));
            builder.Quad(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(2f, 0f, 1f), new Vector3(2f, 0f, 0f));
            var mesh = Build(builder, "tiled");
            Assert.AreEqual(new Vector3(12f, 0f, 11f), mesh.vertices[2]);
            Assert.AreEqual(new Vector2(0.75f, 0.75f), mesh.uv[2]);
        }

        [Test]
        public void Place_PositionAndRotation_TransformsVerticesAndNormals()
        {
            var position = new Vector3(4f, -1f, 2.5f);
            var rotation = Quaternion.Euler(30f, 45f, 10f);
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Place(position, rotation);
            builder.Quad(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, 0f));
            var mesh = Build(builder, "placed");
            AssertClose(rotation * new Vector3(1f, 0f, 1f) + position, mesh.vertices[2]);
            AssertClose(rotation * Vector3.up, mesh.normals[2]);
        }

        [Test]
        public void Submesh_IndexPastCount_ClampsToLastSubmesh()
        {
            var builder = new MeshBuilder();
            builder.Begin(2);
            builder.Submesh(5);
            builder.Triangle(Vector3.zero, Vector3.up, Vector3.right);
            var mesh = Build(builder, "clamped");
            Assert.AreEqual(2, mesh.subMeshCount);
            Assert.AreEqual(0, mesh.GetIndices(0).Length);
            Assert.AreEqual(3, mesh.GetIndices(1).Length);
        }

        [Test]
        public void Begin_SubmeshCountAboveCap_ClampsToConstructorCap()
        {
            var builder = new MeshBuilder(2);
            builder.Begin(6);
            builder.Submesh(6);
            builder.Triangle(Vector3.zero, Vector3.up, Vector3.right);
            var mesh = Build(builder, "capped");
            Assert.AreEqual(2, builder.MaxSubmeshes);
            Assert.AreEqual(2, mesh.subMeshCount);
            Assert.AreEqual(3, mesh.GetIndices(1).Length);
        }

        [Test]
        public void Paint_ColorSet_TintsFollowingVerticesUntilBegin()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Triangle(Vector3.zero, Vector3.up, Vector3.right);
            builder.Paint(Color.red);
            builder.Triangle(Vector3.zero, Vector3.up, Vector3.right);
            var painted = Build(builder, "painted").colors;
            builder.Begin(1);
            builder.Triangle(Vector3.zero, Vector3.up, Vector3.right);
            var reset = Build(builder, "reset").colors;
            Assert.AreEqual(Color.white, painted[2]);
            Assert.AreEqual(Color.red, painted[3]);
            Assert.AreEqual(Color.white, reset[0]);
        }

        [Test]
        public void Shaft_KnownSeed_MatchesDemoGeometry()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Shaft(new Vector3(1f, 0f, 2f), 0.5f, 2f, 7, 0.3f, 0.4f, 17, Mathf.PI / 8f);
            var vertices = Build(builder, "shaft").vertices;
            Assert.AreEqual(49, vertices.Length);
            AssertClose(new Vector3(1.4619398f, 1.6325929f, 2.1913416f), vertices[1]);
            AssertClose(new Vector3(0.91372216f, 2.0413454f, 2.025615f), vertices[28]);
        }

        [Test]
        public void Lathe_SmoothProfile_DuplicatesSeamColumn()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Lathe(new[] { new Vector2(0.5f, 0f), new Vector2(0.8f, 0.5f), new Vector2(0.3f, 1.2f) }, 12, true, 0.3f);
            var mesh = Build(builder, "lathe");
            var vertices = mesh.vertices;
            var uvs = mesh.uv;
            Assert.AreEqual(3 * 13, vertices.Length);
            for (var ring = 0; ring < 3; ring++)
            {
                var first = ring * 13;
                var last = first + 12;
                AssertClose(vertices[first], vertices[last]);
                Assert.AreEqual(Mathf.PI * 2f * 0.8f * 0.5f, uvs[last].x - uvs[first].x, Tolerance);
            }
        }

        [Test]
        public void Lathe_SmoothProfileTouchingTheAxis_EmitsNoDegenerateTriangles()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.6f, 0.5f), new Vector2(0f, 1.2f) }, 8, true, 0f);
            var mesh = Build(builder, "spindle");
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            Assert.AreEqual(2 * 8 * 3, triangles.Length);
            for (var i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var area = Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a).magnitude;
                Assert.Greater(area, Tolerance, "triangle " + i / 3 + " has no area");
            }
            AssertFacesPointAwayFrom(mesh, new Vector3(0f, 0.6f, 0f));
        }

        [TestCase(91)]
        [TestCase(92)]
        [TestCase(-7)]
        public void Rock_AnySeed_FacesPointAwayFromCenter(int seed)
        {
            var center = new Vector3(7.5f, 0.3f, 2.5f);
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Rock(center, new Vector3(1.4f, 1f, 1.2f), seed, 0.3f, 0.3f);
            var mesh = Build(builder, "rock");
            Assert.Greater(mesh.vertexCount, 0);
            AssertFacesPointAwayFrom(mesh, center);
        }

        [Test]
        public void Link_FewerThanThreeSegmentsOrNoRadius_AddsNothing()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Link(0.1f, 0.2f, 0.02f, 2, 6);
            builder.Link(0.1f, 0.2f, 0.02f, 12, 0);
            builder.Link(0f, 0.2f, 0.02f, 12, 6);
            Assert.AreEqual(0, builder.VertexCount);
        }

        [TestCase(0f)]
        [TestCase(-0.02f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Link_ThicknessNotFinitePositive_AddsNothing(float thickness)
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Link(0.1f, 0.2f, thickness, 12, 6);
            Assert.AreEqual(0, builder.VertexCount);
        }

        [Test]
        public void Link_RadiusNaNOrInfinite_AddsNothing()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Link(float.NaN, 0.2f, 0.02f, 12, 6);
            builder.Link(0.1f, float.PositiveInfinity, 0.02f, 12, 6);
            Assert.AreEqual(0, builder.VertexCount);
        }

        [Test]
        public void ToMesh_MoreThan65000Vertices_UsesUInt32Indices()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Link(1f, 2f, 0.1f, 300, 255);
            var mesh = Build(builder, "large");
            Assert.AreEqual(301 * 256, mesh.vertexCount);
            Assert.Greater(mesh.vertexCount, MeshBuilder.MaxUInt16Vertices);
            Assert.AreEqual(IndexFormat.UInt32, mesh.indexFormat);
        }

        [Test]
        public void WriteTo_ReusedLargeMesh_ReplacesGeometryAndRestoresUInt16()
        {
            var builder = new MeshBuilder();
            builder.Begin(2);
            builder.Link(1f, 2f, 0.1f, 300, 255);
            var mesh = Build(builder, "reused");
            builder.Begin(1);
            builder.Triangle(Vector3.zero, Vector3.up, Vector3.right);
            builder.WriteTo(mesh);
            Assert.AreEqual(3, mesh.vertexCount);
            Assert.AreEqual(1, mesh.subMeshCount);
            Assert.AreEqual(IndexFormat.UInt16, mesh.indexFormat);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, mesh.GetIndices(0));
        }

        private Mesh Build(MeshBuilder builder, string name)
        {
            var mesh = builder.ToMesh(name);
            _meshes.Add(mesh);
            return mesh;
        }

        private static void AssertFacesPointAwayFrom(Mesh mesh, Vector3 center)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            for (var i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var b = vertices[triangles[i + 1]];
                var c = vertices[triangles[i + 2]];
                var winding = Vector3.Cross(b - a, c - a);
                Assert.Greater(Vector3.Dot(winding, (a + b + c) / 3f - center), 0f, "triangle " + i / 3 + " faces the center");
                Assert.Greater(Vector3.Dot(winding, normals[triangles[i]]), 0f, "triangle " + i / 3 + " winds against its normal");
            }
        }

        private static void AssertClose(Vector3 expected, Vector3 actual)
        {
            Assert.Less(Vector3.Distance(expected, actual), Tolerance, "expected " + expected.ToString("F6") + " but was " + actual.ToString("F6"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Lathe_SegmentsAboveTheCap_BuildsMaxSegments(bool smooth)
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Lathe(new[] { new Vector2(0.5f, 0f), new Vector2(0.4f, 1f) }, int.MaxValue, smooth, 0f);
            var expected = smooth ? 2 * (MeshBuilder.MaxSegments + 1) : 4 * MeshBuilder.MaxSegments;
            Assert.AreEqual(expected, builder.VertexCount);
        }

        [Test]
        public void Lathe_NullOrShortProfile_AddsNothing()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Lathe(null, 12, true, 0f);
            builder.Lathe(new[] { new Vector2(0.5f, 0f) }, 12, true, 0f);
            Assert.AreEqual(0, builder.VertexCount);
        }

        [Test]
        public void Link_SegmentsAboveTheCap_BuildsMaxSegments()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Link(1f, 2f, 0.1f, int.MaxValue, 3);
            Assert.AreEqual((MeshBuilder.MaxSegments + 1) * 4, builder.VertexCount);
        }

        [Test]
        public void VertexAndFace_PlacedAndTiled_BuildTheTriangleGiven()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            builder.Tile(2f);
            builder.Place(new Vector3(1f, 0f, 0f));
            var a = builder.Vertex(Vector3.zero, Vector3.up, Vector2.zero);
            var b = builder.Vertex(Vector3.forward, Vector3.up, new Vector2(0f, 2f));
            var c = builder.Vertex(Vector3.right, Vector3.up, new Vector2(2f, 0f));
            builder.Face(a, b, c);
            var mesh = Build(builder, "faces");
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, mesh.GetIndices(0));
            AssertClose(new Vector3(1f, 0f, 0f), mesh.vertices[0]);
            AssertClose(Vector3.up, mesh.normals[1]);
            Assert.AreEqual(1f, mesh.uv[2].x, Tolerance);
            Assert.AreEqual(1f, mesh.uv[1].y, Tolerance);
        }

        [Test]
        public void Face_IndexOutsideTheVertices_ThrowsAndAddsNothing()
        {
            var builder = new MeshBuilder();
            builder.Begin(1);
            var a = builder.Vertex(Vector3.zero, Vector3.up, Vector2.zero);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => builder.Face(a, a + 1, a));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => builder.Face(-1, a, a));
            var mesh = Build(builder, "no faces");
            Assert.AreEqual(0, mesh.GetIndices(0).Length);
        }
    }
}
