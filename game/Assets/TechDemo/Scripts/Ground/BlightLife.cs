using UnityEngine;

namespace TechDemo
{
    public static class BlightLife
    {
        public const float BeatPeriod = 1.7f;
        public const float BeatWavelength = 9f;
        public const float BreathPeriod = 5.5f;
        public const float SnapSeconds = 0.07f;
        public const float RecoverSeconds = 1.35f;
        public const float FlashDecay = 5.5f;
        public const float ReachShare = 0.55f;
        public const float LubPhase = 0.12f;
        public const float LubWidth = 0.05f;
        public const float DubPhase = 0.34f;
        public const float DubWidth = 0.065f;
        public const float DubStrength = 0.62f;

        public static float Heartbeat(float phase)
        {
            var lub = (phase - LubPhase) / LubWidth;
            var dub = (phase - DubPhase) / DubWidth;
            return Mathf.Exp(-lub * lub) + DubStrength * Mathf.Exp(-dub * dub);
        }

        public static float Wave(float time, float distance)
        {
            var phase = time / BeatPeriod - distance / BeatWavelength;
            return Heartbeat(phase - Mathf.Floor(phase));
        }

        public static float Breath(float time, float x, float z)
        {
            var phase = (x * 0.11f + z * 0.07f + Mathf.Sin(x * 0.37f + z * 0.23f) * 0.6f) * 0.35f;
            return Mathf.Sin(Mathf.PI * 2f * (time / BreathPeriod + phase));
        }

        public static float Reach(float distance, float range, float maxReach)
        {
            if (distance <= 0f || distance >= range || range <= 0f)
            {
                return 0f;
            }
            var pull = 1f - distance / range;
            pull = pull * pull * (3f - 2f * pull);
            return Mathf.Min(maxReach * pull, distance * ReachShare);
        }

        public static float Recoil(float age)
        {
            if (age < 0f)
            {
                return 0f;
            }
            if (age < SnapSeconds)
            {
                return age / SnapSeconds;
            }
            var t = (age - SnapSeconds) / RecoverSeconds;
            if (t >= 1f)
            {
                return 0f;
            }
            var rest = 1f - t;
            return rest * rest;
        }

        public static float Flash(float age)
        {
            return age < 0f ? 0f : Mathf.Exp(-age * FlashDecay);
        }
    }
}
