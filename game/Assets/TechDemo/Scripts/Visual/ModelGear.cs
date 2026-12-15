using UnityEngine;

namespace TechDemo
{
    public static class ModelGear
    {
        public const float GripInset = 0.05f;
        public const float SpearLean = 16f;
        public const float ShieldAlong = 0.45f;
        public const float ShieldOut = 0.035f;
        public const float ShieldTurn = 25f;
        public const float MinAimReach = 0.25f;
        public const float AimLift = 0.25f;
        public const float AimReach = 0.2f;

        public static bool Fitted(ModelProp prop)
        {
            return prop == ModelProp.Spear || prop == ModelProp.Crossbow || prop == ModelProp.Shield || prop == ModelProp.Pitchfork;
        }

        public static HumanBodyBones Bone(ModelProp prop)
        {
            return prop == ModelProp.Shield ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightHand;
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
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var forearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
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
                return true;
            }
            rotation = Grip(Lean(root.up, root.forward, SpearLean), root.right);
            return true;
        }
    }
}
