using UnityEngine;

namespace TechDemo
{
    public sealed class CystPulse
    {
        private const float RiseShare = 0.2f;
        private const float FallShare = 0.35f;

        public CystPulse(float quietSeconds, float pulseSeconds)
        {
            QuietSeconds = Mathf.Max(0.1f, quietSeconds);
            PulseSeconds = Mathf.Max(0.1f, pulseSeconds);
        }

        public float QuietSeconds { get; }

        public float PulseSeconds { get; }

        public float Clock { get; private set; }

        public int Count { get; private set; }

        public float CycleSeconds => QuietSeconds + PulseSeconds;

        public bool Pulsing => Clock >= QuietSeconds;

        public float Swell01
        {
            get
            {
                if (!Pulsing)
                {
                    return 0f;
                }
                var t = Mathf.Clamp01((Clock - QuietSeconds) / PulseSeconds);
                return Mathf.SmoothStep(0f, 1f, t / RiseShare) * (1f - Mathf.SmoothStep(0f, 1f, (t - (1f - FallShare)) / FallShare));
            }
        }

        public void Restart()
        {
            Clock = 0f;
            Count = 0;
        }

        public bool Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return false;
            }
            var was = Pulsing;
            Clock += deltaTime;
            while (Clock >= CycleSeconds)
            {
                Clock -= CycleSeconds;
                was = false;
            }
            if (!was && Pulsing)
            {
                Count++;
                return true;
            }
            return false;
        }
    }
}
