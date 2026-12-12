using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class DecalField
    {
        private const float BaseLift = 0.02f;
        private const float LayerStep = 0.0016f;
        private const int Layers = 24;
        private const float PieceLift = 0.0025f;
        private const float EdgeX = 31f;
        private const int Skulls = 2;
        private const int LongBones = 2;
        private const int FirstMid = 4;
        private const int Mids = 2;
        private const int FirstCoin = 6;
        private const int Coins = 2;
        private const int FirstShard = 8;
        private const int Shards = 3;

        private static readonly Vector4[] _bonePieces =
        {
            new Vector4(0.0303f, 0.6025f, 0.2969f, 0.9834f),
            new Vector4(0.6562f, 0.2129f, 0.9209f, 0.5762f),
            new Vector4(0.3018f, 0.8311f, 0.7539f, 0.9834f),
            new Vector4(0.0146f, 0.1152f, 0.1387f, 0.6348f),
            new Vector4(0.4590f, 0.2930f, 0.6533f, 0.4561f),
            new Vector4(0.4951f, 0.5811f, 0.6500f, 0.7266f),
            new Vector4(0.6445f, 0.5645f, 0.7471f, 0.6670f),
            new Vector4(0.5156f, 0.4434f, 0.6133f, 0.5410f),
            new Vector4(0.0635f, 0.0508f, 0.1592f, 0.1104f),
            new Vector4(0.4043f, 0.2646f, 0.5176f, 0.3174f),
            new Vector4(0.9131f, 0.8691f, 0.9814f, 0.9678f)
        };

        private readonly List<Vector4> _items = new List<Vector4>(128);
        private readonly List<int> _kinds = new List<int>(128);
        private readonly List<float> _lifts = new List<float>(128);

        public int Count => _items.Count;

        public int CountOf(int kind)
        {
            var count = 0;
            for (var i = 0; i < _kinds.Count; i++)
            {
                if (_kinds[i] == kind)
                {
                    count++;
                }
            }
            return count;
        }

        public bool Add(Vector3 position, float size, int kind, float yaw)
        {
            return Add(position, size, kind, yaw, 0f);
        }

        public void Get(int index, out Vector3 position, out float size, out int kind)
        {
            var item = _items[index];
            position = new Vector3(item.x, 0f, item.y);
            size = item.w;
            kind = _kinds[index];
        }

        public bool Add(Vector3 position, float size, int kind, float yaw, float lift)
        {
            if (kind < 0 || kind >= ArenaMaterials.DecalKinds || size <= 0.1f)
            {
                return false;
            }
            if (Mathf.Abs(position.x) > EdgeX || position.z < WorldLayout.SouthZ + 0.5f || position.z > WorldLayout.NorthZ - 0.5f)
            {
                return false;
            }
            var dx = position.x - WorldLayout.Camp.x;
            var dz = position.z - WorldLayout.Camp.z;
            var keep = WorldLayout.CampRadius + size * 0.5f;
            if (dx * dx + dz * dz < keep * keep)
            {
                return false;
            }
            _items.Add(new Vector4(position.x, position.z, yaw, size));
            _kinds.Add(kind);
            _lifts.Add(lift);
            return true;
        }

        public void Build(ArenaKit kit)
        {
            var materials = kit.Materials.Decals;
            var mesh = kit.Mesh;
            var group = kit.Group("Decals", kit.StaticRoot);
            var random = new SeededRandom(kit.Seed + 7331);
            for (var kind = 0; kind < ArenaMaterials.DecalKinds; kind++)
            {
                if (materials[kind] == null)
                {
                    continue;
                }
                for (var region = 0; region < WorldLayout.RegionCount; region++)
                {
                    mesh.Begin(1);
                    var any = false;
                    for (var i = 0; i < _items.Count; i++)
                    {
                        if (_kinds[i] != kind)
                        {
                            continue;
                        }
                        var item = _items[i];
                        if (WorldLayout.RegionAt(new Vector3(item.x, 0f, item.y)) != region)
                        {
                            continue;
                        }
                        any = true;
                        var center = new Vector3(item.x, BaseLift + (i % Layers) * LayerStep + _lifts[i], item.y);
                        if (kind == ArenaMaterials.DecalBones)
                        {
                            Remains(mesh, random, center, item.w);
                        }
                        else
                        {
                            Sheet(mesh, center, item.w, item.z);
                        }
                    }
                    if (!any)
                    {
                        continue;
                    }
                    kit.Piece("Decals", group, Vector3.zero, Quaternion.identity, mesh.ToMesh("Decals"), ArenaMaterials.Set(materials[kind]), false, false);
                }
            }
        }

        private static void Sheet(MeshBuilder mesh, Vector3 center, float size, float yaw)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            var half = size * 0.5f;
            var a = center + rotation * new Vector3(-half, 0f, -half);
            var b = center + rotation * new Vector3(-half, 0f, half);
            var c = center + rotation * new Vector3(half, 0f, half);
            var d = center + rotation * new Vector3(half, 0f, -half);
            mesh.QuadUv(a, b, c, d, Vector2.zero, Vector2.one);
        }

        private static void Remains(MeshBuilder mesh, SeededRandom random, Vector3 center, float size)
        {
            var scale = random.Range(1.25f, 1.5f);
            var reach = size * 0.34f;
            var lift = 0f;
            Piece(mesh, random, center, random.Range(0, Skulls), scale, reach * 0.3f, ref lift);
            var longBones = random.Value() < 0.6f ? 2 : 1;
            for (var k = 0; k < longBones; k++)
            {
                Piece(mesh, random, center, Skulls + random.Range(0, LongBones), scale, reach, ref lift);
            }
            if (random.Value() < 0.7f)
            {
                Piece(mesh, random, center, FirstMid + random.Range(0, Mids), scale, reach * 0.8f, ref lift);
            }
            var small = random.Range(1, 4);
            for (var k = 0; k < small; k++)
            {
                if (random.Value() < 0.2f)
                {
                    Piece(mesh, random, center, FirstCoin + random.Range(0, Coins), scale * 0.55f, reach, ref lift);
                }
                else
                {
                    Piece(mesh, random, center, FirstShard + random.Range(0, Shards), scale, reach * 1.1f, ref lift);
                }
            }
        }

        private static void Piece(MeshBuilder mesh, SeededRandom random, Vector3 center, int index, float scale, float reach, ref float lift)
        {
            var rect = _bonePieces[index];
            var halfU = (rect.z - rect.x) * scale * 0.5f;
            var halfV = (rect.w - rect.y) * scale * 0.5f;
            var offset = random.InsideUnitCircle() * reach;
            var rotation = Quaternion.Euler(0f, random.Range(0f, 360f), 0f);
            var position = center + new Vector3(offset.x, lift, offset.y);
            lift += PieceLift;
            var a = position + rotation * new Vector3(-halfU, 0f, -halfV);
            var b = position + rotation * new Vector3(-halfU, 0f, halfV);
            var c = position + rotation * new Vector3(halfU, 0f, halfV);
            var d = position + rotation * new Vector3(halfU, 0f, -halfV);
            mesh.QuadUv(a, b, c, d, new Vector2(rect.x, rect.y), new Vector2(rect.z, rect.w));
        }
    }
}
