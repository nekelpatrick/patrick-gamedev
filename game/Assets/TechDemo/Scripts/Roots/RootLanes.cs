using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public static class RootLanes
    {
        public const float MainHalfWidth = 1.75f;
        public const float SideHalfWidth = 1f;
        public const int MaxSideLanes = 2;
        private const float WallGap = 0.9f;
        private const float S = WorldLayout.Scale;

        public static Vector2[] MainStops(int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var east = new Vector2(mouth.x + WorldLayout.MouthRadius(region) + 2.2f, mouth.z);
            var minZ = WorldLayout.RegionMinZ(region);
            var maxZ = WorldLayout.RegionMaxZ(region);
            switch (region)
            {
                case 0:
                    return new[] { new Vector2(0f, WorldLayout.Camp.z + WorldLayout.CampRadius - 1f), east, new Vector2(-3f * S, maxZ - WallGap) };
                case 1:
                    return new[] { new Vector2(-3f * S, minZ + WallGap), east, new Vector2(8f * S, maxZ - WallGap) };
                default:
                    return new[] { new Vector2(8f * S, minZ + WallGap), east, new Vector2(2f * S, maxZ - WallGap) };
            }
        }

        public static void Plan(RootSite site, List<RootLane> lanes)
        {
            var path = new List<Vector2>(256);
            var points = new List<Vector2>(256);
            var finder = new RootLaneFinder(site);
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var stops = MainStops(region);
                points.Clear();
                for (var s = 1; s < stops.Length; s++)
                {
                    finder.Find(region, stops[s - 1], stops[s], MainHalfWidth, path);
                    var from = points.Count > 0 ? 1 : 0;
                    for (var i = from; i < path.Count; i++)
                    {
                        points.Add(path[i]);
                    }
                }
                var main = new RootLane(Shape(points, site, MainHalfWidth, site.Seed + region * 17), MainHalfWidth, region, true);
                lanes.Add(main);
                var sides = 0;
                for (var i = 0; i < site.Survivors.Count && sides < MaxSideLanes; i++)
                {
                    var survivor = site.Survivors[i];
                    if ((int)survivor.z != region)
                    {
                        continue;
                    }
                    var spot = new Vector2(survivor.x, survivor.y);
                    if (main.Distance(spot) < MainHalfWidth + 2.5f)
                    {
                        continue;
                    }
                    var start = Nearest(main, spot);
                    finder.Find(region, start, spot, SideHalfWidth, path);
                    lanes.Add(new RootLane(Shape(path, site, SideHalfWidth, site.Seed + region * 17 + 5 + i), SideHalfWidth, region, false));
                    sides++;
                }
            }
        }

        private static Vector2 Nearest(RootLane lane, Vector2 point)
        {
            var best = lane.Point(0);
            var bestDistance = float.MaxValue;
            for (var i = 0; i < lane.Count; i++)
            {
                var d = (lane.Point(i) - point).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = lane.Point(i);
                }
            }
            return best;
        }

        private static Vector2[] Shape(List<Vector2> raw, RootSite site, float halfWidth, int seed)
        {
            var smooth = new List<Vector2>(raw);
            for (var pass = 0; pass < 3; pass++)
            {
                if (smooth.Count < 3)
                {
                    break;
                }
                var next = new List<Vector2>(smooth.Count * 2);
                next.Add(smooth[0]);
                for (var i = 0; i < smooth.Count - 1; i++)
                {
                    next.Add(Vector2.Lerp(smooth[i], smooth[i + 1], 0.25f));
                    next.Add(Vector2.Lerp(smooth[i], smooth[i + 1], 0.75f));
                }
                next.Add(smooth[smooth.Count - 1]);
                smooth = next;
            }
            var result = new List<Vector2>(smooth.Count);
            var travelled = 0f;
            var last = smooth[0];
            for (var i = 0; i < smooth.Count; i++)
            {
                var p = smooth[i];
                travelled += (p - last).magnitude;
                last = p;
                if (result.Count > 0 && i < smooth.Count - 1 && (p - result[result.Count - 1]).sqrMagnitude < 0.64f)
                {
                    continue;
                }
                var forward = smooth[Mathf.Min(i + 1, smooth.Count - 1)] - smooth[Mathf.Max(i - 1, 0)];
                var side = forward.sqrMagnitude > 1e-6f ? new Vector2(-forward.y, forward.x).normalized : Vector2.zero;
                var ends = Mathf.Min(i, smooth.Count - 1 - i);
                var fade = Mathf.Clamp01(ends / 6f);
                var wiggle = (WorldNoise.Smooth(travelled * 0.16f, seed) - 0.5f) * 1.4f * fade;
                var moved = p + side * wiggle;
                result.Add(site.Solid(moved, halfWidth) ? p : moved);
            }
            return result.ToArray();
        }
    }
}
