using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class CommanderMarkTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _made)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }
            _made.Clear();
        }

        [Test]
        public void CommanderMark_DayAndNight_WarmGoldThenBoneWhite()
        {
            var day = CommanderMark.Tint(0f, 1f);
            var night = CommanderMark.Tint(1f, 1f);
            Assert.Greater(day.r - day.b, 0.5f, "the day mark is not warm gold");
            Assert.Less(night.r - night.b, 0.15f, "the night mark is not bone white");
            Assert.Greater(night.b, 0.8f, "the night mark is too dim to find");
            Assert.AreEqual(1f, night.a, 1e-5f);
            var off = CommanderMark.Tint(0.5f, 0f);
            Assert.AreEqual(0f, off.r + off.g + off.b, 1e-5f, "zero strength still glows");
        }

        [Test]
        public void CommanderMark_Ring_StaysWithinItsBandOnTheGround()
        {
            var mesh = CommanderMark.Ring(0.7f, 0.2f, CommanderMark.Segments);
            _made.Add(mesh);
            Assert.AreEqual(CommanderMark.Segments * 3, mesh.vertexCount);
            Assert.AreEqual(CommanderMark.Segments * 12, mesh.triangles.Length);
            var vertices = mesh.vertices;
            for (var i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i];
                Assert.AreEqual(0f, v.y, 1e-5f, "the mark leaves the ground");
                var radius = new Vector2(v.x, v.z).magnitude;
                Assert.GreaterOrEqual(radius, 0.6f - 1e-4f);
                Assert.LessOrEqual(radius, 0.8f + 1e-4f);
            }
        }

        [Test]
        public void CommanderMark_NoGlowMaterial_BuildsNothingAndTicksSafely()
        {
            var anchor = new GameObject("Mark Anchor");
            _made.Add(anchor);
            var mark = new CommanderMark(anchor.transform, null, 0.7f, 0.2f);
            Assert.IsFalse(mark.Built);
            Assert.AreEqual(0, anchor.transform.childCount);
            Assert.DoesNotThrow(() => mark.Tick(1f, 1f, false));
        }

        [Test]
        public void CommanderMark_Down_HidesTheRingUntilHeRises()
        {
            var anchor = new GameObject("Mark Anchor");
            _made.Add(anchor);
            var shader = Shader.Find("Sprites/Default");
            Assert.IsNotNull(shader);
            var material = new Material(shader);
            _made.Add(material);
            var mark = new CommanderMark(anchor.transform, material, 0.7f, 0.2f);
            Assert.IsTrue(mark.Built);
            Assert.AreEqual(1, anchor.transform.childCount);
            var child = anchor.transform.GetChild(0);
            _made.Add(child.GetComponent<MeshFilter>().sharedMesh);
            Assert.AreEqual(0.05f, child.localPosition.y, 1e-5f);
            mark.Tick(0f, 1f, false);
            Assert.IsFalse(mark.Shown, "the mark stays lit while he is down");
            mark.Tick(0f, 1f, true);
            Assert.IsTrue(mark.Shown, "the mark does not come back when he rises");
        }

        [Test]
        public void CommanderMark_Dispose_DestroysTheRingMeshOnce()
        {
            var anchor = new GameObject("Mark Anchor");
            _made.Add(anchor);
            var material = new Material(Shader.Find("Sprites/Default"));
            _made.Add(material);
            var mark = new CommanderMark(anchor.transform, material, 0.7f, 0.2f);
            var mesh = mark.Mesh;
            Assert.IsTrue(mesh != null, "the mark built no ring mesh");
            Assert.AreSame(mesh, anchor.transform.GetChild(0).GetComponent<MeshFilter>().sharedMesh);
            mark.Dispose();
            Assert.IsTrue(mesh == null, "the ring mesh outlives its mark");
            Assert.IsTrue(mark.Mesh == null);
            Assert.DoesNotThrow(() => mark.Dispose());
        }
    }
}
