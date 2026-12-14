using System.Collections.Generic;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public static class TestHumanoid
    {
        public static GameObject Build(bool chest, out HumanoidBoneMap map)
        {
            map = new HumanoidBoneMap();
            var root = new GameObject("Test Humanoid");
            var hips = Bone(map, HumanBodyBones.Hips, root.transform, new Vector3(0f, 1f, 0f));
            var spine = Bone(map, HumanBodyBones.Spine, hips, new Vector3(0f, 1.12f, 0f));
            var torso = chest ? Bone(map, HumanBodyBones.Chest, spine, new Vector3(0f, 1.3f, 0f)) : spine;
            var neck = Bone(map, HumanBodyBones.Neck, torso, new Vector3(0f, 1.5f, 0f));
            Bone(map, HumanBodyBones.Head, neck, new Vector3(0f, 1.6f, 0f));
            Leg(map, hips, -1f, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            Leg(map, hips, 1f, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            Arm(map, torso, -1f, HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            Arm(map, torso, 1f, HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            return root;
        }

        public static Avatar BuildAvatar(GameObject root, HumanoidBoneMap map)
        {
            var human = new List<HumanBone>();
            var names = HumanTrait.BoneName;
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                var bone = map.Get((HumanBodyBones)i);
                if (bone == null)
                {
                    continue;
                }
                var entry = new HumanBone { boneName = bone.name, humanName = names[i] };
                entry.limit.useDefaultValues = true;
                human.Add(entry);
            }
            var skeleton = new List<SkeletonBone>();
            var all = root.GetComponentsInChildren<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                skeleton.Add(new SkeletonBone { name = all[i].name, position = all[i].localPosition, rotation = all[i].localRotation, scale = all[i].localScale });
            }
            var description = new HumanDescription
            {
                human = human.ToArray(),
                skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };
            var avatar = AvatarBuilder.BuildHumanAvatar(root, description);
            avatar.name = "Test Humanoid";
            return avatar;
        }

        private static void Leg(HumanoidBoneMap map, Transform hips, float side, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones foot)
        {
            var thigh = Bone(map, upper, hips, new Vector3(0.1f * side, 0.95f, 0f));
            var shin = Bone(map, lower, thigh, new Vector3(0.1f * side, 0.52f, 0.01f));
            Bone(map, foot, shin, new Vector3(0.1f * side, 0.08f, 0f));
        }

        private static void Arm(HumanoidBoneMap map, Transform torso, float side, HumanBodyBones shoulder, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand)
        {
            var collar = Bone(map, shoulder, torso, new Vector3(0.06f * side, 1.45f, 0f));
            var arm = Bone(map, upper, collar, new Vector3(0.18f * side, 1.45f, 0f));
            var forearm = Bone(map, lower, arm, new Vector3(0.46f * side, 1.45f, -0.01f));
            Bone(map, hand, forearm, new Vector3(0.72f * side, 1.45f, 0f));
        }

        private static Transform Bone(HumanoidBoneMap map, HumanBodyBones bone, Transform parent, Vector3 world)
        {
            var host = new GameObject(HumanTrait.BoneName[(int)bone]);
            var transform = host.transform;
            transform.SetParent(parent, false);
            transform.position = world;
            map.Set(bone, transform);
            return transform;
        }
    }
}
