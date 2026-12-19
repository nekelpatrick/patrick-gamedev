using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public static class RootMesher
    {
        public const int Columns = (int)(2 * WorldLayout.Scale);
        public const int RowsPerRegion = (int)(2 * WorldLayout.Scale);
        public const int ChunkCount = WorldLayout.RegionCount * RowsPerRegion * Columns;
        private const float Tau = Mathf.PI * 2f;

        public const float HeapSpacing = 2.4f;
        public const int MaxHeaps = 420;
        public const float HeapLaneGap = 0.7f;
        public const float RibSpacing = 4.5f;
        public const float RibPeakMin = 2f;
        public const float RibLaneGap = 0.25f;
        public const float LandmarkPeakMin = 8f;
        public const float LandmarkPeakMax = 14f;
        public const float LandmarkLaneGap = 1.5f;

        private static readonly Color32 BonePaint = new Color32(0, 40, 255, RootMeshWriter.InertRigid);
        private static readonly Color32 IronPaint = new Color32(0, 200, 0, RootMeshWriter.InertRigid);
        private static readonly Color32 StonePaint = new Color32(0, 185, 0, RootMeshWriter.InertRigid);
        private static readonly Color32 BloodPaint = new Color32(255, 0, 0, RootMeshWriter.InertRigid);

        public static int ChunkOf(Vector3 position)
        {
            var region = Mathf.Clamp(WorldLayout.RegionAt(position), 0, WorldLayout.RegionCount - 1);
            var row = Mathf.Clamp(Mathf.FloorToInt((position.z - WorldLayout.RegionMinZ(region)) / WorldLayout.RegionDepth * RowsPerRegion), 0, RowsPerRegion - 1);
            var column = Mathf.Clamp(Mathf.FloorToInt((position.x + WorldLayout.HalfWidth) / WorldLayout.Width * Columns), 0, Columns - 1);
            return (region * RowsPerRegion + row) * Columns + column;
        }

        public static RootMeshWriter[] Write(RootNetwork network, int seed)
        {
            var writers = new RootMeshWriter[ChunkCount];
            for (var i = 0; i < writers.Length; i++)
            {
                writers[i] = new RootMeshWriter();
            }
            var nodes = network.Nodes;
            var scratch = new List<RootNode>(32);
            for (var s = 0; s < network.Strands.Count; s++)
            {
                var strand = network.Strands[s];
                var writer = writers[ChunkOf(nodes[strand.First].Position)];
                switch (SnagPart(network, strand))
                {
                    case SnagTrunk:
                        Post(writer, scratch, nodes, strand, seed + s * 7);
                        break;
                    case SnagBranch:
                        break;
                    default:
                        writer.Strand(nodes, strand, s * 0.7f);
                        break;
                }
            }
            for (var i = 0; i < network.Pools.Count; i++)
            {
                var pool = network.Pools[i];
                writers[ChunkOf(new Vector3(pool.x, 0f, pool.y))].Pool(new Vector2(pool.x, pool.y), pool.z, seed + i * 13);
            }
            for (var i = 0; i < network.Debris.Count; i++)
            {
                var item = network.Debris[i];
                var writer = writers[ChunkOf(new Vector3(item.x, 0f, item.y))];
                Stones(writer, new Vector3(item.x, 0f, item.y), seed + i * 53);
                Debris(writer, scratch, new Vector3(item.x, 0f, item.y), item.z, (int)item.w, seed + i * 29);
            }
            for (var i = 0; i < network.Pools.Count; i++)
            {
                var pool = network.Pools[i];
                var writer = writers[ChunkOf(new Vector3(pool.x, 0f, pool.y))];
                Floaters(writer, scratch, new Vector2(pool.x, pool.y), pool.z, seed + i * 41);
            }
            var heaps = HeapSpots(network, seed);
            for (var i = 0; i < heaps.Count; i++)
            {
                var heap = heaps[i];
                Heap(writers[ChunkOf(new Vector3(heap.x, 0f, heap.y))], scratch, heap, seed + i * 61);
            }
            Ribs(network, writers, scratch, seed);
            Landmarks(network, writers, scratch, seed);
            return writers;
        }

        public const int NotSnag = 0;
        public const int SnagTrunk = 1;
        public const int SnagBranch = 2;

        public static int SnagPart(RootNetwork network, RootStrand strand)
        {
            if (strand.Kind != RootStrand.Wall || strand.Count < 2)
            {
                return NotSnag;
            }
            var first = network.Nodes[strand.First].Position;
            for (var i = 0; i < network.Snags.Count; i++)
            {
                var snag = network.Snags[i];
                var dx = first.x - snag.x;
                var dz = first.z - snag.y;
                var flat = dx * dx + dz * dz;
                if (first.y < -0.25f && flat < 0.04f)
                {
                    return SnagTrunk;
                }
                if (first.y > 0.8f && flat < 0.49f && first.y < snag.w + 0.5f)
                {
                    return SnagBranch;
                }
            }
            return NotSnag;
        }

        private static void Post(RootMeshWriter writer, List<RootNode> scratch, List<RootNode> nodes, RootStrand trunk, int seed)
        {
            scratch.Clear();
            var baseRadius = nodes[trunk.First].Radius / 1.45f;
            var keep = Mathf.Max(2, Mathf.RoundToInt(trunk.Count * 0.78f));
            for (var i = 0; i < keep; i++)
            {
                var node = nodes[trunk.First + i];
                var s = (float)i / Mathf.Max(1, keep - 1);
                scratch.Add(new RootNode(node.Position, baseRadius * Mathf.Lerp(0.95f, 0.82f, s), Vector3.forward, 1.05f, 0f, 0f));
            }
            writer.Tube(scratch, new RootStrand(0, scratch.Count, 0, RootStrand.Wall), seed * 0.13f, true, IronPaint);
            var top = scratch[scratch.Count - 1].Position;
            var fingers = 3 + (int)(WorldNoise.Hash(seed, 3) * 3f);
            var spin = WorldNoise.Hash(seed, 5) * Tau;
            for (var f = 0; f < fingers; f++)
            {
                var angle = spin + Tau * f / fingers + (WorldNoise.Hash(f, seed + 7) - 0.5f) * 0.8f;
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var reach = Mathf.Lerp(0.9f, 1.6f, WorldNoise.Hash(f, seed + 9));
                var droop = Mathf.Lerp(0.6f, 1.3f, WorldNoise.Hash(f, seed + 11));
                var radius = baseRadius * Mathf.Lerp(0.45f, 0.65f, WorldNoise.Hash(f, seed + 13));
                scratch.Clear();
                for (var k = 0; k <= 9; k++)
                {
                    var t = k / 9f;
                    var lift = Mathf.Sin(t * Mathf.PI * 0.6f) * 0.45f - t * t * droop;
                    var curl = outward * (reach * Mathf.Sin(t * Mathf.PI * 0.5f)) + Vector3.Cross(Vector3.up, outward) * (Mathf.Sin(t * 2.6f + f) * 0.12f);
                    var p = top + curl + Vector3.up * (lift - 0.15f);
                    var bone = t > 0.78f ? (t - 0.78f) / 0.22f : 0f;
                    scratch.Add(new RootNode(p, radius * Mathf.Lerp(1f, 0.18f, t), Vector3.up, 1.1f, bone, 0.25f));
                }
                writer.Strand(scratch, new RootStrand(0, scratch.Count, 0, RootStrand.Branch), seed * 0.31f + f);
            }
        }

        public static List<Vector2> HeapSpots(RootNetwork network, int seed)
        {
            var heaps = new List<Vector2>(MaxHeaps);
            var nodes = network.Nodes;
            for (var s = 0; s < network.Strands.Count && heaps.Count < MaxHeaps; s++)
            {
                var strand = network.Strands[s];
                if (strand.Kind != RootStrand.Climb || strand.Count < 7)
                {
                    continue;
                }
                var foot = nodes[strand.First + 5].Position;
                var open = nodes[strand.First].Position;
                var outward = new Vector2(open.x - foot.x, open.z - foot.z);
                outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : Vector2.up;
                TryHeap(network, heaps, new Vector2(foot.x, foot.z) + outward * 0.35f);
            }
            for (var i = 0; i < network.Debris.Count && heaps.Count < MaxHeaps; i++)
            {
                var item = network.Debris[i];
                var angle = item.z + Mathf.PI * 0.5f + (WorldNoise.Hash(i, seed + 17) - 0.5f);
                TryHeap(network, heaps, new Vector2(item.x + Mathf.Cos(angle) * 0.75f, item.y + Mathf.Sin(angle) * 0.75f));
            }
            for (var region = 0; region < WorldLayout.RegionCount && heaps.Count < MaxHeaps; region++)
            {
                var mouth = WorldLayout.MouthPosition(region);
                var ring = WorldLayout.MouthRadius(region) + 1.2f;
                for (var k = 0; k < 7; k++)
                {
                    var angle = Tau * k / 7f + WorldNoise.Hash(k, seed + region * 31) * 0.6f;
                    TryHeap(network, heaps, new Vector2(mouth.x + Mathf.Cos(angle) * ring, mouth.z + Mathf.Sin(angle) * ring));
                }
            }
            return heaps;
        }

        private static void TryHeap(RootNetwork network, List<Vector2> heaps, Vector2 at)
        {
            if (heaps.Count >= MaxHeaps || network.LaneClearance(at) < HeapLaneGap || WorldLayout.InCamp(new Vector3(at.x, 0f, at.y)))
            {
                return;
            }
            for (var i = 0; i < heaps.Count; i++)
            {
                if ((heaps[i] - at).sqrMagnitude < HeapSpacing * HeapSpacing)
                {
                    return;
                }
            }
            heaps.Add(at);
        }

        private static void Heap(RootMeshWriter writer, List<RootNode> scratch, Vector2 at, int seed)
        {
            var count = 3 + (int)(WorldNoise.Hash(seed, 1) * 3f);
            var spin = WorldNoise.Hash(seed, 2) * Tau;
            var top = 0f;
            var center = new Vector3(at.x, 0f, at.y);
            for (var i = 0; i < count; i++)
            {
                var angle = spin + Tau * i / count + (WorldNoise.Hash(i, seed + 3) - 0.5f) * 0.9f;
                var reach = i == 0 ? 0f : Mathf.Lerp(0.25f, 0.6f, WorldNoise.Hash(i, seed + 4));
                var size = i == 0 ? Mathf.Lerp(0.38f, 0.5f, WorldNoise.Hash(seed, 6)) : Mathf.Lerp(0.18f, 0.34f, WorldNoise.Hash(i, seed + 5));
                var radii = new Vector3(size, size * Mathf.Lerp(0.75f, 1.05f, WorldNoise.Hash(i, seed + 8)), size * Mathf.Lerp(0.85f, 1.1f, WorldNoise.Hash(i, seed + 9)));
                var spot = center + new Vector3(Mathf.Cos(angle) * reach, radii.y * 0.45f, Mathf.Sin(angle) * reach);
                var tilt = Quaternion.Euler((WorldNoise.Hash(i, seed + 10) - 0.5f) * 30f, angle * Mathf.Rad2Deg, (WorldNoise.Hash(i, seed + 11) - 0.5f) * 30f);
                writer.Sac(spot, radii, tilt, 0.85f, seed + i);
                top = Mathf.Max(top, spot.y + radii.y);
            }
            var binds = 2 + (int)(WorldNoise.Hash(seed, 12) * 2f);
            for (var b = 0; b < binds; b++)
            {
                var angle = spin + Tau * b / binds + 0.4f;
                var across = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var side = new Vector3(-across.z, 0f, across.x);
                var half = Mathf.Lerp(0.7f, 1.05f, WorldNoise.Hash(b, seed + 13));
                var radius = Mathf.Lerp(0.035f, 0.06f, WorldNoise.Hash(b, seed + 14));
                scratch.Clear();
                for (var k = 0; k <= 12; k++)
                {
                    var s = -1f + 2f * k / 12f;
                    var lift = 1f - s * s;
                    var p = center + across * (half * s) + side * (Mathf.Sin(s * 2.2f + b) * 0.1f);
                    p.y = Mathf.Lerp(-radius, top * 0.92f + radius, lift);
                    scratch.Add(new RootNode(p, radius, Vector3.up, 1.15f, 0f, 0.4f));
                }
                writer.Tube(scratch, new RootStrand(0, scratch.Count, 0, RootStrand.Branch), seed * 0.17f + b, true, new Color32(60, 110, 0, RootMeshWriter.WallRigid), b % 2 == 0 ? RootMeshWriter.RibbedBand : RootMeshWriter.SmoothBand);
            }
        }

        private static void Stones(RootMeshWriter writer, Vector3 center, int seed)
        {
            writer.Ellipsoid(center + Vector3.up * 0.004f, new Vector3(0.62f, 0.008f, 0.48f), Quaternion.Euler(0f, WorldNoise.Hash(seed, 1) * 360f, 0f), BloodPaint, 0f);
            var count = 4 + (int)(WorldNoise.Hash(seed, 2) * 4f);
            for (var i = 0; i < count; i++)
            {
                var angle = WorldNoise.Hash(i, seed + 3) * Tau;
                var reach = Mathf.Lerp(0.3f, 1.1f, WorldNoise.Hash(i, seed + 4));
                var size = Mathf.Lerp(0.1f, 0.2f, WorldNoise.Hash(i, seed + 5));
                var spot = center + new Vector3(Mathf.Cos(angle) * reach, 0f, Mathf.Sin(angle) * reach);
                var radii = new Vector3(size, size * 0.35f, size * Mathf.Lerp(0.7f, 1.1f, WorldNoise.Hash(i, seed + 6)));
                writer.Ellipsoid(spot, radii, Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f), StonePaint, radii.y * 0.4f);
            }
        }

        private static void Ribs(RootNetwork network, RootMeshWriter[] writers, List<RootNode> scratch, int seed)
        {
            for (var l = 0; l < network.Lanes.Count; l++)
            {
                var lane = network.Lanes[l];
                var count = Mathf.FloorToInt(lane.Length / RibSpacing);
                for (var k = 1; k < count; k++)
                {
                    var hash = WorldNoise.Hash(k, seed + l * 97);
                    if (hash < 0.35f)
                    {
                        continue;
                    }
                    var at = lane.At(k * RibSpacing + (hash - 0.5f) * 1.5f, out var direction);
                    var normal = new Vector2(-direction.y, direction.x) * (WorldNoise.Hash(k, seed + l * 97 + 1) < 0.5f ? -1f : 1f);
                    Rib(network, writers, scratch, lane, at, direction, normal, seed + l * 131 + k);
                }
            }
        }

        private static void Rib(RootNetwork network, RootMeshWriter[] writers, List<RootNode> scratch, RootLane lane, Vector2 at, Vector2 along, Vector2 normal, int seed)
        {
            var edge = at + normal * lane.HalfWidth;
            var footA = edge + normal * Mathf.Lerp(1.1f, 1.8f, WorldNoise.Hash(seed, 1)) - along * Mathf.Lerp(0.6f, 1.3f, WorldNoise.Hash(seed, 2));
            var footB = edge + normal * Mathf.Lerp(0.6f, 1.1f, WorldNoise.Hash(seed, 3)) + along * Mathf.Lerp(1.1f, 2.2f, WorldNoise.Hash(seed, 4));
            if (network.LaneClearance(footA) < RibLaneGap || network.LaneClearance(footB) < RibLaneGap)
            {
                return;
            }
            var peak = Mathf.Lerp(RibPeakMin, RibPeakMin + 0.8f, WorldNoise.Hash(seed, 5));
            var lean = edge - normal * 1.3f;
            var radius = Mathf.Lerp(0.09f, 0.16f, WorldNoise.Hash(seed, 6));
            scratch.Clear();
            const int steps = 16;
            for (var i = 0; i <= steps; i++)
            {
                var t = (float)i / steps;
                var flat = Bezier(footA, lean, footB, t);
                var y = Mathf.Lerp(-radius * 1.2f, peak, Mathf.Sin(t * Mathf.PI)) - radius * 0.5f * t;
                var bone = t > 0.9f ? (t - 0.9f) / 0.1f * 0.6f : 0f;
                scratch.Add(new RootNode(new Vector3(flat.x, y, flat.y), radius * Mathf.Lerp(1.1f, 0.55f, t), Vector3.up, 1.1f, bone, 0.35f));
            }
            writers[ChunkOf(new Vector3(footA.x, 0f, footA.y))].Tube(scratch, new RootStrand(0, scratch.Count, 0, RootStrand.Wall), seed * 0.11f, true, new Color32(120, 90, 0, RootMeshWriter.WallRigid), RootMeshWriter.RibbedBand);
        }

        private static void Landmarks(RootNetwork network, RootMeshWriter[] writers, List<RootNode> scratch, int seed)
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var mouth = WorldLayout.MouthPosition(region);
                var reach = WorldLayout.MouthRadius(region) + 2.5f;
                var center = new Vector2(mouth.x, mouth.z + reach);
                var half = Mathf.Lerp(7f, 9f, WorldNoise.Hash(region, seed + 3));
                var footA = new Vector2(center.x - half, center.y + 1.5f);
                var footB = new Vector2(center.x + half, center.y - 1f);
                for (var pass = 0; pass < 6 && (network.LaneClearance(footA) < LandmarkLaneGap || network.LaneClearance(footB) < LandmarkLaneGap); pass++)
                {
                    footA.x -= 1.5f;
                    footB.x += 1.5f;
                }
                var peak = LandmarkPeak(region, seed);
                var crown = (footA + footB) * 0.5f + new Vector2(0f, 2.5f);
                var radius = Mathf.Lerp(0.68f, 0.8f, WorldNoise.Hash(region, seed + 7));
                scratch.Clear();
                const int steps = 34;
                for (var i = 0; i <= steps; i++)
                {
                    var t = (float)i / steps;
                    var flat = Bezier(footA, crown, footB, t);
                    var rise = Mathf.Sin(t * Mathf.PI);
                    var y = Mathf.Lerp(-radius * 1.3f, peak, Mathf.Pow(Mathf.Max(0f, rise), 0.8f));
                    var r = radius * Mathf.Lerp(1.25f, 0.9f, rise);
                    scratch.Add(new RootNode(new Vector3(flat.x, y, flat.y), r, Vector3.up, 1.15f, 0f, 0.6f));
                }
                writers[ChunkOf(new Vector3(center.x, 0f, center.y))].Tube(scratch, new RootStrand(0, scratch.Count, 0, RootStrand.Trunk), region * 1.7f, true, new Color32(255, 150, 0, RootMeshWriter.WallRigid), RootMeshWriter.RibbedBand);
            }
        }

        public static float LandmarkPeak(int region, int seed)
        {
            return Mathf.Lerp(9f, 11f, WorldNoise.Hash(region, seed + 5));
        }

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            var u = 1f - t;
            return a * (u * u) + b * (2f * u * t) + c * (t * t);
        }

        private static void Debris(RootMeshWriter writer, List<RootNode> scratch, Vector3 center, float yaw, int kind, int seed)
        {
            var rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            var along = rotation * Vector3.forward;
            var side = rotation * Vector3.right;
            switch (kind)
            {
                case RootNetwork.DebrisRibs:
                    Ribcage(writer, scratch, center, along, side, seed);
                    writer.Ellipsoid(center + along * 0.78f + Vector3.up * 0.06f, new Vector3(0.12f, 0.1f, 0.15f), rotation * Quaternion.Euler(-25f, 0f, 14f), BonePaint, 0.05f);
                    break;
                case RootNetwork.DebrisSkull:
                    writer.Ellipsoid(center + Vector3.up * 0.05f, new Vector3(0.13f, 0.11f, 0.16f), rotation * Quaternion.Euler(-30f, 0f, 20f), BonePaint, 0.06f);
                    Bone(writer, scratch, center + side * 0.35f - along * 0.2f, Quaternion.AngleAxis(40f, Vector3.up) * along, 0.5f);
                    break;
                case RootNetwork.DebrisBones:
                    Bone(writer, scratch, center, along, 0.6f);
                    Bone(writer, scratch, center + side * 0.15f, Quaternion.AngleAxis(55f, Vector3.up) * along, 0.48f);
                    Bone(writer, scratch, center - side * 0.3f + along * 0.25f, Quaternion.AngleAxis(-35f, Vector3.up) * along, 0.42f);
                    break;
                default:
                    Helm(writer, scratch, center, rotation);
                    break;
            }
        }

        private static void Ribcage(RootMeshWriter writer, List<RootNode> scratch, Vector3 center, Vector3 along, Vector3 side, int seed)
        {
            scratch.Clear();
            for (var i = 0; i <= 8; i++)
            {
                var s = i / 8f;
                var p = center + along * Mathf.Lerp(-0.55f, 0.65f, s);
                p.y = 0.02f + Mathf.Sin(s * Mathf.PI) * 0.03f;
                scratch.Add(new RootNode(p, 0.045f, Vector3.up, 1f, 1f, 0.1f));
            }
            writer.Tube(scratch, new RootStrand(0, scratch.Count, 0, RootStrand.Twig), 0f, true, BonePaint);
            for (var r = 0; r < 6; r++)
            {
                var at = Mathf.Lerp(-0.35f, 0.5f, r / 5f);
                var span = Mathf.Lerp(0.36f, 0.26f, Mathf.Abs(at - 0.05f) / 0.5f);
                for (var flip = 0; flip < 2; flip++)
                {
                    if (WorldNoise.Hash(r * 2 + flip, seed) < 0.18f)
                    {
                        continue;
                    }
                    var outward = side * (flip == 0 ? -1f : 1f);
                    scratch.Clear();
                    for (var k = 0; k <= 7; k++)
                    {
                        var phi = k / 7f * 1.95f;
                        var p = center + along * (at - 0.06f * k / 7f) + outward * (span * Mathf.Sin(phi));
                        p.y = 0.02f + span * 1.25f * (1f - Mathf.Cos(phi));
                        scratch.Add(new RootNode(p, Mathf.Lerp(0.03f, 0.016f, k / 7f), outward, 1.3f, 1f, 0.1f));
                    }
                    writer.Tube(scratch, new RootStrand(0, scratch.Count, 0, RootStrand.Twig), 0f, true, BonePaint);
                }
            }
        }

        private static void Bone(RootMeshWriter writer, List<RootNode> scratch, Vector3 center, Vector3 along, float length)
        {
            scratch.Clear();
            for (var i = 0; i <= 4; i++)
            {
                var p = center + along * Mathf.Lerp(-length * 0.5f, length * 0.5f, i / 4f);
                p.y = 0.01f;
                scratch.Add(new RootNode(p, 0.03f, Vector3.up, 1f, 1f, 0f));
            }
            writer.Tube(scratch, new RootStrand(0, scratch.Count, 0, RootStrand.Twig), 0f, true, BonePaint);
            var rotation = Quaternion.LookRotation(along, Vector3.up);
            writer.Ellipsoid(center + along * (length * 0.5f) + Vector3.up * 0.02f, new Vector3(0.055f, 0.045f, 0.05f), rotation, BonePaint, 0.01f);
            writer.Ellipsoid(center - along * (length * 0.5f) + Vector3.up * 0.02f, new Vector3(0.055f, 0.045f, 0.05f), rotation, BonePaint, 0.01f);
        }

        private static void Helm(RootMeshWriter writer, List<RootNode> scratch, Vector3 center, Quaternion rotation)
        {
            var tilt = rotation * Quaternion.Euler(28f, 0f, 12f);
            writer.Ellipsoid(center, new Vector3(0.21f, 0.2f, 0.23f), tilt, IronPaint, 0.07f);
            scratch.Clear();
            for (var i = 0; i <= 12; i++)
            {
                var angle = Tau * i / 12f;
                var local = new Vector3(Mathf.Cos(angle) * 0.24f, 0f, Mathf.Sin(angle) * 0.26f);
                var p = center + tilt * local;
                p.y -= 0.07f;
                scratch.Add(new RootNode(p, 0.025f, Vector3.up, 1.6f, 0f, 1f));
            }
            writer.Tube(scratch, new RootStrand(0, scratch.Count, 0, RootStrand.Twig), 0f, true, IronPaint);
        }

        private static void Floaters(RootMeshWriter writer, List<RootNode> scratch, Vector2 center, float radius, int seed)
        {
            var count = 3 + (int)(WorldNoise.Hash(seed, 5) * 4f);
            for (var i = 0; i < count; i++)
            {
                var angle = WorldNoise.Hash(i, seed + 1) * Tau;
                var reach = Mathf.Sqrt(WorldNoise.Hash(i, seed + 2)) * radius * 0.65f;
                var spot = new Vector3(center.x + Mathf.Cos(angle) * reach, 0f, center.y + Mathf.Sin(angle) * reach);
                var yaw = Quaternion.Euler(0f, WorldNoise.Hash(i, seed + 3) * 360f, 0f);
                switch (i % 3)
                {
                    case 0:
                        Bone(writer, scratch, spot, yaw * Vector3.forward, 0.4f);
                        break;
                    case 1:
                        writer.Ellipsoid(spot + Vector3.up * 0.01f, new Vector3(0.12f, 0.03f, 0.07f), yaw, new Color32(0, 230, 40, RootMeshWriter.InertRigid), 0f);
                        break;
                    default:
                        if (i == 2)
                        {
                            Helm(writer, scratch, spot + Vector3.up * 0.04f, yaw);
                        }
                        else
                        {
                            writer.Ellipsoid(spot + Vector3.up * 0.02f, new Vector3(0.12f, 0.1f, 0.15f), yaw * Quaternion.Euler(-40f, 0f, 0f), BonePaint, 0.07f);
                        }
                        break;
                }
            }
        }
    }
}
