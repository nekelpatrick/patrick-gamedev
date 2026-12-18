using UnityEngine;

namespace TechDemo
{
    public sealed class WaveRhythm
    {
        private readonly float _lull;
        private readonly float _maxGap;
        private readonly float _releaseShare;
        private readonly float _heavyAt;
        private readonly float _heavyScale;
        private readonly float _lightShare;
        private readonly float _quiet;
        private float _timer;
        private int _size;

        public WaveRhythm(float lull, float maxGap, float releaseShare)
            : this(lull, maxGap, releaseShare, -1f, 1f, 1f, 0f)
        {
        }

        public WaveRhythm(float lull, float maxGap, float releaseShare, float heavyAt, float heavyScale, float lightShare, float quiet)
        {
            _lull = lull;
            _maxGap = maxGap;
            _releaseShare = releaseShare;
            _heavyAt = heavyAt;
            _heavyScale = heavyScale;
            _lightShare = lightShare;
            _quiet = quiet;
        }

        public bool Pressing { get; private set; }

        public int Count { get; private set; }

        public WaveShape Shape { get; private set; }

        public bool Quiet => Shape == WaveShape.Lull && !Pressing;

        public void Reset(float delay)
        {
            Pressing = false;
            Count = 0;
            _size = 0;
            Shape = WaveShape.Build;
            _timer = Mathf.Max(0f, delay);
        }

        public void Wound(float mouth01)
        {
            if (Shape == WaveShape.Build && mouth01 <= _heavyAt)
            {
                Shape = WaveShape.Heavy;
            }
        }

        public bool Tick(float deltaTime, int remaining)
        {
            _timer -= deltaTime;
            if (Pressing)
            {
                if (Released(remaining, _size, _releaseShare) || _timer <= 0f)
                {
                    Pressing = false;
                    _timer = Shape == WaveShape.Lull ? _quiet : _lull;
                }
                return false;
            }
            if (_timer > 0f)
            {
                return false;
            }
            if (Shape == WaveShape.Lull)
            {
                Shape = WaveShape.Heavy;
            }
            return true;
        }

        public int Sized(int grown, int cap)
        {
            switch (Shape)
            {
                case WaveShape.Heavy:
                    return Mathf.Max(grown, Mathf.RoundToInt(Mathf.Max(grown, cap) * _heavyScale));
                case WaveShape.Light:
                    return Mathf.Max(1, Mathf.Min(grown, Mathf.RoundToInt(Mathf.Max(grown, cap) * _lightShare)));
                default:
                    return grown;
            }
        }

        public void Started(int size)
        {
            Pressing = true;
            Count++;
            _size = Mathf.Max(1, size);
            _timer = _maxGap;
            if (Shape == WaveShape.Heavy)
            {
                Shape = WaveShape.Light;
            }
            else if (Shape == WaveShape.Light)
            {
                Shape = WaveShape.Lull;
            }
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
