using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class HumanoidBoneMap
    {
        private static readonly HumanBodyBones[] Required =
        {
            HumanBodyBones.Hips,
            HumanBodyBones.Spine,
            HumanBodyBones.Head,
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.RightFoot,
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightHand
        };

        private readonly Transform[] _bones = new Transform[(int)HumanBodyBones.LastBone];

        public Transform this[HumanBodyBones bone]
        {
            get => Get(bone);
            set => Set(bone, value);
        }

        public bool Complete
        {
            get
            {
                for (int i = 0; i < Required.Length; i++)
                {
                    if (Get(Required[i]) == null)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public Transform Torso
        {
            get
            {
                var chest = Get(HumanBodyBones.Chest);
                return chest != null ? chest : Get(HumanBodyBones.Spine);
            }
        }

        public HumanBodyBones TorsoBone => Get(HumanBodyBones.Chest) != null ? HumanBodyBones.Chest : HumanBodyBones.Spine;

        public Transform Get(HumanBodyBones bone)
        {
            int index = (int)bone;
            return index >= 0 && index < _bones.Length ? _bones[index] : null;
        }

        public void Set(HumanBodyBones bone, Transform transform)
        {
            int index = (int)bone;
            if (index >= 0 && index < _bones.Length)
            {
                _bones[index] = transform;
            }
        }

        public bool Has(HumanBodyBones bone)
        {
            return Get(bone) != null;
        }

        public static HumanoidBoneMap FromAnimator(Animator animator)
        {
            var map = new HumanoidBoneMap();
            if (animator == null || !animator.isHuman)
            {
                return map;
            }
            for (int i = 0; i < map._bones.Length; i++)
            {
                map._bones[i] = animator.GetBoneTransform((HumanBodyBones)i);
            }
            return map;
        }
    }
}
