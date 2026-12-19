using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class RootNetwork
    {
        public const float CampPad = 1.5f;
        public const float LaneMargin = 0.3f;
        public const float MaxThicketShare = 0.35f;
        public const float MaxThicketRadius = 4f;
        public const float ChokeGap = 3f;
        public const float ChokeSpacing = 12f;
        public const int MaxChokes = 2;
        public const float PoolSpacing = 15f;
        public const float ChokeMouthGap = 10f;
        public const float MouthRing = 5f;
        public const float RouteClear = 7f;
        public const float SnagMouthGap = 6f;
        public const int MaxNodes = 240000 * Area;
        public const int MoundsPerRegion = 2;
        public const float MoundMinRadius = 1.6f;
        public const float MoundMaxRadius = 2.1f;
        public const float MoundSpacing = 18f;
        public const int DebrisRibs = 0;
        public const int DebrisSkull = 1;
        public const int DebrisBones = 2;
        public const int DebrisHelm = 3;
        public const int DebrisKinds = 4;
        private const float LaneCell = 0.5f;
        private const float OccupyCell = 0.25f;
        private const float LaneSlack = 0.36f;
        private const float FarClear = 99f;
        private const float LaneReach = 7f;
        private const float EdgeX = WorldLayout.HalfWidth - 1.5f;
        private const int Area = (int)(WorldLayout.Scale * WorldLayout.Scale);
        private const float BandMargin = 1.2f;
        private const float FillNear = 0.36f;
        private const float FillFar = 0.18f;
        private const float Patch = 10f;
        private const int PatchColumns = (int)(WorldLayout.Width / Patch) + 1;
        private const int PatchRows = (int)(WorldLayout.RegionDepth / Patch);
        private const float TipBone = 0.32f;
        private const float SnagClearance = 3.2f;
        private const float MinArm = 1.6f;

        private const float Tau = Mathf.PI * 2f;
        private static readonly int[] ChokesPerRegion = { 2, 2, 2 };
        private static readonly int[] ThicketsPerRegion = { 3, 4, 4 };
        private static readonly int[] PoolsPerRegion = { 1, 2, 1 };

        private readonly RootSite _site;
        private readonly SeededRandom _random;
        private readonly Queue<RootSprout> _sprouts = new Queue<RootSprout>(128);
        private readonly List<Vector3> _pockets = new List<Vector3>(8);
        private readonly float[] _laneClear;
        private readonly byte[] _occupied;
        private readonly int _laneColumns;
        private readonly int _laneRows;
        private readonly int _occupyColumns;
        private readonly int _occupyRows;
        private readonly float _minX;
        private readonly float _minZ;
        private int _noise;

        public RootNetwork(RootSite site)
        {
            _site = site;
            _random = new SeededRandom(site.Seed * 7919 + 17);
            _noise = site.Seed * 31 + 5;
            var area = WorldLayout.PlayArea;
            _minX = area.min.x;
            _minZ = area.min.z;
            _laneColumns = Mathf.CeilToInt(area.size.x / LaneCell);
            _laneRows = Mathf.CeilToInt(area.size.z / LaneCell);
            _occupyColumns = Mathf.CeilToInt(area.size.x / OccupyCell);
            _occupyRows = Mathf.CeilToInt(area.size.z / OccupyCell);
            _laneClear = new float[_laneColumns * _laneRows];
            _occupied = new byte[_occupyColumns * _occupyRows];
            Footing = new FootingGrid(area);
            site.Mounds.Clear();
            RootLanes.Plan(site, Lanes);
            PlaceMounds();
            if (Mounds.Count > 0)
            {
                Lanes.Clear();
                RootLanes.Plan(site, Lanes);
            }
            RasterLanes();
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                PlaceChokes(region);
            }
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                PlaceThickets(region);
                PlacePools(region);
            }
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                Trunks(region);
            }
            ChokeWalls();
            for (var i = 0; i < Mounds.Count; i++)
            {
                Mound(Mounds[i]);
            }
            Tangles();
            Climbers();
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                PlaceSnags(region);
            }
            Drapes();
            Dips();
            PlaceDebris();
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                Fill(region);
            }
            Drips();
            PaintFooting();
        }

        public List<RootNode> Nodes { get; } = new List<RootNode>(65536);

        public List<RootStrand> Strands { get; } = new List<RootStrand>(4096);

        public List<RootLane> Lanes { get; } = new List<RootLane>(12);

        public List<RootChoke> Chokes { get; } = new List<RootChoke>(8);

        public List<Vector4> Thickets { get; } = new List<Vector4>(24);

        public List<Vector4> Pools { get; } = new List<Vector4>(8);

        public List<Vector4> Debris { get; } = new List<Vector4>(32);

        public List<Vector4> Snags { get; } = new List<Vector4>(24);

        public List<Vector4> Mounds { get; } = new List<Vector4>(8);

        public FootingGrid Footing { get; }

        public float LaneClearance(Vector2 point)
        {
            var best = FarClear;
            for (var i = 0; i < Lanes.Count; i++)
            {
                best = Mathf.Min(best, Lanes[i].Clearance(point));
            }
            return best;
        }

        public float Length(byte kind)
        {
            var total = 0f;
            for (var s = 0; s < Strands.Count; s++)
            {
                var strand = Strands[s];
                if (strand.Kind != kind)
                {
                    continue;
                }
                for (var i = 1; i < strand.Count; i++)
                {
                    total += (Nodes[strand.First + i].Position - Nodes[strand.First + i - 1].Position).magnitude;
                }
            }
            return total;
        }

        public long Fingerprint()
        {
            unchecked
            {
                long hash = 1469598103934665603L;
                for (var i = 0; i < Nodes.Count; i++)
                {
                    var p = Nodes[i].Position;
                    hash = (hash ^ Mathf.RoundToInt(p.x * 1000f)) * 1099511628211L;
                    hash = (hash ^ Mathf.RoundToInt(p.y * 1000f)) * 1099511628211L;
                    hash = (hash ^ Mathf.RoundToInt(p.z * 1000f)) * 1099511628211L;
                    hash = (hash ^ Mathf.RoundToInt(Nodes[i].Radius * 1000f)) * 1099511628211L;
                }
                for (var i = 0; i < Strands.Count; i++)
                {
                    hash = (hash ^ (Strands[i].Count * 7 + Strands[i].Kind)) * 1099511628211L;
                }
                return hash;
            }
        }

        public float ThicketShare(int region)
        {
            var area = 0f;
            for (var i = 0; i < Thickets.Count; i++)
            {
                if ((int)Thickets[i].w == region)
                {
                    area += Mathf.PI * Thickets[i].z * Thickets[i].z;
                }
            }
            return area / (WorldLayout.Width * WorldLayout.RegionDepth);
        }

        private void RasterLanes()
        {
            for (var i = 0; i < _laneClear.Length; i++)
            {
                _laneClear[i] = FarClear;
            }
            for (var l = 0; l < Lanes.Count; l++)
            {
                var lane = Lanes[l];
                for (var s = 1; s < lane.Count; s++)
                {
                    var a = lane.Point(s - 1);
                    var b = lane.Point(s);
                    var reach = lane.HalfWidth + LaneReach;
                    var c0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach - _minX) / LaneCell));
                    var c1 = Mathf.Min(_laneColumns - 1, Mathf.FloorToInt((Mathf.Max(a.x, b.x) + reach - _minX) / LaneCell));
                    var r0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - reach - _minZ) / LaneCell));
                    var r1 = Mathf.Min(_laneRows - 1, Mathf.FloorToInt((Mathf.Max(a.y, b.y) + reach - _minZ) / LaneCell));
                    var ab = b - a;
                    var sqr = Mathf.Max(ab.sqrMagnitude, 1e-6f);
                    for (var row = r0; row <= r1; row++)
                    {
                        for (var column = c0; column <= c1; column++)
                        {
                            var p = new Vector2(_minX + (column + 0.5f) * LaneCell, _minZ + (row + 0.5f) * LaneCell);
                            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / sqr);
                            var clear = (a + ab * t - p).magnitude - lane.HalfWidth;
                            var index = row * _laneColumns + column;
                            if (clear < _laneClear[index])
                            {
                                _laneClear[index] = clear;
                            }
                        }
                    }
                }
            }
        }

        private float FastClearance(Vector2 point)
        {
            var column = Mathf.FloorToInt((point.x - _minX) / LaneCell);
            var row = Mathf.FloorToInt((point.y - _minZ) / LaneCell);
            if (column < 0 || row < 0 || column >= _laneColumns || row >= _laneRows)
            {
                return FarClear;
            }
            return _laneClear[row * _laneColumns + column] - LaneSlack;
        }

        private bool InBand(Vector2 point, int region, float margin)
        {
            if (point.x < -EdgeX + margin || point.x > EdgeX - margin)
            {
                return false;
            }
            var minZ = WorldLayout.RegionMinZ(region) + BandMargin + margin;
            var maxZ = WorldLayout.RegionMaxZ(region) - BandMargin - margin;
            return point.y >= minZ && point.y <= maxZ;
        }

        private bool InMouth(Vector2 point, float margin)
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var mouth = WorldLayout.MouthPosition(region);
                var reach = WorldLayout.MouthRadius(region) * 0.72f + margin;
                var dx = point.x - mouth.x;
                var dz = point.y - mouth.z;
                if (dx * dx + dz * dz < reach * reach)
                {
                    return true;
                }
            }
            return false;
        }

        private bool Pocketed(Vector2 point, float margin)
        {
            for (var i = 0; i < _pockets.Count; i++)
            {
                var pocket = _pockets[i];
                var dx = point.x - pocket.x;
                var dz = point.y - pocket.y;
                var reach = pocket.z + margin;
                if (dx * dx + dz * dz < reach * reach)
                {
                    return true;
                }
            }
            return false;
        }

        private bool Clear(Vector2 point, float radius, int region)
        {
            return InBand(point, region, 0f)
                && FastClearance(point) >= radius + LaneMargin
                && !_site.Kept(point, radius + 0.15f)
                && !Pocketed(point, radius)
                && !InMouth(point, radius);
        }

        private bool Open(Vector2 point, float radius, int region)
        {
            return Clear(point, radius, region) && !_site.Solid(point, radius + 0.05f);
        }

        private bool Emerging(Vector2 point, float radius, int region)
        {
            return InBand(point, region, 0f) && FastClearance(point) >= radius + LaneMargin && !_site.Kept(point, radius + 0.15f) && !Pocketed(point, radius);
        }

        private float Occupant(Vector2 point)
        {
            var column = Mathf.FloorToInt((point.x - _minX) / OccupyCell);
            var row = Mathf.FloorToInt((point.y - _minZ) / OccupyCell);
            if (column < 0 || row < 0 || column >= _occupyColumns || row >= _occupyRows)
            {
                return 0f;
            }
            return _occupied[row * _occupyColumns + column] * 0.01f;
        }

        private void Occupy(Vector2 point, float radius)
        {
            var reach = radius + 0.04f;
            var c0 = Mathf.Max(0, Mathf.FloorToInt((point.x - reach - _minX) / OccupyCell));
            var c1 = Mathf.Min(_occupyColumns - 1, Mathf.FloorToInt((point.x + reach - _minX) / OccupyCell));
            var r0 = Mathf.Max(0, Mathf.FloorToInt((point.y - reach - _minZ) / OccupyCell));
            var r1 = Mathf.Min(_occupyRows - 1, Mathf.FloorToInt((point.y + reach - _minZ) / OccupyCell));
            var value = (byte)Mathf.Clamp(Mathf.RoundToInt(radius * 100f), 1, 255);
            for (var row = r0; row <= r1; row++)
            {
                for (var column = c0; column <= c1; column++)
                {
                    var index = row * _occupyColumns + column;
                    if (_occupied[index] < value)
                    {
                        _occupied[index] = value;
                    }
                }
            }
        }

        private void Commit(int first, int region, byte kind)
        {
            var count = Nodes.Count - first;
            if (count < 2)
            {
                Nodes.RemoveRange(first, count);
                return;
            }
            Strands.Add(new RootStrand(first, count, region, kind));
            for (var i = first; i < Nodes.Count; i++)
            {
                var node = Nodes[i];
                if (kind != RootStrand.Wall)
                {
                    var xz = new Vector2(node.Position.x, node.Position.z);
                    if (FastClearance(xz) < node.Radius * 0.5f + 0.05f || _site.Kept(xz, 0f))
                    {
                        node.Position.y = Mathf.Min(node.Position.y, -node.Radius * 1.6f);
                        Nodes[i] = node;
                    }
                }
                if (node.Position.y < node.Radius + 0.12f && node.Position.y > -node.Radius * 1.2f)
                {
                    Occupy(new Vector2(node.Position.x, node.Position.z), node.Radius);
                }
            }
        }

        private static byte KindOf(float radius)
        {
            if (radius >= 0.15f)
            {
                return RootStrand.Trunk;
            }
            return radius >= 0.055f ? RootStrand.Branch : RootStrand.Twig;
        }

        private static Vector2 Rotate(Vector2 v, float angle)
        {
            var c = Mathf.Cos(angle);
            var s = Mathf.Sin(angle);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static float Crust(float t, byte kind)
        {
            return Mathf.Clamp01(0.9f - t) * (kind == RootStrand.Twig ? 0.3f : 1f);
        }

        private void Add(Vector3 position, float radius, float flat, Vector3 press, float bone, float crust)
        {
            Nodes.Add(new RootNode(position, Mathf.Max(0.012f, radius), press, flat, bone, crust));
        }

        private void BoneTips(int first, float span)
        {
            var travelled = 0f;
            for (var i = Nodes.Count - 1; i >= first; i--)
            {
                var node = Nodes[i];
                if (i < Nodes.Count - 1)
                {
                    travelled += (Nodes[i + 1].Position - node.Position).magnitude;
                }
                if (travelled > span)
                {
                    break;
                }
                node.Bone = Mathf.Max(node.Bone, 1f - travelled / span);
                Nodes[i] = node;
            }
        }

        private void Sink(int first, float span)
        {
            var travelled = 0f;
            for (var i = Nodes.Count - 1; i >= first; i--)
            {
                var node = Nodes[i];
                if (i < Nodes.Count - 1)
                {
                    travelled += (Nodes[i + 1].Position - node.Position).magnitude;
                }
                if (travelled > span)
                {
                    break;
                }
                var t = 1f - travelled / span;
                node.Position.y = Mathf.Lerp(node.Position.y, -node.Radius * 1.6f, t);
                Nodes[i] = node;
            }
        }

        private void PlaceChokes(int region)
        {
            var placed = 0;
            for (var pass = 0; pass < 2; pass++)
            {
                for (var i = 0; i < Lanes.Count; i++)
                {
                    var lane = Lanes[i];
                    if (lane.Region == region && lane.Main == (pass == 0) && placed < ChokesPerRegion[region])
                    {
                        placed += PlaceChokes(region, lane, ChokesPerRegion[region] - placed);
                    }
                }
            }
        }

        private int PlaceChokes(int region, RootLane lane, int wanted)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var mouthXz = new Vector2(mouth.x, mouth.z);
            var placed = 0;
            var offset = _random.Range(0f, 3f);
            var start = lane.Main ? 5f : 3f;
            var end = lane.Length - 3f;
            for (var d = start + offset; d < end && placed < wanted; d += 1f)
            {
                var center = lane.At(d, out var along);
                if ((center - mouthXz).magnitude < WorldLayout.MouthRadius(region) + ChokeMouthGap)
                {
                    continue;
                }
                if (!InBand(center, region, 2.5f) || NearChoke(center, ChokeSpacing) || NearSurvivor(center, 4f) || RouteGap(center, region) < RouteClear)
                {
                    continue;
                }
                var arm = _random.Range(3.4f, 4.6f) * WorldLayout.Scale;
                var armA = ArmReach(center, along, 0, arm, region);
                var armB = ArmReach(center, along, 1, arm, region);
                if (armA < MinArm || armB < MinArm)
                {
                    continue;
                }
                var choke = new RootChoke(region, center, along, ChokeGap, armA, armB);
                if (_site.Solid(choke.Pocket, 0.9f) || _site.Kept(choke.Pocket, 0.5f) || _site.Solid(center, ChokeGap * 0.5f))
                {
                    continue;
                }
                Chokes.Add(choke);
                _pockets.Add(new Vector3(choke.Pocket.x, choke.Pocket.y, 2.6f));
                _pockets.Add(new Vector3(center.x + along.x * 1.6f, center.y + along.y * 1.6f, 1.6f));
                for (var side = 0; side < 2; side++)
                {
                    choke.ArmEnds(side, out _, out var outer);
                    var across = choke.Side * (side == 0 ? -1f : 1f);
                    var spot = outer + across * 1.2f + along * 0.6f;
                    if (InBand(spot, region, 2f) && FastClearance(spot) > 2.6f && !_site.Kept(spot, 2f) && !Pocketed(spot, 2.6f) && MouthGap(spot, region) > MouthRing + 2.6f)
                    {
                        Thickets.Add(new Vector4(spot.x, spot.y, 2.1f, region));
                    }
                }
                placed++;
                d += ChokeSpacing;
            }
            return placed;
        }

        private float ArmReach(Vector2 center, Vector2 along, int side, float arm, int region)
        {
            var across = new Vector2(-along.y, along.x) * (side == 0 ? -1f : 1f);
            var inner = center + across * (ChokeGap * 0.5f);
            var direction = RootChoke.ArmDirection(along, side);
            var reach = 0f;
            for (var d = 0f; d <= arm + 0.001f; d += 0.25f)
            {
                var p = inner + direction * d;
                if (!InBand(p, region, 0.5f) || _site.Kept(p, 0.8f) || InMouth(p, 1.5f) || (d > 1f && FastClearance(p) < LaneMargin))
                {
                    break;
                }
                if (_site.Solid(p, 0.5f))
                {
                    return d < 0.9f ? 0f : d;
                }
                reach = d;
            }
            return reach;
        }

        private bool NearChoke(Vector2 point, float distance)
        {
            for (var i = 0; i < Chokes.Count; i++)
            {
                if ((Chokes[i].Center - point).sqrMagnitude < distance * distance)
                {
                    return true;
                }
            }
            return false;
        }

        private bool NearSurvivor(Vector2 point, float distance)
        {
            for (var i = 0; i < _site.Survivors.Count; i++)
            {
                var s = _site.Survivors[i];
                var dx = point.x - s.x;
                var dz = point.y - s.y;
                if (dx * dx + dz * dz < distance * distance)
                {
                    return true;
                }
            }
            return false;
        }

        private bool NearPatch(Vector2 point, float radius, float gap)
        {
            for (var i = 0; i < Thickets.Count; i++)
            {
                var t = Thickets[i];
                var reach = t.z + radius + gap;
                if ((new Vector2(t.x, t.y) - point).sqrMagnitude < reach * reach)
                {
                    return true;
                }
            }
            for (var i = 0; i < Pools.Count; i++)
            {
                var p = Pools[i];
                var reach = p.z + radius + gap;
                if ((new Vector2(p.x, p.y) - point).sqrMagnitude < reach * reach)
                {
                    return true;
                }
            }
            return false;
        }

        private Vector2 RandomIn(int region, float margin)
        {
            var minZ = WorldLayout.RegionMinZ(region) + BandMargin + margin;
            var maxZ = WorldLayout.RegionMaxZ(region) - BandMargin - margin;
            return new Vector2(_random.Range(-EdgeX + margin, EdgeX - margin), _random.Range(minZ, maxZ));
        }

        public static float RouteGap(Vector2 point, int region)
        {
            var start = region == 0 ? WorldLayout.Camp : WorldLayout.MouthPosition(region - 1);
            var end = WorldLayout.MouthPosition(region);
            var a = new Vector2(start.x, start.z);
            var ab = new Vector2(end.x, end.z) - a;
            var t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return (point - (a + ab * t)).magnitude;
        }

        private float MouthGap(Vector2 point, int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            return (point - new Vector2(mouth.x, mouth.z)).magnitude - WorldLayout.MouthRadius(region);
        }

        private void PlaceThickets(int region)
        {
            var wanted = ThicketsPerRegion[region] * Area;
            var placed = 0;
            for (var attempt = 0; attempt < 90 * Area && placed < wanted; attempt++)
            {
                var radius = _random.Range(2.6f, 3.8f);
                var center = RandomIn(region, radius + 0.5f);
                if (FastClearance(center) < radius + 1.2f || _site.Kept(center, radius) || Pocketed(center, radius + 0.5f))
                {
                    continue;
                }
                if (MouthGap(center, region) < radius + MouthRing + 0.5f || NearPatch(center, radius, 1.5f) || NearSurvivor(center, radius + 2.5f))
                {
                    continue;
                }
                if (ThicketShare(region) + Mathf.PI * radius * radius / (WorldLayout.Width * WorldLayout.RegionDepth) > MaxThicketShare)
                {
                    break;
                }
                Thickets.Add(new Vector4(center.x, center.y, radius, region));
                placed++;
            }
        }

        private void PlacePools(int region)
        {
            var wanted = PoolsPerRegion[region] * Area;
            var placed = 0;
            for (var attempt = 0; attempt < 90 * Area && placed < wanted; attempt++)
            {
                var radius = _random.Range(1.1f, 2.4f);
                var center = RandomIn(region, radius + 2f);
                if (FastClearance(center) < radius + 1.4f || _site.Kept(center, radius + 0.8f) || _site.Solid(center, radius + 0.6f))
                {
                    continue;
                }
                if (Pocketed(center, radius + 1f) || MouthGap(center, region) < radius + MouthRing + 0.5f || NearPatch(center, radius, 1.2f) || NearSurvivor(center, radius + 2f))
                {
                    continue;
                }
                var crowded = false;
                for (var i = 0; i < Pools.Count; i++)
                {
                    if ((new Vector2(Pools[i].x, Pools[i].y) - center).sqrMagnitude < PoolSpacing * PoolSpacing)
                    {
                        crowded = true;
                    }
                }
                if (crowded)
                {
                    continue;
                }
                Pools.Add(new Vector4(center.x, center.y, radius, region));
                placed++;
            }
        }

        private void Trunks(int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var mouthXz = new Vector2(mouth.x, mouth.z);
            var radius = WorldLayout.MouthRadius(region);
            var count = _random.Range(5, 9);
            var spin = _random.Range(0f, Tau);
            var targets = new List<Vector2>(16);
            for (var i = 0; i < _site.Climbs.Count; i++)
            {
                var foot = _site.Climbs[i].Foot;
                var p = new Vector2(foot.x, foot.z);
                if (WorldLayout.RegionAt(foot) == region && FastClearance(p) > 1f)
                {
                    targets.Add(p);
                }
            }
            for (var i = 0; i < _site.Bodies.Count; i++)
            {
                var body = _site.Bodies[i];
                var p = new Vector2(body.x, body.y);
                if (WorldLayout.RegionAt(new Vector3(body.x, 0f, body.y)) == region && FastClearance(p) > 1f)
                {
                    targets.Add(p);
                }
            }
            targets.Sort((a, b) => (a - mouthXz).sqrMagnitude.CompareTo((b - mouthXz).sqrMagnitude));
            var north = new Vector2(_random.Range(-12f, 12f) * WorldLayout.Scale, WorldLayout.RegionMaxZ(region)) - mouthXz;
            for (var k = 0; k < count; k++)
            {
                var angle = spin + (k + _random.Range(-0.3f, 0.3f)) * Tau / count;
                var heading = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var sprout = new RootSprout
                {
                    Radius = _random.Range(0.18f, 0.3f),
                    Length = _random.Range(16f, 30f) * WorldLayout.Scale,
                    Region = region,
                    Depth = 0,
                    Emerge = true
                };
                if (k % 2 == 1 && targets.Count > 0)
                {
                    var target = targets[(k / 2) % targets.Count];
                    sprout.Target = target;
                    sprout.HasTarget = true;
                    heading = (target - mouthXz).normalized;
                }
                else if (k == 0)
                {
                    sprout.Target = mouthXz + north;
                    sprout.HasTarget = true;
                    heading = north.normalized;
                }
                sprout.Heading = heading;
                sprout.Start = mouthXz + heading * (radius * 0.82f);
                sprout.StartY = -0.35f;
                _sprouts.Enqueue(sprout);
                Drain();
            }
        }

        private void Drain()
        {
            while (_sprouts.Count > 0 && Nodes.Count < MaxNodes)
            {
                Grow(_sprouts.Dequeue());
            }
            _sprouts.Clear();
        }

        private void Grow(RootSprout sprout)
        {
            var kind = KindOf(sprout.Radius);
            var first = Nodes.Count;
            var position = sprout.Start;
            var heading = sprout.Heading.sqrMagnitude > 1e-6f ? sprout.Heading.normalized : Vector2.up;
            var step = kind == RootStrand.Trunk ? 0.34f : (kind == RootStrand.Branch ? 0.28f : 0.18f);
            var turn = kind == RootStrand.Trunk ? 0.9f : 1.6f;
            var seed = ++_noise;
            var along = 0f;
            var nextFork = _random.Range(3f, 6f);
            var nextArch = kind == RootStrand.Trunk ? _random.Range(3f, 7f) : _random.Range(2.5f, 6f);
            var archLeft = 0f;
            var archSpan = 1f;
            var archHeight = 0f;
            var tipShare = kind == RootStrand.Twig ? 0.2f : 0.32f;
            var blocked = false;
            Add(new Vector3(position.x, sprout.Emerge ? sprout.StartY : -sprout.Radius * 0.3f, position.y), sprout.Radius, 1.2f, Vector3.up, 0f, Crust(0f, kind));
            while (along < sprout.Length)
            {
                var wander = (WorldNoise.Smooth(along * 0.32f, seed) - 0.5f) * 2f * turn * step;
                heading = Rotate(heading, wander);
                if (sprout.HasTarget)
                {
                    var to = sprout.Target - position;
                    if (to.sqrMagnitude > 1f)
                    {
                        heading = Vector2.Lerp(heading, to.normalized, 0.06f).normalized;
                    }
                    else
                    {
                        break;
                    }
                }
                var radius = sprout.Radius * Mathf.Lerp(1f, tipShare, Mathf.Pow(Mathf.Clamp01(along / sprout.Length), 0.85f));
                var probe = position + heading * (step + radius + 0.2f);
                var emerging = sprout.Emerge && sprout.Depth == 0 && along < 2.6f;
                if (emerging ? !Emerging(probe, radius, sprout.Region) : !Open(probe, radius, sprout.Region))
                {
                    var turned = false;
                    var side = WorldNoise.Hash(seed, 3) < 0.5f ? 1f : -1f;
                    for (var k = 1; k <= 7 && !turned; k++)
                    {
                        for (var flip = 0; flip < 2 && !turned; flip++)
                        {
                            var trial = Rotate(heading, side * (flip == 0 ? 1f : -1f) * k * 0.28f);
                            var test = position + trial * (step + radius + 0.2f);
                            if (emerging ? Emerging(test, radius, sprout.Region) : Open(test, radius, sprout.Region))
                            {
                                heading = trial;
                                turned = true;
                            }
                        }
                    }
                    if (!turned)
                    {
                        blocked = true;
                        break;
                    }
                }
                position += heading * step;
                along += step;
                var t = Mathf.Clamp01(along / sprout.Length);
                if (archLeft <= 0f && kind != RootStrand.Twig)
                {
                    var occupant = Occupant(position + heading * 0.9f);
                    if (occupant > 0.02f)
                    {
                        archSpan = 1.8f + occupant * 2.4f;
                        archHeight = Mathf.Min(0.9f, Mathf.Max(occupant * 2f + radius * 0.6f + 0.06f, kind == RootStrand.Trunk ? _random.Range(0.3f, 0.55f) : _random.Range(0.1f, 0.22f)));
                        archLeft = archSpan;
                    }
                    else if (along >= nextArch)
                    {
                        archSpan = kind == RootStrand.Trunk ? _random.Range(2.2f, 3.6f) : _random.Range(1.2f, 2.2f);
                        archHeight = kind == RootStrand.Trunk ? _random.Range(0.35f, 0.9f) : _random.Range(0.1f, 0.3f);
                        archLeft = archSpan;
                        nextArch = along + archSpan + (kind == RootStrand.Trunk ? _random.Range(4f, 9f) : _random.Range(3f, 7f));
                    }
                }
                var y = -radius * 0.25f + (WorldNoise.Smooth(along * 0.6f, seed + 11) - 0.5f) * radius * 0.4f;
                if (archLeft > 0f)
                {
                    var u = 1f - archLeft / archSpan;
                    y += archHeight * Mathf.Sin(Mathf.PI * u);
                    archLeft -= step;
                }
                else
                {
                    var dive = WorldNoise.Smoothstep(0.72f, 0.88f, WorldNoise.Smooth(along * 0.2f, seed + 3));
                    y -= dive * radius * 1.45f;
                }
                if (sprout.Emerge && along < 2.4f)
                {
                    y = Mathf.Lerp(sprout.StartY, y, along / 2.4f);
                }
                Add(new Vector3(position.x, y, position.y), radius, kind == RootStrand.Twig ? 1.05f : 1.22f, Vector3.up, 0f, Crust(t, kind));
                if (along >= nextFork && sprout.Depth < 3 && radius > 0.035f && Nodes.Count < MaxNodes)
                {
                    nextFork = along + _random.Range(3f, 6f);
                    var childRadius = radius * _random.Range(0.75f, 0.8f);
                    var childKind = KindOf(childRadius);
                    var childLength = childKind == RootStrand.Trunk ? _random.Range(5f, 11f) : (childKind == RootStrand.Branch ? _random.Range(2.5f, 6f) : _random.Range(0.7f, 1.7f));
                    _sprouts.Enqueue(new RootSprout
                    {
                        Start = position,
                        StartY = y,
                        Heading = Rotate(heading, (_random.Value() < 0.5f ? -1f : 1f) * _random.Range(0.45f, 0.95f)),
                        Radius = childRadius,
                        Length = childLength,
                        Region = sprout.Region,
                        Depth = sprout.Depth + 1
                    });
                }
            }
            if (blocked)
            {
                Sink(first, 0.7f);
            }
            else
            {
                BoneTips(first, TipBone);
                var last = Nodes[Nodes.Count - 1];
                if (kind != RootStrand.Twig && last.Radius > 0.025f && sprout.Depth < 4)
                {
                    var fans = _random.Range(2, 4);
                    for (var f = 0; f < fans; f++)
                    {
                        _sprouts.Enqueue(new RootSprout
                        {
                            Start = position,
                            StartY = last.Position.y,
                            Heading = Rotate(heading, _random.Range(-0.7f, 0.7f)),
                            Radius = Mathf.Min(0.05f, last.Radius * 0.75f),
                            Length = _random.Range(0.5f, 1.4f),
                            Region = sprout.Region,
                            Depth = 4
                        });
                    }
                }
            }
            Commit(first, sprout.Region, kind);
        }

        private void Path(Vector2 from, Vector2 to, float radius, float lift, float wobble, int region, byte kind, bool tips, float archShare)
        {
            var first = Nodes.Count;
            var span = (to - from).magnitude;
            if (span < 0.3f)
            {
                return;
            }
            var along = (to - from) / span;
            var side = new Vector2(-along.y, along.x);
            var steps = Mathf.Max(4, Mathf.CeilToInt(span / 0.24f));
            var seed = ++_noise;
            var arches = archShare > 0f ? _random.Range(1, 3) : 0;
            var archAt0 = _random.Range(0.2f, 0.45f);
            var archAt1 = _random.Range(0.55f, 0.8f);
            var archH0 = lift * _random.Range(0.6f, 1f);
            var archH1 = lift * _random.Range(0.6f, 1f);
            for (var i = 0; i <= steps; i++)
            {
                var s = (float)i / steps;
                var p = Vector2.Lerp(from, to, s) + side * ((WorldNoise.Smooth(s * span * 0.45f, seed) - 0.5f) * 2f * wobble);
                var y = -radius * 0.25f;
                if (arches > 0)
                {
                    y += archH0 * Bump(s, archAt0, archShare);
                }
                if (arches > 1)
                {
                    y += archH1 * Bump(s, archAt1, archShare);
                }
                var ends = Mathf.Min(s, 1f - s) * span;
                if (!tips || s < 0.5f)
                {
                    y = Mathf.Lerp(-radius * 1.5f, y, Mathf.Clamp01(ends / 0.5f));
                }
                if (_site.Solid(p, radius) || FastClearance(p) < radius + LaneMargin)
                {
                    y = -radius * 1.6f;
                }
                var r = radius * Mathf.Lerp(1f, 0.55f, tips ? s : 0f);
                Add(new Vector3(p.x, y, p.y), r, 1.2f, Vector3.up, 0f, Crust(s, kind) * 0.8f);
            }
            if (tips)
            {
                BoneTips(first, TipBone);
            }
            Commit(first, region, kind);
        }

        private static float Bump(float s, float at, float share)
        {
            var u = (s - at) / Mathf.Max(0.05f, share) + 0.5f;
            return u <= 0f || u >= 1f ? 0f : Mathf.Sin(Mathf.PI * u);
        }

        private void Tangles()
        {
            for (var i = 0; i < Thickets.Count; i++)
            {
                var thicket = Thickets[i];
                var center = new Vector2(thicket.x, thicket.y);
                var radius = thicket.z;
                var region = (int)thicket.w;
                var strands = Mathf.RoundToInt(11f + radius * 4f);
                for (var k = 0; k < strands; k++)
                {
                    var angle = _random.Range(0f, Tau);
                    var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    var side = new Vector2(-along.y, along.x);
                    var offset = _random.Range(-0.78f, 0.78f) * radius;
                    var half = Mathf.Sqrt(Mathf.Max(0.25f, radius * radius - offset * offset)) + 0.5f;
                    var mid = center + side * offset;
                    var trunk = _random.Value() < 0.28f;
                    var rootRadius = trunk ? _random.Range(0.15f, 0.22f) : _random.Range(0.06f, 0.13f);
                    var lift = trunk ? _random.Range(0.45f, 0.85f) : _random.Range(0.2f, 0.55f);
                    Path(mid - along * half, mid + along * half, rootRadius, lift, 0.35f, region, KindOf(rootRadius), false, _random.Range(0.3f, 0.5f));
                }
                var hooks = _random.Range(3, 6);
                for (var k = 0; k < hooks; k++)
                {
                    var spot = center + _random.InsideUnitCircle() * (radius * 0.7f);
                    Hook(new Vector3(spot.x, 0f, spot.y), _random.Range(0.035f, 0.06f), _random.Range(0.45f, 0.9f), region);
                }
            }
        }

        private void Hook(Vector3 foot, float radius, float height, int region)
        {
            var first = Nodes.Count;
            var angle = _random.Range(0f, Tau);
            var lean = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            const int steps = 8;
            for (var i = 0; i <= steps; i++)
            {
                var s = (float)i / steps;
                var p = foot + Vector3.up * (height * Mathf.Sin(s * Mathf.PI * 0.5f) - radius) + lean * (height * 0.55f * s * s);
                Add(p, radius * Mathf.Lerp(1f, 0.35f, s), 1f, Vector3.up, 0f, 0.2f);
            }
            BoneTips(first, TipBone);
            Commit(first, region, RootStrand.Twig);
        }

        private void PlaceMounds()
        {
            for (var l = 0; l < Lanes.Count; l++)
            {
                var lane = Lanes[l];
                if (!lane.Main)
                {
                    continue;
                }
                var placed = 0;
                for (var d = lane.Length * 0.25f + _random.Range(0f, 4f); d < lane.Length * 0.8f && placed < MoundsPerRegion; d += 2f)
                {
                    var center = lane.At(d, out var along);
                    var radius = _random.Range(MoundMinRadius, MoundMaxRadius);
                    if (!InBand(center, lane.Region, radius + 2.5f) || MouthGap(center, lane.Region) < radius + MouthRing + 4f || NearSurvivor(center, radius + 5f))
                    {
                        continue;
                    }
                    if (NearMound(center, MoundSpacing) || _site.Kept(center, radius + 2f) || _site.Solid(center, radius + 0.5f))
                    {
                        continue;
                    }
                    var side = new Vector2(-along.y, along.x);
                    var pass = radius + RootLanes.MainHalfWidth + 1f;
                    var room = RootLanes.MainHalfWidth + 0.8f;
                    if (_site.Solid(center + side * pass, room) && _site.Solid(center - side * pass, room))
                    {
                        continue;
                    }
                    _site.Mounds.Add(new Vector3(center.x, center.y, radius));
                    Mounds.Add(new Vector4(center.x, center.y, radius, lane.Region));
                    placed++;
                    d += MoundSpacing;
                }
            }
        }

        private bool NearMound(Vector2 point, float distance)
        {
            for (var i = 0; i < Mounds.Count; i++)
            {
                if ((new Vector2(Mounds[i].x, Mounds[i].y) - point).sqrMagnitude < distance * distance)
                {
                    return true;
                }
            }
            return false;
        }

        private void Mound(Vector4 mound)
        {
            var center = new Vector2(mound.x, mound.y);
            var radius = mound.z;
            var region = (int)mound.w;
            var height = radius * _random.Range(1f, 1.2f);
            var layers = _random.Range(5, 7);
            for (var k = 0; k < layers; k++)
            {
                var u = (k + 0.4f) / layers;
                var ring = radius * Mathf.Sqrt(Mathf.Max(0.04f, 1f - u * u)) * 0.92f;
                var tube = Mathf.Lerp(0.34f, 0.17f, u) * _random.Range(0.9f, 1.1f);
                var turns = _random.Range(0.85f, 1.35f);
                var phase = _random.Range(0f, Tau);
                var seed = ++_noise;
                var steps = Mathf.Max(8, Mathf.CeilToInt(Tau * ring * turns / 0.24f));
                var first = Nodes.Count;
                for (var i = 0; i <= steps; i++)
                {
                    var s = (float)i / steps;
                    var angle = phase + Tau * turns * s;
                    var reach = ring * (0.88f + WorldNoise.Smooth(s * 6f, seed) * 0.24f);
                    var p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
                    var y = height * u + Mathf.Sin(angle * 3f + phase) * 0.1f - tube * 0.3f;
                    var ends = Mathf.Clamp01(Mathf.Min(s, 1f - s) * steps / 3f);
                    Add(new Vector3(p.x, Mathf.Lerp(y - tube, y, ends), p.y), tube * Mathf.Lerp(0.6f, 1f, ends), 1.12f, Vector3.up, 0f, 0.45f);
                }
                Commit(first, region, RootStrand.Wall);
            }
            var arches = _random.Range(7, 11);
            for (var k = 0; k < arches; k++)
            {
                var angle = _random.Range(0f, Tau);
                var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var across = new Vector2(-along.y, along.x);
                var offset = _random.Range(-0.6f, 0.6f) * radius;
                var cover = Mathf.Sqrt(Mathf.Max(0.05f, 1f - offset * offset / (radius * radius)));
                var half = radius * cover + _random.Range(0.4f, 0.9f);
                var peak = height * cover * _random.Range(0.9f, 1.08f);
                var tube = _random.Range(0.13f, 0.24f);
                var mid = center + across * offset;
                var steps = Mathf.Max(8, Mathf.CeilToInt(half * 2f / 0.24f));
                var first = Nodes.Count;
                for (var i = 0; i <= steps; i++)
                {
                    var s = (float)i / steps;
                    var x = s * 2f - 1f;
                    var p = mid + along * (x * half) + across * (Mathf.Sin(s * Mathf.PI * 2f + angle) * 0.12f);
                    var y = peak * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)) - tube * 0.5f;
                    Add(new Vector3(p.x, y, p.y), tube * Mathf.Lerp(1f, 0.7f, Mathf.Abs(x)), 1.15f, Vector3.up, 0f, 0.4f);
                }
                Commit(first, region, RootStrand.Wall);
            }
            var fingers = _random.Range(6, 10);
            for (var k = 0; k < fingers; k++)
            {
                var angle = Tau * (k + _random.Range(0f, 0.7f)) / fingers;
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var from = center + outward * (radius * 0.85f);
                var to = center + outward * (radius + _random.Range(1.2f, 2.6f)) + new Vector2(-outward.y, outward.x) * _random.Range(-0.8f, 0.8f);
                var tube = _random.Range(0.07f, 0.14f);
                Path(from, to, tube, _random.Range(0.2f, 0.45f), 0.25f, region, KindOf(tube), true, 0.5f);
            }
        }

        private void ChokeWalls()
        {
            for (var c = 0; c < Chokes.Count; c++)
            {
                var choke = Chokes[c];
                for (var side = 0; side < 2; side++)
                {
                    choke.ArmEnds(side, out var inner, out var outer);
                    WallArm(inner, outer, choke.Region);
                }
            }
        }

        private void WallArm(Vector2 inner, Vector2 outer, int region)
        {
            var arm = outer - inner;
            var length = arm.magnitude;
            var along = arm / length;
            var across = new Vector2(-along.y, along.x);
            var layers = _random.Range(5, 7);
            for (var k = 0; k < layers; k++)
            {
                var first = Nodes.Count;
                var height = 0.12f + k * 0.29f + _random.Range(-0.06f, 0.06f);
                var radius = Mathf.Lerp(0.3f, 0.2f, (float)k / layers) * _random.Range(0.9f, 1.1f);
                var phase = _random.Range(0f, Tau);
                var weave = _random.Range(0.12f, 0.24f);
                var steps = Mathf.CeilToInt(length * 1.25f / 0.26f);
                for (var i = 0; i <= steps; i++)
                {
                    var s = -0.06f + 1.22f * i / steps;
                    var p = inner + arm * s + across * (Mathf.Sin(s * Mathf.PI * 2.3f + phase) * weave);
                    var profile = WorldNoise.Smoothstep(-0.06f, 0.1f, s) * (1f - WorldNoise.Smoothstep(0.86f, 1.14f, s));
                    var y = Mathf.Lerp(-radius, height + Mathf.Sin(s * 7f + phase) * 0.1f, profile);
                    Add(new Vector3(p.x, y, p.y), radius, 1.18f, Vector3.up, 0f, 0.75f);
                }
                Commit(first, region, RootStrand.Wall);
            }
            for (var b = 0; b < 2; b++)
            {
                var foot = inner + along * (length * _random.Range(0.35f, 0.8f));
                var face = across * (b == 0 ? 1f : -1f);
                var top = 0.6f + _random.Range(0f, 0.3f);
                Path(foot, foot + face * _random.Range(1.6f, 2.6f) + along * _random.Range(-0.6f, 0.6f), _random.Range(0.15f, 0.2f), top, 0.15f, region, RootStrand.Trunk, true, 0.9f);
            }
        }

        private void Climbers()
        {
            for (var i = 0; i < _site.Climbs.Count; i++)
            {
                var spot = _site.Climbs[i];
                var foot = new Vector2(spot.Foot.x, spot.Foot.z);
                var region = WorldLayout.RegionAt(spot.Foot);
                if (region < 0 || FastClearance(foot) < 0.8f || _site.Kept(foot, 0.3f) || Pocketed(foot, 0.3f))
                {
                    continue;
                }
                switch (spot.Kind)
                {
                    case ClimbSpot.WallKind:
                        ClimbWall(spot, region);
                        break;
                    case ClimbSpot.PostKind:
                        ClimbPost(spot, region);
                        break;
                    default:
                        WrapBed(spot, region);
                        break;
                }
            }
        }

        private void ClimbWall(ClimbSpot spot, int region)
        {
            var facing = spot.Facing;
            facing.y = 0f;
            if (facing.sqrMagnitude < 1e-4f)
            {
                return;
            }
            facing.Normalize();
            var along = new Vector3(-facing.z, 0f, facing.x);
            var count = Mathf.Clamp(Mathf.RoundToInt(spot.Width / 0.9f), 3, 7);
            var top = Mathf.Min(spot.Height - 0.12f, Mathf.Clamp(spot.Height * _random.Range(0.6f, 0.92f), 1f, 4f));
            if (top < 0.5f)
            {
                return;
            }
            for (var k = 0; k < count; k++)
            {
                var first = Nodes.Count;
                var offset = ((k + 0.5f) / count - 0.5f) * spot.Width * 0.9f + _random.Range(-0.2f, 0.2f);
                var radius = _random.Range(0.05f, 0.1f);
                var height = top * _random.Range(0.65f, 1f);
                var phase = _random.Range(0f, Tau);
                var reach = _random.Range(1f, 1.8f);
                var start = spot.Foot + along * offset;
                for (var i = 0; i <= 5; i++)
                {
                    var s = i / 5f;
                    var p = start + facing * Mathf.Lerp(reach, radius * 0.65f, s);
                    p.y = Mathf.Lerp(-radius, 0.05f, s);
                    Add(p, radius * 1.15f, 1.3f, Vector3.up, 0f, 0.6f);
                }
                var steps = Mathf.CeilToInt(height / 0.2f);
                for (var i = 1; i <= steps; i++)
                {
                    var y = height * i / steps;
                    var weave = Mathf.Sin(y * 1.7f + phase) * 0.35f;
                    var p = start + along * weave + facing * (radius * 0.65f) + Vector3.up * y;
                    Add(p, radius * Mathf.Lerp(1f, 0.45f, (float)i / steps), 1.6f, facing, 0f, 0.5f);
                }
                BoneTips(first, TipBone);
                Commit(first, region, RootStrand.Climb);
            }
        }

        private void ClimbPost(ClimbSpot spot, int region)
        {
            var strands = spot.Width >= 0.12f ? 3 : 2;
            var height = Mathf.Min(spot.Height * 0.95f, 2.8f);
            if (height < 0.4f)
            {
                return;
            }
            for (var k = 0; k < strands; k++)
            {
                var first = Nodes.Count;
                var radius = _random.Range(0.04f, 0.075f);
                var angle0 = _random.Range(0f, Tau);
                var turns = _random.Range(1f, 2f) * height / 3f * (_random.Value() < 0.5f ? -1f : 1f);
                var ring = spot.Width + radius * 0.6f;
                var outward = new Vector3(Mathf.Cos(angle0), 0f, Mathf.Sin(angle0));
                var reach = _random.Range(1.1f, 1.9f);
                for (var i = 0; i <= 5; i++)
                {
                    var s = i / 5f;
                    var p = spot.Foot + outward * Mathf.Lerp(reach, ring, s);
                    p.y = Mathf.Lerp(-radius, 0.04f, s);
                    Add(p, radius * 1.2f, 1.25f, Vector3.up, 0f, 0.5f);
                }
                var steps = Mathf.CeilToInt(height / 0.16f);
                for (var i = 1; i <= steps; i++)
                {
                    var s = (float)i / steps;
                    var angle = angle0 + Tau * turns * s;
                    var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var p = spot.Foot + radial * ring + Vector3.up * (height * s);
                    Add(p, radius * Mathf.Lerp(1f, 0.4f, s), 1.5f, radial, 0f, 0.45f);
                }
                BoneTips(first, TipBone);
                Commit(first, region, RootStrand.Climb);
            }
        }

        private void WrapBed(ClimbSpot spot, int region)
        {
            var along = spot.Facing;
            along.y = 0f;
            if (along.sqrMagnitude < 1e-4f)
            {
                return;
            }
            along.Normalize();
            var across = new Vector3(-along.z, 0f, along.x);
            var count = _random.Range(3, 6);
            var height = spot.Height + 0.12f;
            for (var k = 0; k < count; k++)
            {
                var at = Mathf.Lerp(-spot.Width * 0.42f, spot.Width * 0.42f, (k + _random.Range(0.2f, 0.8f)) / count);
                Arch(spot.Foot + along * at, across, 1.35f, height, _random.Range(0.06f, 0.12f), region, RootStrand.Branch);
            }
            Arch(spot.Foot + across * _random.Range(-0.3f, 0.3f), along, spot.Width * 0.75f, height + 0.05f, _random.Range(0.08f, 0.12f), region, RootStrand.Branch);
        }

        private void Arch(Vector3 center, Vector3 direction, float half, float height, float radius, int region, byte kind)
        {
            var first = Nodes.Count;
            var phase = _random.Range(0f, Tau);
            var side = new Vector3(-direction.z, 0f, direction.x);
            const int steps = 18;
            for (var i = 0; i <= steps; i++)
            {
                var s = -1f + 2f * i / steps;
                var lift = 1f - s * s * s * s;
                var p = center + direction * (half * s) + side * (Mathf.Sin(s * 2.4f + phase) * 0.12f);
                p.y = Mathf.Lerp(-radius * 1.4f, height + radius * 0.4f, lift);
                Add(p, radius, 1.2f, Vector3.up, 0f, 0.55f);
            }
            Commit(first, region, kind);
        }

        private void Drapes()
        {
            for (var i = 0; i < _site.Bodies.Count; i++)
            {
                var body = _site.Bodies[i];
                var center = new Vector2(body.x, body.y);
                var region = WorldLayout.RegionAt(new Vector3(body.x, 0f, body.y));
                if (region < 0 || FastClearance(center) < body.z * 0.5f + 0.3f || _site.Kept(center, body.z * 0.3f) || Pocketed(center, 0.5f))
                {
                    continue;
                }
                Drape(center, body.z, _random.Range(3, 6), region, 0.22f);
            }
        }

        private void Drape(Vector2 center, float size, int count, int region, float lift)
        {
            for (var k = 0; k < count; k++)
            {
                var angle = _random.Range(0f, Tau);
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var shift = new Vector3(-direction.z, 0f, direction.x) * (_random.Range(-0.35f, 0.35f) * size);
                Arch(new Vector3(center.x, 0f, center.y) + shift, direction, size * 0.5f + 0.5f, _random.Range(0.08f, lift), _random.Range(0.05f, 0.09f), region, RootStrand.Branch);
            }
        }

        private void Dips()
        {
            for (var i = 0; i < Pools.Count; i++)
            {
                var pool = Pools[i];
                var center = new Vector2(pool.x, pool.y);
                var radius = pool.z;
                var count = _random.Range(3, 6);
                for (var k = 0; k < count; k++)
                {
                    var angle = _random.Range(0f, Tau);
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    var start = center + direction * (radius + _random.Range(1.6f, 3f));
                    if (!Open(start, 0.12f, (int)pool.w))
                    {
                        continue;
                    }
                    var first = Nodes.Count;
                    var rootRadius = _random.Range(0.07f, 0.14f);
                    var end = center + direction * (radius * _random.Range(0.3f, 0.6f));
                    var span = (end - start).magnitude;
                    var steps = Mathf.CeilToInt(span / 0.24f);
                    var seed = ++_noise;
                    for (var s = 0; s <= steps; s++)
                    {
                        var u = (float)s / steps;
                        var p = Vector2.Lerp(start, end, u) + new Vector2(-direction.y, direction.x) * ((WorldNoise.Smooth(u * span * 0.5f, seed) - 0.5f) * 0.5f);
                        var inside = radius - (p - center).magnitude;
                        var y = -rootRadius * 0.2f + Mathf.Sin(Mathf.Clamp01(u * 1.4f) * Mathf.PI) * 0.18f;
                        if (inside > 0f)
                        {
                            y = Mathf.Lerp(y, -rootRadius * 1.8f, Mathf.Clamp01(inside / 0.9f));
                        }
                        if (u < 0.1f)
                        {
                            y = Mathf.Lerp(-rootRadius * 1.5f, y, u / 0.1f);
                        }
                        Add(new Vector3(p.x, y, p.y), rootRadius * Mathf.Lerp(1f, 0.6f, u), 1.2f, Vector3.up, 0f, 0.4f);
                    }
                    Commit(first, (int)pool.w, KindOf(rootRadius));
                }
            }
        }

        private void PlaceSnags(int region)
        {
            for (var i = 0; i < Thickets.Count; i++)
            {
                var thicket = Thickets[i];
                if ((int)thicket.w != region)
                {
                    continue;
                }
                var center = new Vector2(thicket.x, thicket.y);
                var spot = center + _random.InsideUnitCircle() * (thicket.z * 0.4f);
                if (FastClearance(spot) < SnagClearance)
                {
                    spot = center;
                }
                if (FastClearance(spot) >= SnagClearance && !_site.Solid(spot, 0.6f) && MouthGap(spot, region) >= SnagMouthGap)
                {
                    Snag(spot, region);
                }
            }
            var extra = 2 + region % 2;
            for (var attempt = 0; attempt < 80 && extra > 0; attempt++)
            {
                var spot = RandomIn(region, 2f);
                if (FastClearance(spot) < SnagClearance + 0.5f || !Open(spot, 1.1f, region) || NearSnag(spot, 7f) || NearSurvivor(spot, 3.5f) || MouthGap(spot, region) < SnagMouthGap + 2f)
                {
                    continue;
                }
                Snag(spot, region);
                extra--;
            }
        }

        private bool NearSnag(Vector2 point, float distance)
        {
            for (var i = 0; i < Snags.Count; i++)
            {
                if ((new Vector2(Snags[i].x, Snags[i].y) - point).sqrMagnitude < distance * distance)
                {
                    return true;
                }
            }
            return false;
        }

        private void Snag(Vector2 at, int region)
        {
            var height = _random.Range(2.4f, 4.2f);
            var radius = _random.Range(0.2f, 0.3f);
            var lean = _random.InsideUnitCircle() * 0.45f;
            var steps = Mathf.CeilToInt(height / 0.2f);
            var first = Nodes.Count;
            for (var i = 0; i <= steps; i++)
            {
                var s = (float)i / steps;
                var wobble = new Vector2(WorldNoise.Smooth(s * 3.1f, _noise + 3), WorldNoise.Smooth(s * 2.7f, _noise + 7)) * 0.12f;
                var p = new Vector3(at.x + lean.x * s * s + wobble.x, Mathf.Lerp(-0.3f, height, s), at.y + lean.y * s * s + wobble.y);
                var flare = s < 0.12f ? Mathf.Lerp(1.45f, 1f, s / 0.12f) : 1f;
                Add(p, radius * flare * Mathf.Lerp(1f, 0.38f, s), 1.12f, Vector3.forward, 0f, Mathf.Lerp(0.35f, 0.85f, s));
            }
            Commit(first, region, RootStrand.Wall);
            _noise++;
            var trunk = Strands[Strands.Count - 1];
            var branches = _random.Range(2, 5);
            for (var b = 0; b < branches; b++)
            {
                var s = _random.Range(0.45f, 0.88f);
                var node = Nodes[trunk.First + Mathf.Clamp(Mathf.RoundToInt(s * (trunk.Count - 1)), 0, trunk.Count - 1)];
                var heading = _random.OnUnitCircle();
                var direction = new Vector3(heading.x, _random.Range(0.45f, 1.1f), heading.y).normalized;
                var length = _random.Range(0.7f, 1.7f);
                var start = Nodes.Count;
                for (var k = 0; k <= 5; k++)
                {
                    var t = k / 5f;
                    var p = node.Position + direction * (length * t) + Vector3.down * (0.12f * t * t);
                    Add(p, node.Radius * Mathf.Lerp(0.5f, 0.24f, t), 1f, Vector3.up, 0f, 0.8f);
                }
                Commit(start, region, RootStrand.Wall);
            }
            var feet = _random.Range(3, 5);
            var spin = _random.Range(0f, Tau);
            for (var f = 0; f < feet; f++)
            {
                var angle = spin + Tau * f / feet + _random.Range(-0.3f, 0.3f);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var reach = _random.Range(1.1f, 1.9f);
                var start = Nodes.Count;
                for (var k = 0; k <= 6; k++)
                {
                    var t = k / 6f;
                    var p = new Vector3(at.x, 0f, at.y) + outward * Mathf.Lerp(radius * 0.6f, reach, t);
                    p.y = Mathf.Lerp(0.42f, -0.1f, t) + Mathf.Sin(t * Mathf.PI) * 0.08f;
                    Add(p, Mathf.Lerp(radius * 0.7f, 0.06f, t), 1.5f, Vector3.up, 0f, 0.5f);
                }
                Commit(start, region, RootStrand.Wall);
            }
            ClimbPost(ClimbSpot.Post(0, new Vector3(at.x, 0f, at.y), radius * 1.1f, height * 0.75f), region);
            Snags.Add(new Vector4(at.x, at.y, radius * 1.3f, height));
        }

        private void Drips()
        {
            var strands = Strands.Count;
            for (var k = 0; k < strands; k++)
            {
                var strand = Strands[k];
                if (strand.Kind != RootStrand.Trunk && strand.Kind != RootStrand.Branch && strand.Kind != RootStrand.Wall)
                {
                    continue;
                }
                var last = -10;
                for (var i = strand.First + 1; i < strand.First + strand.Count - 1; i++)
                {
                    var node = Nodes[i];
                    if (i - last < 6 || node.Position.y - node.Radius < 0.22f || node.Position.y < Nodes[i - 1].Position.y || node.Position.y < Nodes[i + 1].Position.y)
                    {
                        continue;
                    }
                    if (_random.Value() > 0.7f || Nodes.Count > MaxNodes - 8)
                    {
                        continue;
                    }
                    last = i;
                    var count = _random.Range(1, 3);
                    for (var d = 0; d < count; d++)
                    {
                        var length = _random.Range(0.05f, 0.15f) + node.Radius * 0.3f;
                        var offset = _random.InsideUnitCircle() * (node.Radius * 0.4f);
                        var top = node.Position + new Vector3(offset.x, -node.Radius * 0.82f, offset.y);
                        var thick = Mathf.Min(0.035f, node.Radius * 0.22f);
                        var first = Nodes.Count;
                        for (var j = 0; j <= 3; j++)
                        {
                            var t = j / 3f;
                            Add(top + Vector3.down * (length * t), Mathf.Lerp(thick, 0.008f, t * t) * (j == 3 ? 1.4f : 1f), 1f, Vector3.forward, 0f, 0f);
                        }
                        Commit(first, strand.Region, RootStrand.Twig);
                    }
                }
            }
        }

        private void PlaceDebris()
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var wanted = (7 + region) * Area;
                var placed = 0;
                for (var attempt = 0; attempt < 120 * Area && placed < wanted; attempt++)
                {
                    var spot = RandomIn(region, 1.5f);
                    if (FastClearance(spot) < 1.4f || !Open(spot, 0.9f, region) || NearPatch(spot, 0.8f, 0.2f) || NearDebris(spot, 3.5f) || NearSurvivor(spot, 3f))
                    {
                        continue;
                    }
                    var kind = placed % DebrisKinds;
                    var yaw = _random.Range(0f, Tau);
                    Debris.Add(new Vector4(spot.x, spot.y, yaw, kind));
                    if (kind == DebrisRibs || kind == DebrisHelm)
                    {
                        Drape(spot, kind == DebrisRibs ? 1.3f : 0.7f, _random.Range(2, 4), region, kind == DebrisRibs ? 0.45f : 0.3f);
                    }
                    placed++;
                }
            }
        }

        private bool NearDebris(Vector2 point, float distance)
        {
            for (var i = 0; i < Debris.Count; i++)
            {
                if ((new Vector2(Debris[i].x, Debris[i].y) - point).sqrMagnitude < distance * distance)
                {
                    return true;
                }
            }
            return false;
        }

        private void Fill(int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var mouthXz = new Vector2(mouth.x, mouth.z);
            var minZ = WorldLayout.RegionMinZ(region);
            var eligible = new List<int>(512);
            for (var pz = 0; pz < PatchRows; pz++)
            {
                for (var px = 0; px < PatchColumns; px++)
                {
                    var min = new Vector2(-WorldLayout.HalfWidth + px * Patch, minZ + pz * Patch);
                    var max = new Vector2(Mathf.Min(WorldLayout.HalfWidth, min.x + Patch), min.y + Patch);
                    var centerPatch = (min + max) * 0.5f;
                    var target = Mathf.Lerp(FillNear, FillFar, Mathf.Clamp01(((centerPatch - mouthXz).magnitude - 4f) / 30f));
                    Eligible(min, max, region, eligible);
                    if (eligible.Count < 40)
                    {
                        continue;
                    }
                    var tries = 0;
                    while (tries < 26 && Cover(eligible) < target && Nodes.Count < MaxNodes)
                    {
                        tries++;
                        var spot = new Vector2(_random.Range(min.x, max.x), _random.Range(min.y, max.y));
                        if (!Open(spot, 0.14f, region))
                        {
                            continue;
                        }
                        var angle = _random.Range(0f, Tau);
                        _sprouts.Enqueue(new RootSprout
                        {
                            Start = spot,
                            StartY = -0.2f,
                            Heading = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
                            Radius = _random.Value() < 0.25f ? _random.Range(0.13f, 0.17f) : _random.Range(0.06f, 0.11f),
                            Length = _random.Range(3f, 7.5f),
                            Region = region,
                            Depth = 2,
                            Emerge = true
                        });
                        Drain();
                    }
                }
            }
        }

        private void Eligible(Vector2 min, Vector2 max, int region, List<int> cells)
        {
            cells.Clear();
            var c0 = Mathf.Max(0, Mathf.FloorToInt((min.x - _minX) / OccupyCell));
            var c1 = Mathf.Min(_occupyColumns - 1, Mathf.FloorToInt((max.x - _minX) / OccupyCell) - 1);
            var r0 = Mathf.Max(0, Mathf.FloorToInt((min.y - _minZ) / OccupyCell));
            var r1 = Mathf.Min(_occupyRows - 1, Mathf.FloorToInt((max.y - _minZ) / OccupyCell) - 1);
            for (var row = r0; row <= r1; row += 2)
            {
                for (var column = c0; column <= c1; column += 2)
                {
                    var p = new Vector2(_minX + (column + 0.5f) * OccupyCell, _minZ + (row + 0.5f) * OccupyCell);
                    if (Clear(p, 0f, region))
                    {
                        cells.Add(row * _occupyColumns + column);
                    }
                }
            }
        }

        private float Cover(List<int> cells)
        {
            var covered = 0;
            for (var i = 0; i < cells.Count; i++)
            {
                if (_occupied[cells[i]] > 0)
                {
                    covered++;
                }
            }
            return cells.Count > 0 ? (float)covered / cells.Count : 1f;
        }

        public float RegionCover(int region)
        {
            var cells = new List<int>(4096);
            Eligible(new Vector2(-WorldLayout.HalfWidth, WorldLayout.RegionMinZ(region)), new Vector2(WorldLayout.HalfWidth, WorldLayout.RegionMaxZ(region)), region, cells);
            return Cover(cells);
        }

        private void PaintFooting()
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                Footing.Fill(WorldLayout.RegionMinZ(region), WorldLayout.RegionMaxZ(region), FootingMath.Mat);
            }
            for (var i = 0; i < Thickets.Count; i++)
            {
                Footing.Disc(new Vector2(Thickets[i].x, Thickets[i].y), Thickets[i].z, FootingMath.Thicket, false);
            }
            for (var i = 0; i < Pools.Count; i++)
            {
                Footing.Disc(new Vector2(Pools[i].x, Pools[i].y), Pools[i].z, FootingMath.Tar, false);
            }
            Footing.Lock(new Vector2(WorldLayout.Camp.x, WorldLayout.Camp.z), WorldLayout.CampRadius + 0.5f);
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var mouth = WorldLayout.MouthPosition(region);
                Footing.Lock(new Vector2(mouth.x, mouth.z), WorldLayout.MouthRadius(region) + MouthRing);
            }
            for (var i = 0; i < _pockets.Count; i++)
            {
                Footing.Lock(new Vector2(_pockets[i].x, _pockets[i].y), _pockets[i].z);
            }
            for (var l = 0; l < Lanes.Count; l++)
            {
                var lane = Lanes[l];
                for (var d = 0f; d <= lane.Length; d += FootingGrid.CellSize)
                {
                    Footing.Lock(lane.At(d, out _), lane.HalfWidth);
                }
            }
        }
    }
}
