using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TechDemo.Tests
{
    public class ModelPoseTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void Clean()
        {
            for (var i = 0; i < _made.Count; i++)
            {
                Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
        }

        [Test]
        public void Pose_AppliedToAMovedChain_RestoresEveryBoneButTheRoot()
        {
            var bones = Chain();
            var pose = ModelPose.Capture(bones);
            bones[0].localPosition = new Vector3(5f, 0f, 0f);
            bones[1].localRotation = Quaternion.Euler(0f, 0f, 80f);
            bones[2].localPosition = new Vector3(0f, 3f, 0f);
            pose.Apply(bones);
            Assert.AreEqual(5f, bones[0].localPosition.x, 1e-5f, "the pose moved the root");
            Assert.Less(Quaternion.Angle(Quaternion.Euler(10f, 0f, 0f), bones[1].localRotation), 0.01f);
            Assert.AreEqual(0.5f, bones[2].localPosition.y, 1e-5f);
        }

        [Test]
        public void Blend_HalfWeight_LandsBetweenThePoseAndTheAnimation()
        {
            var bones = Chain();
            var pose = ModelPose.Capture(bones);
            bones[1].localRotation = Quaternion.Euler(70f, 0f, 0f);
            bones[2].localPosition = new Vector3(0f, 1.5f, 0f);
            pose.Blend(bones, 0.5f);
            Assert.AreEqual(40f, bones[1].localEulerAngles.x, 0.05f);
            Assert.AreEqual(1f, bones[2].localPosition.y, 1e-5f);
        }

        [Test]
        public void Blend_FullWeight_LeavesTheAnimationAlone()
        {
            var bones = Chain();
            var pose = ModelPose.Capture(bones);
            bones[1].localRotation = Quaternion.Euler(70f, 0f, 0f);
            pose.Blend(bones, 1f);
            Assert.AreEqual(70f, bones[1].localEulerAngles.x, 0.05f);
        }

        [Test]
        public void Shift_Hips_MovesOnlyThatBone()
        {
            var bones = Chain();
            var pose = ModelPose.Capture(bones);
            pose.Shift(1, new Vector3(0.3f, 0.2f, -0.4f));
            pose.Shift(0, new Vector3(9f, 9f, 9f));
            pose.Apply(bones);
            Assert.Less(Vector3.Distance(new Vector3(0.3f, 0.2f, -0.4f), bones[1].localPosition), 1e-5f);
            Assert.Less(bones[0].localPosition.magnitude, 1e-5f, "a shift moved the root");
            Assert.AreEqual(0.5f, bones[2].localPosition.y, 1e-5f);
        }

        private Transform[] Chain()
        {
            var root = new GameObject("Pose Root");
            _made.Add(root);
            var hips = new GameObject("Hips").transform;
            hips.SetParent(root.transform, false);
            hips.localPosition = new Vector3(0f, 1f, 0f);
            hips.localRotation = Quaternion.Euler(10f, 0f, 0f);
            var spine = new GameObject("Spine").transform;
            spine.SetParent(hips, false);
            spine.localPosition = new Vector3(0f, 0.5f, 0f);
            return new[] { root.transform, hips, spine };
        }
    }
}
