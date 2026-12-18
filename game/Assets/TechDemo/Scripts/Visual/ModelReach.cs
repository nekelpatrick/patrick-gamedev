using UnityEngine;

namespace TechDemo
{
    public static class ModelReach
    {
        public static readonly Vector3 StockPoint = new Vector3(0f, 0.2f, -0.045f);
        public const float RiseSeconds = 0.12f;
        public const float FallSeconds = 0.18f;
        public const float PoleOut = 0.35f;

        public static float Weight(float attackTime, float attackEnd)
        {
            if (attackTime < 0f || attackEnd <= 0f)
            {
                return 0f;
            }
            return Mathf.Clamp01(Mathf.Min(attackTime / RiseSeconds, (attackEnd - attackTime) / FallSeconds));
        }

        public static Vector3 Pole(Transform root)
        {
            return -root.up - root.right * PoleOut;
        }

        public static void Grip(Transform upper, Transform lower, Transform hand, Transform crossbow, Transform root, float weight)
        {
            if (weight <= 0f || upper == null || lower == null || hand == null || crossbow == null || root == null)
            {
                return;
            }
            Solve(upper, lower, hand, crossbow.TransformPoint(StockPoint), Pole(root), weight);
            Point(hand, lower, crossbow.up, weight);
        }

        public static void Point(Transform hand, Transform lower, Vector3 direction, float weight)
        {
            var fingers = ModelGear.Fingers(hand, lower);
            if (direction.sqrMagnitude < 1e-8f)
            {
                return;
            }
            var turn = Quaternion.FromToRotation(fingers, direction.normalized);
            hand.rotation = Quaternion.Slerp(Quaternion.identity, turn, Mathf.Clamp01(weight)) * hand.rotation;
        }

        public static void Solve(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 pole, float weight)
        {
            if (weight <= 0f)
            {
                return;
            }
            var a = upper.position;
            var b = lower.position;
            var c = hand.position;
            var t = Vector3.Lerp(c, target, Mathf.Min(weight, 1f));
            float lab = (b - a).magnitude;
            float lcb = (c - b).magnitude;
            var toTarget = t - a;
            float reach = toTarget.magnitude;
            if (lab < 1e-4f || lcb < 1e-4f || reach < 1e-4f)
            {
                return;
            }
            var along = toTarget / reach;
            reach = Mathf.Clamp(reach, Mathf.Abs(lab - lcb) + 1e-4f, lab + lcb - 1e-4f);
            var side = pole - along * Vector3.Dot(pole, along);
            if (side.sqrMagnitude < 1e-8f)
            {
                side = (b - a) - along * Vector3.Dot(b - a, along);
            }
            if (side.sqrMagnitude < 1e-8f)
            {
                return;
            }
            side.Normalize();
            float cos = Mathf.Clamp((lab * lab + reach * reach - lcb * lcb) / (2f * lab * reach), -1f, 1f);
            var elbow = a + along * (lab * cos) + side * (lab * Mathf.Sqrt(1f - cos * cos));
            upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation;
            var end = a + along * reach;
            b = lower.position;
            c = hand.position;
            lower.rotation = Quaternion.FromToRotation(c - b, end - b) * lower.rotation;
        }
    }
}
