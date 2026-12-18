using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public static class RootMesher
    {
        public const int Columns = 2;
        public const int RowsPerRegion = 2;
        public const int ChunkCount = WorldLayout.RegionCount * RowsPerRegion * Columns;
        private const float Tau = Mathf.PI * 2f;

        private static readonly Color32 BonePaint = new Color32(0, 40, 255, RootMeshWriter.InertRigid);
        private static readonly Color32 IronPaint = new Color32(0, 200, 0, RootMeshWriter.InertRigid);

        public static int ChunkOf(Vector3 position)
        {
            var region = Mathf.Clamp(WorldLayout.RegionAt(position), 0, WorldLayout.RegionCount - 1);
            var row = position.z - WorldLayout.RegionMinZ(region) < WorldLayout.RegionDepth * 0.5f ? 0 : 1;
            var column = position.x < 0f ? 0 : 1;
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
            for (var s = 0; s < network.Strands.Count; s++)
            {
                var strand = network.Strands[s];
                writers[ChunkOf(nodes[strand.First].Position)].Strand(nodes, strand, s * 0.7f);
            }
            for (var i = 0; i < network.Pools.Count; i++)
            {
                var pool = network.Pools[i];
                writers[ChunkOf(new Vector3(pool.x, 0f, pool.y))].Pool(new Vector2(pool.x, pool.y), pool.z, seed + i * 13);
            }
            var scratch = new List<RootNode>(32);
            for (var i = 0; i < network.Debris.Count; i++)
            {
                var item = network.Debris[i];
                var writer = writers[ChunkOf(new Vector3(item.x, 0f, item.y))];
                Debris(writer, scratch, new Vector3(item.x, 0f, item.y), item.z, (int)item.w, seed + i * 29);
            }
            for (var i = 0; i < network.Pools.Count; i++)
            {
                var pool = network.Pools[i];
                var writer = writers[ChunkOf(new Vector3(pool.x, 0f, pool.y))];
                Floaters(writer, scratch, new Vector2(pool.x, pool.y), pool.z, seed + i * 41);
            }
            return writers;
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
