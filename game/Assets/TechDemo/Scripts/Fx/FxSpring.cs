using UnityEngine;

namespace TechDemo
{
    internal static class FxSpring
    {
        public static void Step(ref float value, ref float velocity, float target, float frequency, float deltaTime)
        {
            var offset = value - target;
            var decay = Mathf.Exp(-frequency * deltaTime);
            var drift = (velocity + offset * frequency) * deltaTime;
            value = target + (offset + drift) * decay;
            velocity = (velocity - drift * frequency) * decay;
        }

        public static void Step(ref Vector3 value, ref Vector3 velocity, Vector3 target, float frequency, float deltaTime)
        {
            var offset = value - target;
            var decay = Mathf.Exp(-frequency * deltaTime);
            var drift = (velocity + offset * frequency) * deltaTime;
            value = target + (offset + drift) * decay;
            velocity = (velocity - drift * frequency) * decay;
        }

        public static float ImpulseForPeak(float peak, float frequency)
        {
            return peak * frequency * 2.7182817f;
        }
    }
}
