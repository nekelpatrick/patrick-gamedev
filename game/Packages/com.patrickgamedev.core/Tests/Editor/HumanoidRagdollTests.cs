using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class HumanoidRagdollTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void Clean()
        {
            for (int i = 0; i < _made.Count; i++)
            {
                if (_made[i] != null)
                {
                    Object.DestroyImmediate(_made[i]);
                }
            }
            _made.Clear();
        }

        [Test]
        public void Ragdoll_CompleteMap_AddsBodiesCollidersAndJoints()
        {
            var ragdoll = Make(true, out var root, out _);
            Assert.IsNotNull(ragdoll);
            Assert.AreEqual(HumanoidRagdoll.PartCount, root.GetComponentsInChildren<Rigidbody>().Length);
            Assert.AreEqual(HumanoidRagdoll.PartCount, root.GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(HumanoidRagdoll.PartCount - 1, root.GetComponentsInChildren<CharacterJoint>().Length);
            Assert.IsNull(ragdoll.Joint(HumanoidRagdoll.Pelvis), "the pelvis hangs on a joint");
        }

        [Test]
        public void Ragdoll_Masses_AddUpToTheTotal()
        {
            var ragdoll = Make(true, out _, out _);
            Assert.AreEqual(80f, ragdoll.TotalMass, 1e-3f);
            Assert.Greater(ragdoll.Body(HumanoidRagdoll.Torso).mass, ragdoll.Body(HumanoidRagdoll.Head).mass);
            Assert.Greater(ragdoll.Body(3).mass, ragdoll.Body(7).mass, "a thigh weighs less than an upper arm");
        }

        [Test]
        public void Ragdoll_Joints_HangOnTheirParentPart()
        {
            var ragdoll = Make(true, out _, out _);
            for (int i = 1; i < HumanoidRagdoll.PartCount; i++)
            {
                Assert.AreSame(ragdoll.Body(HumanoidRagdoll.ParentOf(i)), ragdoll.Joint(i).connectedBody, "part " + i + " hangs on the wrong body");
            }
        }

        [Test]
        public void Ragdoll_ChestPresent_IsTheTorso()
        {
            var ragdoll = Make(true, out _, out var map);
            Assert.AreEqual(HumanBodyBones.Chest, ragdoll.PartBone(HumanoidRagdoll.Torso));
            Assert.AreSame(map[HumanBodyBones.Chest].GetComponent<Rigidbody>(), ragdoll.Body(HumanoidRagdoll.Torso));
        }

        [Test]
        public void Ragdoll_NoChest_UsesTheSpine()
        {
            var ragdoll = Make(false, out _, out var map);
            Assert.AreEqual(HumanBodyBones.Spine, ragdoll.PartBone(HumanoidRagdoll.Torso));
            Assert.AreSame(map[HumanBodyBones.Spine].GetComponent<Rigidbody>(), ragdoll.Body(HumanoidRagdoll.Torso));
        }

        [Test]
        public void Ragdoll_MissingHand_BuildsNothing()
        {
            var root = TestHumanoid.Build(true, out var map);
            _made.Add(root);
            map.Set(HumanBodyBones.LeftHand, null);
            Assert.IsFalse(HumanoidRagdoll.CanBuild(map));
            Assert.IsNull(HumanoidRagdoll.Build(root.transform, map, RagdollSettings.Default));
            Assert.AreEqual(0, root.GetComponentsInChildren<Rigidbody>().Length);
        }

        [Test]
        public void Ragdoll_Built_StartsAnimatedWithCollidersOff()
        {
            var ragdoll = Make(true, out _, out _);
            Assert.IsTrue(ragdoll.Animated);
            for (int i = 0; i < HumanoidRagdoll.PartCount; i++)
            {
                Assert.IsTrue(ragdoll.Body(i).isKinematic);
                Assert.IsFalse(ragdoll.PartCollider(i).enabled);
            }
        }

        [Test]
        public void Ragdoll_Simulate_TurnsTheBodiesLoose()
        {
            var ragdoll = Make(true, out _, out _);
            ragdoll.Simulate(Vector3.zero);
            Assert.IsTrue(ragdoll.Simulating);
            for (int i = 0; i < HumanoidRagdoll.PartCount; i++)
            {
                Assert.IsFalse(ragdoll.Body(i).isKinematic);
                Assert.IsTrue(ragdoll.PartCollider(i).enabled);
            }
        }

        [Test]
        public void Ragdoll_Freeze_PinsTheBodiesAndCanDropColliders()
        {
            var ragdoll = Make(true, out _, out _);
            ragdoll.Simulate(Vector3.zero);
            ragdoll.Freeze();
            Assert.IsTrue(ragdoll.Frozen);
            Assert.IsTrue(ragdoll.Body(HumanoidRagdoll.Pelvis).isKinematic);
            Assert.IsTrue(ragdoll.PartCollider(HumanoidRagdoll.Pelvis).enabled, "a frozen body others land on lost its colliders");
            ragdoll.Freeze(false);
            Assert.IsFalse(ragdoll.PartCollider(HumanoidRagdoll.Pelvis).enabled);
            ragdoll.SetAnimated();
            Assert.IsTrue(ragdoll.Animated);
        }

        [Test]
        public void Ragdoll_InterpolatedSettings_InterpolateOnlyWhileSimulating()
        {
            var ragdoll = Make(true, out _, out _);
            Assert.AreEqual(RigidbodyInterpolation.None, ragdoll.Body(HumanoidRagdoll.Pelvis).interpolation, "an animated part fights the transforms that pose it");
            ragdoll.Simulate(Vector3.zero);
            Assert.AreEqual(RigidbodyInterpolation.Interpolate, ragdoll.Body(HumanoidRagdoll.Pelvis).interpolation);
            ragdoll.Freeze();
            Assert.AreEqual(RigidbodyInterpolation.None, ragdoll.Body(HumanoidRagdoll.Pelvis).interpolation, "a frozen part keeps overriding the transform that sinks it");
            ragdoll.Simulate(Vector3.zero);
            ragdoll.SetAnimated();
            Assert.AreEqual(RigidbodyInterpolation.None, ragdoll.Body(HumanoidRagdoll.Head).interpolation);
        }

        [Test]
        public void Ragdoll_BuildTwice_ReusesItsComponents()
        {
            var root = TestHumanoid.Build(true, out var map);
            _made.Add(root);
            HumanoidRagdoll.Build(root.transform, map, RagdollSettings.Default);
            HumanoidRagdoll.Build(root.transform, map, RagdollSettings.Default);
            Assert.AreEqual(HumanoidRagdoll.PartCount, root.GetComponentsInChildren<Rigidbody>().Length);
            Assert.AreEqual(HumanoidRagdoll.PartCount - 1, root.GetComponentsInChildren<CharacterJoint>().Length);
        }

        [Test]
        public void Ragdoll_ThighCapsule_SpansHipToKnee()
        {
            var ragdoll = Make(true, out _, out _);
            var thigh = (CapsuleCollider)ragdoll.PartCollider(3);
            Assert.AreEqual(1, thigh.direction, "the thigh capsule does not run down the leg");
            Assert.AreEqual(0.43f, thigh.height, 0.01f);
            Assert.AreEqual(0.43f * 0.3f, thigh.radius, 0.01f);
            Assert.AreEqual(-0.215f, thigh.center.y, 0.01f);
        }

        [Test]
        public void Ragdoll_KneeJoint_BendsAroundTheSideAxis()
        {
            var ragdoll = Make(true, out _, out _);
            var knee = ragdoll.Joint(4);
            Assert.AreEqual(1f, Mathf.Abs(knee.axis.x), 1e-5f, "the knee does not hinge around the body's side axis");
            Assert.AreEqual(-80f, knee.lowTwistLimit.limit, 1e-4f);
            Assert.AreEqual(0f, knee.highTwistLimit.limit, 1e-4f);
        }

        [Test]
        public void Ragdoll_SnapAxis_KeepsTheDominantSignedAxis()
        {
            Assert.AreEqual(new Vector3(0f, -1f, 0f), HumanoidRagdoll.SnapAxis(new Vector3(0.2f, -0.9f, 0.1f)));
            Assert.AreEqual(new Vector3(1f, 0f, 0f), HumanoidRagdoll.SnapAxis(new Vector3(0.7f, 0.1f, -0.6f)));
            Assert.AreEqual(new Vector3(0f, 0f, -1f), HumanoidRagdoll.SnapAxis(new Vector3(0.1f, 0.2f, -0.5f)));
        }

        [Test]
        public void Ragdoll_MassShares_SumToOneOverTheParts()
        {
            float total = 0f;
            for (int i = 0; i < HumanoidRagdoll.PartCount; i++)
            {
                total += HumanoidRagdoll.MassShare(HumanoidRagdoll.DefaultBone(i));
            }
            Assert.AreEqual(0.98f, total, 1e-4f);
            Assert.AreEqual(0f, HumanoidRagdoll.MassShare(HumanBodyBones.LeftFoot));
        }

        [Test]
        public void BoneMap_FromHumanAvatar_FindsEveryRequiredBone()
        {
            var root = TestHumanoid.Build(true, out var built);
            _made.Add(root);
            var avatar = TestHumanoid.BuildAvatar(root, built);
            _made.Add(avatar);
            Assert.IsTrue(avatar.isValid, "the code-built avatar is not valid");
            Assert.IsTrue(avatar.isHuman);
            var animator = root.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.Rebind();
            var map = HumanoidBoneMap.FromAnimator(animator);
            Assert.IsTrue(map.Complete);
            Assert.AreSame(built[HumanBodyBones.LeftLowerArm], map[HumanBodyBones.LeftLowerArm]);
            Assert.IsNotNull(HumanoidRagdoll.Build(root.transform, map, RagdollSettings.Default));
        }

        [Test]
        public void BoneMap_NoAnimator_IsEmpty()
        {
            var map = HumanoidBoneMap.FromAnimator(null);
            Assert.IsFalse(map.Complete);
            Assert.IsNull(map[HumanBodyBones.Hips]);
        }

        private HumanoidRagdoll Make(bool chest, out GameObject root, out HumanoidBoneMap map)
        {
            root = TestHumanoid.Build(chest, out map);
            _made.Add(root);
            return HumanoidRagdoll.Build(root.transform, map, RagdollSettings.Default.WithMass(80f));
        }
    }
}
