using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class CriticalSpring
    {
        private const float E = 2.7182817f;

        public static void Step(ref float value, ref float velocity, float target, float frequency, float deltaTime)
        {
            if (frequency <= 0f || deltaTime <= 0f)
            {
                return;
            }
            var offset = value - target;
            var decay = Mathf.Exp(-frequency * deltaTime);
            var drift = (velocity + offset * frequency) * deltaTime;
            value = target + (offset + drift) * decay;
            velocity = (velocity - drift * frequency) * decay;
        }

        public static void Step(ref Vector2 value, ref Vector2 velocity, Vector2 target, float frequency, float deltaTime)
        {
            if (frequency <= 0f || deltaTime <= 0f)
            {
                return;
            }
            var offset = value - target;
            var decay = Mathf.Exp(-frequency * deltaTime);
            var drift = (velocity + offset * frequency) * deltaTime;
            value = target + (offset + drift) * decay;
            velocity = (velocity - drift * frequency) * decay;
        }

        public static void Step(ref Vector3 value, ref Vector3 velocity, Vector3 target, float frequency, float deltaTime)
        {
            if (frequency <= 0f || deltaTime <= 0f)
            {
                return;
            }
            var offset = value - target;
            var decay = Mathf.Exp(-frequency * deltaTime);
            var drift = (velocity + offset * frequency) * deltaTime;
            value = target + (offset + drift) * decay;
            velocity = (velocity - drift * frequency) * decay;
        }

        public static float ImpulseForPeak(float peak, float frequency)
        {
            return peak * frequency * E;
        }
    }
}
