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
