using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class SeededRandom
    {
        private uint _x;
        private uint _y;
        private uint _z;
        private uint _w;

        public SeededRandom(int seed)
        {
            Reseed(seed);
        }

        public void Reseed(int seed)
        {
            var state = (uint)seed;
            _x = SplitMix(ref state);
            _y = SplitMix(ref state);
            _z = SplitMix(ref state);
            _w = SplitMix(ref state);
            if ((_x | _y | _z | _w) == 0u)
            {
                _w = 1u;
            }
        }

        public uint NextUInt()
        {
            var t = _x ^ (_x << 11);
            _x = _y;
            _y = _z;
            _z = _w;
            _w = _w ^ (_w >> 19) ^ t ^ (t >> 8);
            return _w;
        }

        public float Value()
        {
            return (NextUInt() >> 8) * (1f / 16777216f);
        }

        public float Range(float min, float max)
        {
            return min + (max - min) * Value();
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }
            return minInclusive + (int)(NextUInt() % (uint)(maxExclusive - minInclusive));
        }

        public Vector2 OnUnitCircle()
        {
            var angle = Value() * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        public Vector2 InsideUnitCircle()
        {
            return OnUnitCircle() * Mathf.Sqrt(Value());
        }

        private static uint SplitMix(ref uint state)
        {
            state += 0x9E3779B9u;
            var z = state;
            z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
            z = (z ^ (z >> 13)) * 0xC2B2AE35u;
            return z ^ (z >> 16);
        }
    }
}
