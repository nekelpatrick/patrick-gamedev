using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public sealed class ObstacleSet
    {
        private readonly List<Vector3> _items = new List<Vector3>(256);
        private readonly Bounds _area;

        public ObstacleSet(Bounds area)
        {
            _area = area;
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
            _items.Add(new Vector3(center.x, radius, center.z));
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
        }

        public bool Blocked(Vector3 point, float margin)
        {
            for (var i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                if (item.y <= 0f)
                {
                    continue;
                }
                var dx = point.x - item.x;
                var dz = point.z - item.z;
                var reach = item.y + margin;
                if (dx * dx + dz * dz < reach * reach)
                {
                    return true;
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
    }
}
