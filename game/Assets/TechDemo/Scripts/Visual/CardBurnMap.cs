using System;
using UnityEngine;

namespace TechDemo
{
    public sealed class CardBurnMap
    {
        private readonly float[] _keys;
        private readonly int[] _cells;

        public CardBurnMap(float[] keys, bool[] solid, int width, int height)
        {
            Width = Mathf.Max(1, width);
            Height = Mathf.Max(1, height);
            int count = 0;
            for (int i = 0; i < Width * Height; i++)
            {
                if (solid[i])
                {
                    count++;
                }
            }
            _keys = new float[count];
            _cells = new int[count];
            count = 0;
            for (int i = 0; i < Width * Height; i++)
            {
                if (!solid[i])
                {
                    continue;
                }
                _keys[count] = keys[i];
                _cells[count] = i;
                count++;
            }
            Array.Sort(_keys, _cells);
        }

        public int Width { get; }

        public int Height { get; }

        public int Count => _keys.Length;

        public float Share(float fromKey, float toKey)
        {
            if (_keys.Length == 0 || toKey <= fromKey)
            {
                return 0f;
            }
            return (float)(Below(toKey) - Below(fromKey)) / _keys.Length;
        }

        public bool Sample(float fromKey, float toKey, float pick, out Vector2 uv)
        {
            int low = Below(fromKey);
            int high = Below(toKey);
            if (high <= low)
            {
                uv = new Vector2(0.5f, 0.5f);
                return false;
            }
            int index = low + Mathf.Clamp((int)(Mathf.Clamp01(pick) * (high - low)), 0, high - low - 1);
            int cell = _cells[index];
            int x = cell % Width;
            int y = cell / Width;
            uv = new Vector2((x + 0.5f) / Width, (y + 0.5f) / Height);
            return true;
        }

        private int Below(float key)
        {
            int low = 0;
            int high = _keys.Length;
            while (low < high)
            {
                int middle = (low + high) >> 1;
                if (_keys[middle] < key)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }
            return low;
        }
    }
}
