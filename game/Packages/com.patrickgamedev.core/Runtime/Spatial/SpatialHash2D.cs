using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class SpatialHash2D
    {
        private const int Empty = -1;

        private readonly float _inverseCellSize;
        private readonly int[] _heads;
        private readonly int _mask;
        private int[] _next;
        private Vector2[] _positions;
        private Vector2Int[] _cells;
        private bool[] _disabled;
        private int[] _touched;
        private int _touchedCount;
        private int _count;

        public SpatialHash2D(float cellSize, int bucketBits = 12, int capacity = 1024)
        {
            if (cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize));
            }
            _inverseCellSize = 1f / cellSize;
            var buckets = 1 << Mathf.Clamp(bucketBits, 4, 20);
            _mask = buckets - 1;
            _heads = new int[buckets];
            for (var i = 0; i < _heads.Length; i++)
            {
                _heads[i] = Empty;
            }
            capacity = Mathf.Max(16, capacity);
            _next = new int[capacity];
            _positions = new Vector2[capacity];
            _cells = new Vector2Int[capacity];
            _disabled = new bool[capacity];
            _touched = new int[capacity];
        }

        public int Count => _count;

        public int TouchedBuckets => _touchedCount;

        public void Clear()
        {
            for (var i = 0; i < _touchedCount; i++)
            {
                _heads[_touched[i]] = Empty;
            }
            _touchedCount = 0;
            _count = 0;
        }

        public int Insert(Vector2 position)
        {
            if (_count == _next.Length)
            {
                Grow();
            }
            var index = _count++;
            var cell = CellOf(position);
            var bucket = Bucket(cell.x, cell.y);
            _positions[index] = position;
            _cells[index] = cell;
            _disabled[index] = false;
            if (_heads[bucket] == Empty)
            {
                _touched[_touchedCount++] = bucket;
            }
            _next[index] = _heads[bucket];
            _heads[bucket] = index;
            return index;
        }

        public void Disable(int index)
        {
            if (index >= 0 && index < _count)
            {
                _disabled[index] = true;
            }
        }

        public bool IsDisabled(int index)
        {
            return index < 0 || index >= _count || _disabled[index];
        }

        public Vector2 PositionOf(int index)
        {
            return _positions[index];
        }

        public int Query(Vector2 center, float radius, int[] results)
        {
            return Query(center, radius, results, out _);
        }

        public int Query(Vector2 center, float radius, int[] results, out bool truncated)
        {
            truncated = false;
            var found = 0;
            if (!(radius >= 0f))
            {
                return found;
            }
            var radiusSqr = radius * radius;
            if (Wide(radius))
            {
                for (var i = 0; i < _count; i++)
                {
                    if (_disabled[i] || !((_positions[i] - center).sqrMagnitude <= radiusSqr))
                    {
                        continue;
                    }
                    if (found == results.Length)
                    {
                        truncated = true;
                        return found;
                    }
                    results[found++] = i;
                }
                return found;
            }
            var min = CellOf(new Vector2(center.x - radius, center.y - radius));
            var max = CellOf(new Vector2(center.x + radius, center.y + radius));
            for (var y = min.y; y <= max.y; y++)
            {
                for (var x = min.x; x <= max.x; x++)
                {
                    for (var i = _heads[Bucket(x, y)]; i != Empty; i = _next[i])
                    {
                        if (_disabled[i] || _cells[i].x != x || _cells[i].y != y)
                        {
                            continue;
                        }
                        if ((_positions[i] - center).sqrMagnitude > radiusSqr)
                        {
                            continue;
                        }
                        if (found == results.Length)
                        {
                            truncated = true;
                            return found;
                        }
                        results[found++] = i;
                    }
                }
            }
            return found;
        }

        public int Nearest(Vector2 center, float maxRadius)
        {
            var all = default(AcceptAll);
            return Nearest(center, maxRadius, ref all);
        }

        public int Nearest<TFilter>(Vector2 center, float maxRadius, ref TFilter filter) where TFilter : struct, ISpatialFilter
        {
            var best = Empty;
            if (!(maxRadius >= 0f))
            {
                return best;
            }
            var bestSqr = maxRadius * maxRadius;
            if (Wide(maxRadius))
            {
                for (var i = 0; i < _count; i++)
                {
                    if (_disabled[i])
                    {
                        continue;
                    }
                    var sqr = (_positions[i] - center).sqrMagnitude;
                    if (Closer(sqr, bestSqr, best) && filter.Accept(i, _positions[i]))
                    {
                        bestSqr = sqr;
                        best = i;
                    }
                }
                return best;
            }
            var min = CellOf(new Vector2(center.x - maxRadius, center.y - maxRadius));
            var max = CellOf(new Vector2(center.x + maxRadius, center.y + maxRadius));
            for (var y = min.y; y <= max.y; y++)
            {
                for (var x = min.x; x <= max.x; x++)
                {
                    for (var i = _heads[Bucket(x, y)]; i != Empty; i = _next[i])
                    {
                        if (_disabled[i] || _cells[i].x != x || _cells[i].y != y)
                        {
                            continue;
                        }
                        var sqr = (_positions[i] - center).sqrMagnitude;
                        if (!Closer(sqr, bestSqr, best) || !filter.Accept(i, _positions[i]))
                        {
                            continue;
                        }
                        bestSqr = sqr;
                        best = i;
                    }
                }
            }
            return best;
        }

        private static bool Closer(float sqr, float bestSqr, int best)
        {
            return best == Empty ? sqr <= bestSqr : sqr < bestSqr;
        }

        private bool Wide(float radius)
        {
            var across = radius * 2f * _inverseCellSize + 2f;
            return across * across > _heads.Length;
        }

        private Vector2Int CellOf(Vector2 position)
        {
            return new Vector2Int(Mathf.FloorToInt(position.x * _inverseCellSize), Mathf.FloorToInt(position.y * _inverseCellSize));
        }

        private int Bucket(int x, int y)
        {
            return ((x * 73856093) ^ (y * 19349663)) & _mask;
        }

        private void Grow()
        {
            var size = _next.Length * 2;
            Array.Resize(ref _next, size);
            Array.Resize(ref _positions, size);
            Array.Resize(ref _cells, size);
            Array.Resize(ref _disabled, size);
            Array.Resize(ref _touched, size);
        }

        private readonly struct AcceptAll : ISpatialFilter
        {
            public bool Accept(int index, Vector2 position)
            {
                return true;
            }
        }
    }
}
