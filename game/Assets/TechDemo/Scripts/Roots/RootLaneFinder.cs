using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    internal sealed class RootLaneFinder
    {
        private const float Cell = 1f;
        private const float EdgeX = WorldLayout.HalfWidth - 2f;
        private const int Columns = (int)((EdgeX + 1f) * 2f / Cell);

        private readonly RootSite _site;
        private readonly float[] _cost;
        private readonly int[] _from;
        private readonly bool[] _closed;
        private readonly int[] _heap;
        private readonly float[] _heapKey;
        private readonly int _rows;
        private int _heapCount;

        public RootLaneFinder(RootSite site)
        {
            _site = site;
            _rows = Mathf.CeilToInt(WorldLayout.RegionDepth / Cell);
            var cells = Columns * _rows;
            _cost = new float[cells];
            _from = new int[cells];
            _closed = new bool[cells];
            _heap = new int[cells * 8];
            _heapKey = new float[cells * 8];
        }

        public void Find(int region, Vector2 start, Vector2 goal, float halfWidth, List<Vector2> path)
        {
            path.Clear();
            var minZ = WorldLayout.RegionMinZ(region);
            var startCell = CellOf(start, minZ);
            var goalCell = CellOf(goal, minZ);
            for (var i = 0; i < _cost.Length; i++)
            {
                _cost[i] = float.MaxValue;
                _from[i] = -1;
                _closed[i] = false;
            }
            _heapCount = 0;
            _cost[startCell] = 0f;
            Push(startCell, Heuristic(startCell, goalCell));
            var found = false;
            while (_heapCount > 0)
            {
                var cell = Pop();
                if (_closed[cell])
                {
                    continue;
                }
                _closed[cell] = true;
                if (cell == goalCell)
                {
                    found = true;
                    break;
                }
                var cx = cell % Columns;
                var cz = cell / Columns;
                for (var dz = -1; dz <= 1; dz++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0)
                        {
                            continue;
                        }
                        var nx = cx + dx;
                        var nz = cz + dz;
                        if (nx < 0 || nz < 0 || nx >= Columns || nz >= _rows)
                        {
                            continue;
                        }
                        var next = nz * Columns + nx;
                        if (_closed[next])
                        {
                            continue;
                        }
                        var center = Center(next, minZ);
                        var step = Step(center, halfWidth, next == goalCell);
                        if (step < 0f)
                        {
                            continue;
                        }
                        var cost = _cost[cell] + step * (dx != 0 && dz != 0 ? 1.4142f : 1f);
                        if (cost < _cost[next])
                        {
                            _cost[next] = cost;
                            _from[next] = cell;
                            Push(next, cost + Heuristic(next, goalCell));
                        }
                    }
                }
            }
            if (!found)
            {
                var count = Mathf.Max(2, Mathf.CeilToInt((goal - start).magnitude / Cell));
                for (var i = 0; i <= count; i++)
                {
                    path.Add(Vector2.Lerp(start, goal, (float)i / count));
                }
                return;
            }
            var walk = goalCell;
            while (walk >= 0)
            {
                path.Add(walk == goalCell ? goal : (walk == startCell ? start : Center(walk, minZ)));
                walk = _from[walk];
            }
            path.Reverse();
        }

        private float Step(Vector2 center, float halfWidth, bool goal)
        {
            if (!goal && _site.Solid(center, halfWidth + 0.5f))
            {
                return -1f;
            }
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var mouth = WorldLayout.MouthPosition(region);
                var dx = center.x - mouth.x;
                var dz = center.y - mouth.z;
                var reach = WorldLayout.MouthRadius(region) + halfWidth * 0.5f;
                if (!goal && dx * dx + dz * dz < reach * reach)
                {
                    return -1f;
                }
            }
            var wet = GroundNoise.Fbm(center.x * 0.09f, center.y * 0.09f, _site.Seed + 41);
            var near = _site.Solid(center, halfWidth + 1.6f) ? 1.5f : 0f;
            return 1f + wet * 0.7f + near;
        }

        private int CellOf(Vector2 point, float minZ)
        {
            var x = Mathf.Clamp(Mathf.FloorToInt((point.x + EdgeX + 1f) / Cell), 0, Columns - 1);
            var z = Mathf.Clamp(Mathf.FloorToInt((point.y - minZ) / Cell), 0, _rows - 1);
            return z * Columns + x;
        }

        private Vector2 Center(int cell, float minZ)
        {
            return new Vector2(-EdgeX - 1f + (cell % Columns + 0.5f) * Cell, minZ + (cell / Columns + 0.5f) * Cell);
        }

        private float Heuristic(int a, int b)
        {
            var dx = Mathf.Abs(a % Columns - b % Columns);
            var dz = Mathf.Abs(a / Columns - b / Columns);
            return (Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz)) * Cell;
        }

        private void Push(int cell, float key)
        {
            if (_heapCount >= _heap.Length)
            {
                return;
            }
            var i = _heapCount++;
            _heap[i] = cell;
            _heapKey[i] = key;
            while (i > 0)
            {
                var parent = (i - 1) >> 1;
                if (_heapKey[parent] <= _heapKey[i])
                {
                    break;
                }
                Swap(i, parent);
                i = parent;
            }
        }

        private int Pop()
        {
            var top = _heap[0];
            _heapCount--;
            _heap[0] = _heap[_heapCount];
            _heapKey[0] = _heapKey[_heapCount];
            var i = 0;
            while (true)
            {
                var left = i * 2 + 1;
                var right = left + 1;
                var smallest = i;
                if (left < _heapCount && _heapKey[left] < _heapKey[smallest])
                {
                    smallest = left;
                }
                if (right < _heapCount && _heapKey[right] < _heapKey[smallest])
                {
                    smallest = right;
                }
                if (smallest == i)
                {
                    break;
                }
                Swap(i, smallest);
                i = smallest;
            }
            return top;
        }

        private void Swap(int a, int b)
        {
            var cell = _heap[a];
            _heap[a] = _heap[b];
            _heap[b] = cell;
            var key = _heapKey[a];
            _heapKey[a] = _heapKey[b];
            _heapKey[b] = key;
        }
    }
}
