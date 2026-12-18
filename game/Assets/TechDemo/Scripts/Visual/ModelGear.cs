using UnityEngine;

namespace TechDemo
{
    public static class ModelGear
    {
        public const float GripInset = 0.05f;
        public const float SpearLean = 16f;
        public const float MaulLean = -12f;
        public const float ShieldAlong = 0.45f;
        public const float ShieldOut = 0.035f;
        public const float ShieldTurn = 25f;
        public const float MinAimReach = 0.25f;
        public const float AimLift = 0.25f;
        public const float AimReach = 0.2f;
        public const float AimDrop = 0.09f;
        public const float DropFrom = 1.1f;
        public const float DropTo = 1.35f;

        public static bool Fitted(ModelProp prop)
        {
            return prop != ModelProp.None && prop != ModelProp.Sword && prop != ModelProp.Lantern;
        }

        public static HumanBodyBones Bone(ModelProp prop)
        {
            switch (prop)
            {
                case ModelProp.Shield:
                    return HumanBodyBones.LeftLowerArm;
                case ModelProp.Firewood:
                    return HumanBodyBones.LeftHand;
                default:
                    return HumanBodyBones.RightHand;
            }
        }

        public static float Tilt(ModelProp prop)
        {
            switch (prop)
            {
                case ModelProp.Spear:
                case ModelProp.Pitchfork:
                    return SpearLean;
                case ModelProp.Maul:
                    return MaulLean;
                default:
                    return 0f;
            }
        }

        public static Quaternion Grip(Vector3 along, Vector3 face)
        {
            if (!(along.sqrMagnitude > 1e-8f))
            {
                along = Vector3.up;
            }
            along.Normalize();
            var flat = face - along * Vector3.Dot(face, along);
            if (!(flat.sqrMagnitude > 1e-6f))
            {
                flat = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right);
            }
            return Quaternion.LookRotation(flat.normalized, along);
        }

        public static float Drop(float handHeight)
        {
            return Mathf.InverseLerp(DropFrom, DropTo, handHeight);
        }

        public static Vector3 Lean(Vector3 up, Vector3 forward, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return up * Mathf.Cos(radians) + forward * Mathf.Sin(radians);
        }

        public static Vector3 Fingers(Transform hand, Transform forearm)
        {
            var fingers = hand.childCount > 0 ? hand.GetChild(0).position - hand.position : hand.position - forearm.position;
            if (fingers.sqrMagnitude < 1e-6f)
            {
                fingers = hand.position - forearm.position;
            }
            return fingers.normalized;
        }

        public static bool Place(ModelProp prop, Animator animator, Transform root, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            if (animator == null || !animator.isHuman)
            {
                return false;
            }
            float scale = root.lossyScale.x;
            if (prop == ModelProp.Shield)
            {
                var elbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                var wrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (elbow == null || wrist == null)
                {
                    return false;
                }
                var outward = Quaternion.AngleAxis(-ShieldTurn, root.up) * -root.right;
                var along = elbow.position - wrist.position;
                rotation = Grip(along, outward);
                position = Vector3.Lerp(elbow.position, wrist.position, ShieldAlong) + rotation * Vector3.forward * (ShieldOut * scale);
                return true;
            }
            var bone = Bone(prop);
            var hand = animator.GetBoneTransform(bone);
            var forearm = animator.GetBoneTransform(bone == HumanBodyBones.LeftHand ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            if (hand == null || forearm == null)
            {
                return false;
            }
            position = hand.position + Fingers(hand, forearm) * (GripInset * scale);
            if (prop == ModelProp.Crossbow)
            {
                var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var reach = left != null ? left.position - hand.position : Vector3.zero;
                var aim = reach.magnitude > MinAimReach * scale ? reach : root.forward;
                rotation = Grip(aim, root.up);
                position -= root.up * (AimDrop * scale * Drop(Vector3.Dot(hand.position - root.position, root.up) / scale));
                return true;
            }
            rotation = Grip(Lean(root.up, root.forward, Tilt(prop)), root.right);
            return true;
        }
    }
}
