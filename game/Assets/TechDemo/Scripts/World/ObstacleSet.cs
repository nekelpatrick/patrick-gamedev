using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public sealed class ObstacleSet
    {
        private const float CellSize = 4f;

        private readonly List<Vector3> _items = new List<Vector3>(256);
        private readonly List<int> _next = new List<int>(256);
        private readonly int[] _heads;
        private readonly Bounds _area;
        private readonly int _columns;
        private readonly int _rows;
        private float _maxRadius;

        public ObstacleSet(Bounds area)
        {
            _area = area;
            _columns = Mathf.Max(1, Mathf.CeilToInt(area.size.x / CellSize));
            _rows = Mathf.Max(1, Mathf.CeilToInt(area.size.z / CellSize));
            _heads = new int[_columns * _rows];
            for (var i = 0; i < _heads.Length; i++)
            {
                _heads[i] = -1;
            }
        }

        public int Count => _items.Count;

        public void Add(Vector3 center, float radius)
        {
            if (radius <= 0.05f)
            {
                return;
            }
            var min = _area.min;
            var max = _area.max;
            if (center.x < min.x || center.x > max.x || center.z < min.z || center.z > max.z)
            {
                return;
            }
            var cell = Row(center.z) * _columns + Column(center.x);
            _next.Add(_heads[cell]);
            _heads[cell] = _items.Count;
            _items.Add(new Vector3(center.x, radius, center.z));
            _maxRadius = Mathf.Max(_maxRadius, radius);
        }

        public void Disable(int from, int to)
        {
            var end = Mathf.Min(to, _items.Count);
            for (var i = Mathf.Max(0, from); i < end; i++)
            {
                var item = _items[i];
                item.y = 0f;
                _items[i] = item;
            }
        }

        public void AddLine(Vector3 from, Vector3 to, float radius)
        {
            var delta = to - from;
            delta.y = 0f;
            var length = delta.magnitude;
            var step = Mathf.Max(0.4f, radius * 1.3f);
            var count = Mathf.Max(1, Mathf.CeilToInt(length / step));
            for (var i = 0; i <= count; i++)
            {
                Add(from + delta * ((float)i / count), radius);
            }
        }

        public void Enable(int from, int to, float[] radii)
        {
            var end = Mathf.Min(to, _items.Count);
            for (var i = Mathf.Max(0, from); i < end; i++)
            {
                var item = _items[i];
                var k = i - from;
                item.y = radii != null && k < radii.Length ? radii[k] : 0.5f;
                _items[i] = item;
                _maxRadius = Mathf.Max(_maxRadius, item.y);
            }
        }

        public void EnableOne(int index, float radius)
        {
            if (index < 0 || index >= _items.Count)
            {
                return;
            }
            var item = _items[index];
            item.y = Mathf.Max(0f, radius);
            _items[index] = item;
            _maxRadius = Mathf.Max(_maxRadius, item.y);
        }

        public bool Blocked(Vector3 point, float margin)
        {
            if (_items.Count == 0)
            {
                return false;
            }
            var reach = _maxRadius + margin;
            var column0 = Column(point.x - reach);
            var column1 = Column(point.x + reach);
            var row0 = Row(point.z - reach);
            var row1 = Row(point.z + reach);
            for (var row = row0; row <= row1; row++)
            {
                for (var column = column0; column <= column1; column++)
                {
                    for (var i = _heads[row * _columns + column]; i >= 0; i = _next[i])
                    {
                        var item = _items[i];
                        if (item.y <= 0f)
                        {
                            continue;
                        }
                        var dx = point.x - item.x;
                        var dz = point.z - item.z;
                        var near = item.y + margin;
                        if (dx * dx + dz * dz < near * near)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public void Get(int index, out Vector3 center, out float radius)
        {
            if (index < 0 || index >= _items.Count)
            {
                center = Vector3.zero;
                radius = 0f;
                return;
            }
            var item = _items[index];
            center = new Vector3(item.x, 0f, item.z);
            radius = item.y;
        }

        private int Column(float x)
        {
            return Mathf.Clamp((int)Mathf.Floor((x - _area.min.x) / CellSize), 0, _columns - 1);
        }

        private int Row(float z)
        {
            return Mathf.Clamp((int)Mathf.Floor((z - _area.min.z) / CellSize), 0, _rows - 1);
        }
    }
}
