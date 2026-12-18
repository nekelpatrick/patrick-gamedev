using UnityEngine;

namespace TechDemo
{
    public sealed class WaveRhythm
    {
        private readonly float _lull;
        private readonly float _maxGap;
        private readonly float _releaseShare;
        private float _timer;
        private int _size;

        public WaveRhythm(float lull, float maxGap, float releaseShare)
        {
            _lull = lull;
            _maxGap = maxGap;
            _releaseShare = releaseShare;
        }

        public bool Pressing { get; private set; }

        public int Count { get; private set; }

        public void Reset(float delay)
        {
            Pressing = false;
            Count = 0;
            _size = 0;
            _timer = Mathf.Max(0f, delay);
        }

        public bool Tick(float deltaTime, int remaining)
        {
            _timer -= deltaTime;
            if (Pressing)
            {
                if (Released(remaining, _size, _releaseShare) || _timer <= 0f)
                {
                    Pressing = false;
                    _timer = _lull;
                }
                return false;
            }
            return _timer <= 0f;
        }

        public void Started(int size)
        {
            Pressing = true;
            Count++;
            _size = Mathf.Max(1, size);
            _timer = _maxGap;
        }

        public static bool Released(int remaining, int size, float share)
        {
            return remaining < size * share;
        }

        public static int Size(int first, int growth, int wave, int cap)
        {
            return Mathf.Min(Mathf.Max(first, cap), first + growth * Mathf.Max(0, wave - 1));
        }
    }
}
