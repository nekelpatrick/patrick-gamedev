using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public sealed class RegionPoints
    {
        private const float ValleyHalfWidth = WorldLayout.HalfWidth - 3f;
        private const float RegionInset = 1.6f;
        private const float CampClearance = 12f;

        private readonly List<Vector3>[] _survivors = new List<Vector3>[WorldLayout.RegionCount];
        private readonly List<Vector3>[] _dormant = new List<Vector3>[WorldLayout.RegionCount];

        public RegionPoints()
        {
            for (var i = 0; i < WorldLayout.RegionCount; i++)
            {
                _survivors[i] = new List<Vector3>(6);
                _dormant[i] = new List<Vector3>(12);
            }
        }

        public void AddSurvivor(int region, Vector3 point)
        {
            if (region >= 0 && region < WorldLayout.RegionCount)
            {
                _survivors[region].Add(new Vector3(point.x, 0f, point.z));
            }
        }

        public void AddDormant(int region, Vector3 point)
        {
            if (region >= 0 && region < WorldLayout.RegionCount)
            {
                _dormant[region].Add(new Vector3(point.x, 0f, point.z));
            }
        }

        public int SurvivorCount(int region)
        {
            return Valid(region) ? _survivors[region].Count : 0;
        }

        public int DormantCount(int region)
        {
            return Valid(region) ? _dormant[region].Count : 0;
        }

        public Vector3 Survivor(int region, int index)
        {
            if (!Valid(region) || _survivors[region].Count == 0)
            {
                return WorldLayout.RegionCenter(region);
            }
            var list = _survivors[region];
            return list[Mathf.Clamp(index, 0, list.Count - 1)];
        }

        public Vector3 Dormant(int region, int index)
        {
            if (!Valid(region) || _dormant[region].Count == 0)
            {
                return WorldLayout.RegionCenter(region);
            }
            var list = _dormant[region];
            return list[Mathf.Clamp(index, 0, list.Count - 1)];
        }

        public void Settle(ObstacleSet obstacles)
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                Settle(_survivors[region], region, obstacles, 0.7f, false);
                Settle(_dormant[region], region, obstacles, 0.9f, true);
            }
        }

        private static void Settle(List<Vector3> points, int region, ObstacleSet obstacles, float margin, bool keepFromCamp)
        {
            for (var i = points.Count - 1; i >= 0; i--)
            {
                if (TryFree(points[i], region, obstacles, margin, keepFromCamp, out var free))
                {
                    points[i] = free;
                }
                else
                {
                    points.RemoveAt(i);
                }
            }
        }

        internal static bool TryFree(Vector3 point, int region, ObstacleSet obstacles, float margin, bool keepFromCamp, out Vector3 free)
        {
            free = Clamp(point, region);
            if (Open(free, region, obstacles, margin, keepFromCamp))
            {
                return true;
            }
            for (var ring = 1; ring <= 10; ring++)
            {
                var radius = ring * 0.6f;
                for (var k = 0; k < 12; k++)
                {
                    var angle = k * Mathf.PI / 6f + ring * 0.37f;
                    var probe = Clamp(point + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius), region);
                    if (Open(probe, region, obstacles, margin, keepFromCamp))
                    {
                        free = probe;
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool Open(Vector3 point, int region, ObstacleSet obstacles, float margin, bool keepFromCamp)
        {
            if (obstacles != null && obstacles.Blocked(point, margin))
            {
                return false;
            }
            var mouth = WorldLayout.MouthPosition(region);
            var dx = point.x - mouth.x;
            var dz = point.z - mouth.z;
            var clear = WorldLayout.MouthRadius(region) * 1.25f + margin;
            if (dx * dx + dz * dz < clear * clear)
            {
                return false;
            }
            if (keepFromCamp)
            {
                var cx = point.x - WorldLayout.Camp.x;
                var cz = point.z - WorldLayout.Camp.z;
                if (cx * cx + cz * cz < CampClearance * CampClearance)
                {
                    return false;
                }
            }
            return true;
        }

        private static Vector3 Clamp(Vector3 point, int region)
        {
            point.x = Mathf.Clamp(point.x, -ValleyHalfWidth, ValleyHalfWidth);
            point.z = Mathf.Clamp(point.z, WorldLayout.RegionMinZ(region) + RegionInset, WorldLayout.RegionMaxZ(region) - RegionInset);
            point.y = 0f;
            return point;
        }

        private static bool Valid(int region)
        {
            return region >= 0 && region < WorldLayout.RegionCount;
        }
    }
}
