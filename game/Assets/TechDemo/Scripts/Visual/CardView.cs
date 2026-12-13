using UnityEngine;

namespace TechDemo
{
    public static class CardView
    {
        public static Quaternion Yaw { get; private set; } = Quaternion.identity;

        public static Quaternion ShadowYaw { get; private set; } = Quaternion.identity;

        public static Vector3 Right { get; private set; } = Vector3.right;

        public static Vector3 Forward { get; private set; } = Vector3.forward;

        public static Vector3 LightFlat { get; private set; } = Vector3.forward;

        public static float Pitch { get; private set; } = 40f;

        public static Vector3 ToCamera { get; private set; } = CardFrameMath.ToCamera(Vector3.forward, 40f);

        public static float ShadowRoll { get; private set; } = 1f;

        public static float ShadowMirror { get; private set; } = 1f;

        public static int Frame { get; private set; } = -1;

        public static void Refresh(Transform camera, Transform light, Vector3 fallbackLight)
        {
            Frame = Time.frameCount;
            if (camera != null)
            {
                var forward = camera.forward;
                var flat = new Vector3(forward.x, 0f, forward.z);
                if (flat.sqrMagnitude > 0.0001f)
                {
                    flat.Normalize();
                    Forward = flat;
                    Right = new Vector3(flat.z, 0f, -flat.x);
                    Yaw = Quaternion.LookRotation(flat, Vector3.up);
                }
                Pitch = Mathf.Asin(Mathf.Clamp(-forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                ToCamera = CardFrameMath.ToCamera(Forward, Pitch);
            }
            var direction = light != null ? light.forward : fallbackLight;
            var lightFlat = new Vector3(direction.x, 0f, direction.z);
            if (lightFlat.sqrMagnitude > 0.0001f)
            {
                lightFlat.Normalize();
                LightFlat = lightFlat;
                ShadowYaw = Quaternion.LookRotation(lightFlat, Vector3.up);
                var shadowRight = new Vector3(lightFlat.z, 0f, -lightFlat.x);
                var alignment = Vector3.Dot(Right, shadowRight);
                ShadowRoll = alignment;
                ShadowMirror = alignment >= 0f ? 1f : -1f;
            }
        }

        public static void Reset()
        {
            Yaw = Quaternion.identity;
            ShadowYaw = Quaternion.identity;
            Right = Vector3.right;
            Forward = Vector3.forward;
            LightFlat = Vector3.forward;
            Pitch = 40f;
            ToCamera = CardFrameMath.ToCamera(Vector3.forward, 40f);
            ShadowRoll = 1f;
            ShadowMirror = 1f;
            Frame = -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            Reset();
        }
    }
}
