using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class TraumaShake
    {
        private readonly float _seed;

        public TraumaShake(float seed, float maxOffset = 0.45f, float maxAngle = 2.5f, float frequency = 22f, float decayPerSecond = 1.5f)
        {
            _seed = seed * 1.618f + 0.37f;
            MaxOffset = maxOffset;
            MaxAngle = maxAngle;
            Frequency = frequency;
            DecayPerSecond = decayPerSecond;
        }

        public float Trauma { get; private set; }
        public float MaxOffset { get; set; }
        public float MaxAngle { get; set; }
        public float Frequency { get; set; }
        public float DecayPerSecond { get; set; }

        public void Add(float amount)
        {
            Trauma = Mathf.Clamp01(Trauma + amount);
        }

        public void Clear()
        {
            Trauma = 0f;
        }

        public void Tick(float deltaTime)
        {
            Trauma = Mathf.Max(0f, Trauma - DecayPerSecond * deltaTime);
        }

        public Vector2 Offset(float time)
        {
            var strength = MaxOffset * Trauma * Trauma;
            return new Vector2(Noise(0f, time), Noise(1f, time)) * strength;
        }

        public float Angle(float time)
        {
            return Noise(2f, time) * MaxAngle * Trauma * Trauma;
        }

        private float Noise(float channel, float time)
        {
            return Mathf.Clamp(Mathf.PerlinNoise(_seed + channel * 31.7f, time * Frequency + 0.5f) * 2f - 1f, -1f, 1f);
        }
    }
}
