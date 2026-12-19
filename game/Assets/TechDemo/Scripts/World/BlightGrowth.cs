using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class BlightGrowth
    {
        private const int Living = 0;
        private const int Dead = 1;
        private const int Black = 2;
        private const float Tau = Mathf.PI * 2f;
        private const float GridStep = 0.9f;
        private const float VeinReach = 42f;
        private const float EdgeX = WorldLayout.HalfWidth - 2.5f;
        private const float S = WorldLayout.Scale;
        private const int VeinCap = 34;
        private const int SparseCount = 8;
        private const float ShadowSize = 0.55f;
        private const int HeartPores = 2;
        private const int LipPores = 1;
        private const int FieldStrands = 2;
        private const int FieldRoots = 2;
        private const float FieldFibreTails = 0.3f;

        private static readonly Color _poreColor = new Color(0.34f, 0.07f, 0.014f, 1f);
        private static readonly List<Vector3> _placed = new List<Vector3>(512);
        private static SeededRandom _curls;
        private static Vector3 _climb;
        private static bool _rim;

        private static readonly Vector3[] _hosts =
        {
            new Vector3(15f, -9f, 3.4f), new Vector3(-21f, -12f, 2.7f), new Vector3(22f, 2f, 2.8f), new Vector3(-24f, 2.5f, 2.4f),
            new Vector3(-8.5f, 13.5f, 3.4f), new Vector3(-9.5f, 22f, 3f), new Vector3(-22f, 27f, 2.5f), new Vector3(8.5f, 12.5f, 3.2f),
            new Vector3(9.5f, 19.2f, 3f), new Vector3(22f, 15f, 2.5f), new Vector3(18.5f, 37f, 3f), new Vector3(-15f, 39f, 5.5f),
            new Vector3(-3.5f, 31f, 1.3f), new Vector3(-8f, 57.5f, 1.5f), new Vector3(9.5f, 54.5f, 1.3f), new Vector3(-20f, 71.5f, 1.7f),
            new Vector3(18.5f, 72.5f, 1.4f), new Vector3(-6.4f, 66f, 0.9f), new Vector3(6.8f, 66.5f, 0.9f), new Vector3(-20f, 60f, 4.6f),
            new Vector3(19.5f, 60f, 3.8f), new Vector3(1f, -6.6f, 0.4f), new Vector3(7f, -6.5f, 0.4f)
        };

        private static readonly Vector3[] _carts =
        {
            new Vector3(-6f, -12.5f, 30f), new Vector3(17.5f, -15.5f, -70f), new Vector3(9f, 2.5f, 100f),
            new Vector3(4.5f, 16.5f, 10f), new Vector3(-16.5f, 18f, -40f), new Vector3(15f, 44f, 120f)
        };

        private static readonly Vector2[] _stems =
        {
            new Vector2(-3f, -9.5f), new Vector2(4.5f, 24f), new Vector2(-5.5f, 43f),
            new Vector2(-26f, -20f), new Vector2(12.5f, -19.5f), new Vector2(-6.5f, 4.5f), new Vector2(-16f, -16f), new Vector2(10.5f, -1f),
            new Vector2(-25f, 20f), new Vector2(24.5f, 26f), new Vector2(-1f, 45.5f), new Vector2(26f, 43f),
            new Vector2(-27f, 52f), new Vector2(27.5f, 55f), new Vector2(-23.5f, 74f), new Vector2(23f, 75f), new Vector2(-2.5f, 50.5f),
            new Vector2(-14f, -8.5f), new Vector2(11f, -4.5f), new Vector2(-18f, 4f), new Vector2(-3.5f, 21.5f), new Vector2(12.5f, 41f), new Vector2(-11f, 53f)
        };

        public static int MassCount { get; private set; }

        public static int ClimbCount { get; private set; }

        public static int VillageClimbCount { get; private set; }

        public static void Build(ArenaKit kit)
        {
            _placed.Clear();
            MassCount = 0;
            ClimbCount = 0;
            VillageClimbCount = 0;
            var parent = kit.Group("Blight Growth", kit.DynamicRoot);
            var random = new SeededRandom(kit.Seed + 7331);
            _curls = new SeededRandom(kit.Seed + 991);
            _climb = Vector3.zero;
            Reserve(kit);
            _rim = true;
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                MouthHeart(kit, parent, random, region);
                MouthRing(kit, parent, random, region);
            }
            _rim = false;
            Hosts(kit, parent, random);
            _rim = true;
            Walls(kit, parent, random);
            _rim = false;
            Corpses(kit, parent, random);
            Climbers(kit, parent, new SeededRandom(kit.Seed + 4441));
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                Veins(kit, parent, random, region);
                Sparse(kit, parent, random, region);
            }
        }

        private static void Reserve(ArenaKit kit)
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var mouth = WorldLayout.MouthPosition(region);
                var beacon = mouth + new Vector3(0f, 0f, -(WorldLayout.MouthRadius(region) * 1.12f + 0.8f));
                _placed.Add(new Vector3(beacon.x, beacon.z, 1.5f));
                var points = kit.Points;
                for (var i = 0; i < points.SurvivorCount(region); i++)
                {
                    var spot = points.Survivor(region, i);
                    _placed.Add(new Vector3(spot.x, spot.z, 1.1f));
                }
                for (var i = 0; i < points.DormantCount(region); i++)
                {
                    var spot = points.Dormant(region, i);
                    _placed.Add(new Vector3(spot.x, spot.z, 0.9f));
                }
            }
        }

        private static void MouthHeart(ArenaKit kit, Transform parent, SeededRandom random, int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var scale = MouthScale(region);
            var mesh = kit.Mesh;
            mesh.Begin(3);
            mesh.Tile(0.8f);
            mesh.Offset(new Vector2(random.Value(), random.Value()));
            BlightShapes.ClearPores();
            var count = Mathf.RoundToInt(7f * scale) + 2;
            var turn = random.Range(0f, Tau);
            var pores = 0;
            for (var k = 0; k < count; k++)
            {
                var angle = turn + (k + random.Range(-0.25f, 0.25f)) * Tau / count;
                var bone = k % 4 == 0;
                var distance = random.Range(0.75f, 1.6f) * scale;
                var radius = random.Range(0.3f, 0.52f) * scale * (bone ? 0.5f : 1f);
                var center = new Vector3(Mathf.Cos(angle) * distance, 0.03f - radius * 0.2f, Mathf.Sin(angle) * distance);
                mesh.Submesh(bone ? Dead : Living);
                var radii = new Vector3(radius, radius * random.Range(0.55f, 0.75f), radius * random.Range(0.85f, 1.1f));
                BlightShapes.Nodule(mesh, center, radii, random.Range(0, 100000), 0.24f, 0.55f, 1);
                if (!bone)
                {
                    BlightShapes.Buds(mesh, center, radii, random.Range(0, 100000), Living, Dead, Black, 0.08f, -0.2f, 0, 1f);
                }
                if (k % 3 == 1 && pores < HeartPores)
                {
                    var gap = angle + Tau / count * 0.5f;
                    BlightShapes.AddPore(new Vector3(Mathf.Cos(gap) * distance * 0.85f, 0.16f, Mathf.Sin(gap) * distance * 0.85f), random.Range(0.13f, 0.2f) * scale);
                    pores++;
                }
            }
            mesh.Submesh(Black);
            var coils = Mathf.RoundToInt(5f * scale);
            for (var k = 0; k < coils; k++)
            {
                var angle = turn + (k + _curls.Range(-0.3f, 0.3f)) * Tau / coils;
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var root = outward * (_curls.Range(0.5f, 1.3f) * scale);
                if ((k & 1) == 1)
                {
                    BlightShapes.Roots(mesh, _curls, root + Vector3.up * (0.2f * scale), -outward, _curls.Range(1.8f, 3f) * scale, _curls.Range(0.04f, 0.06f) * scale, 2);
                    continue;
                }
                BlightShapes.Hook(mesh, _curls, root, -outward, _curls.Range(1.4f, 2.6f) * scale, _curls.Range(0.08f, 0.13f) * scale, _curls.Range(150f, 320f), 8);
            }
            Finish(kit, parent, mesh, mouth, new Vector3(1.9f * scale, 0.6f * scale, 1.9f * scale), 0f, 1f, 0f, 0f, true);
        }

        private static void MouthRing(ArenaKit kit, Transform parent, SeededRandom random, int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var scale = MouthScale(region);
            var grow = Mathf.Lerp(1f, scale, 0.7f);
            var lip = Mathf.RoundToInt(11f * scale);
            var turn = random.Range(0f, Tau);
            var pores = 0;
            for (var k = 0; k < lip; k++)
            {
                var angle = turn + (k + random.Range(-0.3f, 0.3f)) * Tau / lip;
                var facing = WorldNoise.Smoothstep(-1f, 0.35f, Mathf.Sin(angle));
                var distance = random.Range(3f, 3.75f) * scale;
                var height = RustMouth.SurfaceHeight(distance / scale) * scale - 0.12f;
                var size = Mathf.Lerp(0.42f, 1f, facing) * random.Range(0.85f, 1.1f) * grow;
                var foot = mouth + new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance);
                var tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                _placed.Add(new Vector3(foot.x, foot.z, size));
                var pore = k % 3 == 0 && pores < LipPores ? 1 : 0;
                pores += pore;
                Mass(kit, parent, random, foot, size, 2, tangent * (size * 1.1f), facing > 0.5f ? 2 : 1, 0.04f, pore, 0, Vector3.zero, 2f, facing > 0.6f ? 0.8f : 0f, k % 4 == 0 ? 0.25f : 0f);
            }
            var outer = Mathf.RoundToInt(8f * scale);
            var turnOuter = random.Range(0f, Tau);
            for (var k = 0; k < outer; k++)
            {
                var angle = turnOuter + (k + random.Range(-0.35f, 0.35f)) * Tau / outer;
                var facing = WorldNoise.Smoothstep(-1f, 0.35f, Mathf.Sin(angle));
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var distance = random.Range(4.7f, 7f) * scale;
                var size = Mathf.Lerp(0.34f, 0.85f, facing) * random.Range(0.8f, 1.15f) * grow;
                var foot = mouth + outward * distance;
                if (!Free(foot, size * 1.1f))
                {
                    continue;
                }
                _placed.Add(new Vector3(foot.x, foot.z, size * 1.1f));
                var clusters = random.Value() < 0.5f ? 3 : 2;
                Mass(kit, parent, random, foot, size, clusters, outward * (size * 1.3f), facing > 0.5f ? 2 : 1, 0.06f, 0, random.Range(2, 4), outward, distance, 0f, 0f);
            }
        }

        private static void Veins(ArenaKit kit, Transform parent, SeededRandom random, int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var radius = WorldLayout.MouthRadius(region);
            var scale = MouthScale(region);
            var minZ = WorldLayout.RegionMinZ(region) + 0.8f;
            var maxZ = WorldLayout.RegionMaxZ(region) - (region < WorldLayout.WallCount ? 3.4f : 1f);
            var placed = 0;
            for (var z = minZ; z < maxZ && placed < VeinCap; z += GridStep)
            {
                for (var x = -EdgeX; x < EdgeX && placed < VeinCap; x += GridStep)
                {
                    var px = x + random.Range(-0.35f, 0.35f);
                    var pz = z + random.Range(-0.35f, 0.35f);
                    var ox = px - mouth.x;
                    var oz = pz - mouth.z;
                    var distance = Mathf.Sqrt(ox * ox + oz * oz);
                    var rel = distance - radius * 0.85f;
                    if (rel < 5.4f * scale || rel > VeinReach)
                    {
                        continue;
                    }
                    if (!RustVeinField.Sample(px, pz, mouth.x, mouth.z, radius, out var lateral, out var width, out _))
                    {
                        continue;
                    }
                    if (Mathf.Abs(lateral) > Mathf.Max(width * 2.2f, 0.45f) || width < 0.05f)
                    {
                        continue;
                    }
                    var near = 1f - WorldNoise.Smoothstep(4f, VeinReach, rel);
                    var chance = Mathf.Lerp(0.02f, 0.6f, near * near) * Mathf.Clamp01(width / 0.2f);
                    if (random.Value() > chance)
                    {
                        continue;
                    }
                    var radial = new Vector3(ox / distance, 0f, oz / distance);
                    var foot = new Vector3(px + radial.z * lateral, 0f, pz - radial.x * lateral);
                    var size = Mathf.Lerp(0.3f, 0.78f, near) * random.Range(0.8f, 1.15f);
                    var spacing = Mathf.Lerp(5f, 1.4f, near);
                    if (WorldLayout.RegionAt(foot) != region || !Free(foot, spacing * 0.5f + size) || kit.Obstacles.Blocked(foot, size * 0.5f))
                    {
                        continue;
                    }
                    _placed.Add(new Vector3(foot.x, foot.z, size));
                    var clusters = near > 0.55f ? random.Range(2, 4) : random.Range(1, 3);
                    var detail = near > 0.65f ? 2 : (near > 0.3f ? 1 : 0);
                    var dead = Mathf.Lerp(0.42f, 0.05f, near);
                    Mass(kit, parent, random, foot, size, clusters, radial * (size * 1.4f), detail, dead, 0, random.Range(1, 3), radial, distance, 0f, 0f);
                    placed++;
                }
            }
        }

        private static void Hosts(ArenaKit kit, Transform parent, SeededRandom random)
        {
            for (var i = 0; i < _hosts.Length; i++)
            {
                var host = _hosts[i];
                var masses = host.z > 2.6f ? 2 : 1;
                for (var m = 0; m < masses; m++)
                {
                    var angle = -Mathf.PI * 0.5f + random.Range(-1.1f, 1.1f) + (m == 1 ? Mathf.PI * random.Range(0.6f, 1.4f) : 0f);
                    var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var foot = new Vector3(host.x * S, 0f, host.y * S) + outward * (host.z * random.Range(0.75f, 1.05f));
                    var size = random.Range(0.42f, 0.68f);
                    if (!Usable(foot, size))
                    {
                        continue;
                    }
                    _placed.Add(new Vector3(foot.x, foot.z, size));
                    _climb = -outward;
                    Mass(kit, parent, random, foot, size, 2, new Vector3(-outward.z, 0f, outward.x) * (size * 1.5f), 1, 0.25f, 0, random.Range(2, 4), outward, MouthDistance(foot), 0f, 0f);
                    _climb = Vector3.zero;
                }
            }
            for (var i = 0; i < _carts.Length; i++)
            {
                var cart = _carts[i];
                var along = Quaternion.Euler(0f, cart.z, 0f) * Vector3.right;
                var side = new Vector3(-along.z, 0f, along.x);
                var center = new Vector3(cart.x * S, 0f, cart.y * S) + along * 0.6f;
                var foot = center + side * random.Range(-0.5f, 0.5f) + along * random.Range(-0.4f, 0.4f);
                var size = random.Range(0.48f, 0.62f);
                if (!Usable(foot, 0.1f))
                {
                    continue;
                }
                _placed.Add(new Vector3(foot.x, foot.z, size));
                _climb = along;
                Mass(kit, parent, random, foot, size, 3, along * (size * 1.8f) + Vector3.up * 0.55f, 1, 0.2f, 0, random.Range(2, 4), side, MouthDistance(foot), 0f, 0f);
                _climb = Vector3.zero;
            }
            for (var i = 0; i < _stems.Length; i++)
            {
                var stem = _stems[i] * S;
                var foot = new Vector3(stem.x + random.Range(-0.2f, 0.2f), 0f, stem.y - random.Range(0.25f, 0.45f));
                var size = random.Range(0.36f, 0.5f);
                if (!Usable(foot, 0.1f) || random.Value() < 0.2f)
                {
                    continue;
                }
                _placed.Add(new Vector3(foot.x, foot.z, size));
                var turn = random.Range(0f, Tau);
                _climb = new Vector3(stem.x - foot.x, 0f, stem.y - foot.z);
                Mass(kit, parent, random, foot, size, 2, new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (size * 1.2f), 1, 0.3f, 0, random.Range(2, 4), Vector3.zero, MouthDistance(foot), 0f, 0f);
                _climb = Vector3.zero;
            }
        }

        private static void Corpses(ArenaKit kit, Transform parent, SeededRandom random)
        {
            var decals = kit.Decals;
            for (var i = 0; i < decals.Count; i++)
            {
                decals.Get(i, out var position, out var span, out var kind);
                var village = WorldLayout.RegionAt(position) == AldeiaGloom.Region;
                var chance = kind == ArenaMaterials.DecalBones ? (village ? 0.5f : 0.22f) : (village ? 0.9f : 0.6f);
                if (random.Value() > chance)
                {
                    continue;
                }
                var turn = random.Range(0f, Tau);
                var edge = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                var foot = position + edge * (span * random.Range(0.16f, 0.24f));
                var size = Mathf.Clamp(span * random.Range(0.18f, 0.24f), 0.36f, 0.62f);
                if (!Usable(foot, size * 0.8f))
                {
                    continue;
                }
                _placed.Add(new Vector3(foot.x, foot.z, size));
                Mass(kit, parent, random, foot, size, 2, -edge * (size * 1.25f), 1, 0.16f, 0, random.Range(3, 5), edge, MouthDistance(foot), 0f, 0f);
            }
        }

        private static void Climbers(ArenaKit kit, Transform parent, SeededRandom random)
        {
            var spots = kit.Climbs;
            var first = 0;
            while (first < spots.Count)
            {
                var group = spots[first].Group;
                var last = first;
                var sum = Vector3.zero;
                while (last < spots.Count && spots[last].Group == group)
                {
                    sum += spots[last].Foot;
                    last++;
                }
                var origin = sum / (last - first);
                origin.y = 0f;
                var distance = MouthDistance(origin);
                var coverage = BlightClimb.Coverage(WorldLayout.RegionAt(origin), distance);
                if (coverage >= BlightClimb.MinCoverage)
                {
                    ClimbGroup(kit, parent, random, first, last, origin, coverage, distance);
                }
                first = last;
            }
        }

        private static void ClimbGroup(ArenaKit kit, Transform parent, SeededRandom random, int first, int last, Vector3 origin, float coverage, float distance)
        {
            var spots = kit.Climbs;
            var mesh = kit.Mesh;
            mesh.Begin(3);
            mesh.Tile(0.8f);
            mesh.Offset(new Vector2(random.Value(), random.Value()));
            BlightShapes.ClearPores();
            var height = 0.3f;
            var reach = 0.5f;
            var dressed = 0;
            for (var i = first; i < last; i++)
            {
                var spot = spots[i];
                if (random.Value() > coverage + 0.2f)
                {
                    continue;
                }
                height = Mathf.Max(height, BlightClimb.Dress(mesh, random, spot, origin, coverage, Living, Dead, Black));
                var offset = spot.Foot - origin;
                reach = Mathf.Max(reach, new Vector2(offset.x, offset.z).magnitude + Mathf.Max(0.5f, spot.Width * 0.5f));
                dressed++;
            }
            if (dressed == 0)
            {
                return;
            }
            Finish(kit, parent, mesh, origin, new Vector3(reach, height, reach), distance, 1f, 0f, 0f, false);
            ClimbCount++;
            if (WorldLayout.RegionAt(origin) == AldeiaGloom.Region)
            {
                VillageClimbCount++;
            }
        }

        private static void Walls(ArenaKit kit, Transform parent, SeededRandom random)
        {
            for (var w = 0; w < WorldLayout.WallCount; w++)
            {
                var z = WorldLayout.WallZ(w);
                for (var x = -EdgeX + random.Range(0f, 2f); x < EdgeX; x += random.Range(3.8f, 5.6f))
                {
                    var foot = new Vector3(x, 0f, z - random.Range(1.7f, 2.4f));
                    var size = random.Range(0.48f, 0.82f);
                    if (WorldLayout.RegionAt(foot) != w || !Free(foot, size))
                    {
                        continue;
                    }
                    _placed.Add(new Vector3(foot.x, foot.z, size));
                    var south = new Vector3(random.Range(-0.5f, 0.5f), 0f, -1f);
                    Mass(kit, parent, random, foot, size, 2, new Vector3(size * 1.5f, 0f, 0f), 1, 0.12f, 0, 2, south, MouthDistance(foot), 0f, 0f);
                }
            }
        }

        private static void Sparse(ArenaKit kit, Transform parent, SeededRandom random, int region)
        {
            var minZ = WorldLayout.RegionMinZ(region) + 1.5f;
            var maxZ = WorldLayout.RegionMaxZ(region) - 3.5f;
            var placed = 0;
            for (var tries = 0; tries < SparseCount * 20 && placed < SparseCount; tries++)
            {
                var foot = new Vector3(random.Range(-EdgeX, EdgeX), 0f, random.Range(minZ, maxZ));
                var size = random.Range(0.26f, 0.44f);
                if (MouthDistance(foot) < 9f || !Usable(foot, size + 2.5f))
                {
                    continue;
                }
                _placed.Add(new Vector3(foot.x, foot.z, size));
                var turn = random.Range(0f, Tau);
                Mass(kit, parent, random, foot, size, random.Range(1, 3), new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (size * 1.2f), 0, 0.5f, 0, random.Range(1, 3), Vector3.zero, MouthDistance(foot), 0f, 0f);
                placed++;
            }
        }

        private static void Mass(ArenaKit kit, Transform parent, SeededRandom random, Vector3 foot, float size, int clusters, Vector3 spread, int detail, float deadShare, int pores, int strands, Vector3 away, float pulseDistance, float crumble, float volume)
        {
            var mesh = kit.Mesh;
            mesh.Begin(3);
            mesh.Tile(0.8f);
            mesh.Offset(new Vector2(random.Value(), random.Value()));
            BlightShapes.ClearPores();
            var drying = deadShare > 0.3f && random.Value() < deadShare;
            var living = drying ? Dead : Living;
            var height = 0.3f;
            var reach = size;
            for (var c = 0; c < clusters; c++)
            {
                var local = Vector3.zero;
                var s = size;
                if (c > 0)
                {
                    var t = c % 2 == 1 ? 1f : -1f;
                    local = new Vector3(spread.x, 0f, spread.z) * (t * random.Range(0.75f, 1.05f)) + new Vector3(random.Range(-0.3f, 0.3f), 0f, random.Range(-0.3f, 0.3f)) * size;
                    local.y = t > 0f ? spread.y * random.Range(0.85f, 1f) : 0f;
                    s = size * random.Range(0.5f, 0.78f);
                }
                var top = BlightShapes.Cluster(mesh, local, s, random.Range(0, 100000), c == 0 ? detail : Mathf.Max(0, detail - 1), living, Dead, Black, deadShare, c == 0 ? pores : 0, _rim ? 1f : FieldFibreTails);
                height = Mathf.Max(height, local.y + top);
                reach = Mathf.Max(reach, new Vector2(local.x, local.z).magnitude + s * 1.3f);
            }
            mesh.Submesh(Black);
            if (_rim)
            {
                RimTendrils(mesh, random, size, strands, away, pulseDistance, ref height, ref reach);
            }
            else
            {
                FieldTendrils(mesh, random, size, Mathf.Min(strands, FieldStrands), away, ref reach);
            }
            var level = Mathf.Lerp(1f, 0.45f, WorldNoise.Smoothstep(3f, 16f, pulseDistance));
            var mass = Finish(kit, parent, mesh, foot, new Vector3(reach, height, reach), pulseDistance, level, crumble, volume, false);
            if (size < ShadowSize)
            {
                mass.SetShadows(false);
            }
        }

        private static void RimTendrils(MeshBuilder mesh, SeededRandom random, float size, int strands, Vector3 away, float pulseDistance, ref float height, ref float reach)
        {
            for (var k = 0; k < strands; k++)
            {
                var heading = away.sqrMagnitude > 0.01f ? away + new Vector3(random.Range(-0.9f, 0.9f), 0f, random.Range(-0.9f, 0.9f)) : new Vector3(random.Range(-1f, 1f), 0f, random.Range(-1f, 1f));
                if (k == strands - 1 && away.sqrMagnitude > 0.01f && strands > 1)
                {
                    heading = -away + new Vector3(random.Range(-0.7f, 0.7f), 0f, random.Range(-0.7f, 0.7f));
                }
                heading.y = 0f;
                if (heading.sqrMagnitude < 0.01f)
                {
                    heading = Vector3.forward;
                }
                heading.Normalize();
                var start = heading * (size * random.Range(0.55f, 0.85f)) + Vector3.up * (size * 0.22f);
                BlightShapes.Strand(mesh, random, start, heading, random.Range(1.6f, 3.8f) * Mathf.Max(0.7f, size * 1.4f), random.Range(0.045f, 0.09f) * Mathf.Max(0.8f, size * 1.6f), 6);
            }
            var tendrils = Coils(pulseDistance);
            for (var k = 0; k < tendrils; k++)
            {
                var angle = _curls.Range(0f, Tau);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var root = outward * (size * _curls.Range(0.25f, 0.7f)) + Vector3.up * (size * 0.12f);
                var heading = away.sqrMagnitude > 0.01f ? Vector3.Lerp(outward, away.normalized, 0.5f) : outward;
                var length = size * _curls.Range(1.7f, 3.3f) * (pulseDistance < 10f ? 1.3f : 1f);
                if ((k & 1) == 0)
                {
                    var ground = outward * (size * 1.15f);
                    BlightShapes.Cord(mesh, _curls, outward * (size * 0.3f) + Vector3.up * (height * 0.85f), ground, size * _curls.Range(0.035f, 0.05f), -size * 0.28f, 5);
                    BlightShapes.Roots(mesh, _curls, ground, heading, length * 0.9f, size * _curls.Range(0.04f, 0.055f), 2);
                    reach = Mathf.Max(reach, size * 1.15f + length * 0.6f);
                    continue;
                }
                var top = BlightShapes.Hook(mesh, _curls, root, heading, length, size * _curls.Range(0.07f, 0.11f), _curls.Range(120f, 310f), 7);
                height = Mathf.Max(height, root.y + top);
                reach = Mathf.Max(reach, size + length * 0.6f);
            }
        }

        private static void FieldTendrils(MeshBuilder mesh, SeededRandom random, float size, int strands, Vector3 away, ref float reach)
        {
            for (var k = 0; k < strands; k++)
            {
                var heading = away.sqrMagnitude > 0.01f ? away + new Vector3(random.Range(-0.9f, 0.9f), 0f, random.Range(-0.9f, 0.9f)) : new Vector3(random.Range(-1f, 1f), 0f, random.Range(-1f, 1f));
                heading.y = 0f;
                if (heading.sqrMagnitude < 0.01f)
                {
                    heading = Vector3.forward;
                }
                heading.Normalize();
                var length = random.Range(0.9f, 1.8f) * Mathf.Max(0.7f, size * 1.4f);
                BlightShapes.Strand(mesh, random, heading * (size * random.Range(0.7f, 0.9f)), heading, length, random.Range(0.04f, 0.07f) * Mathf.Max(0.8f, size * 1.6f), 6);
                reach = Mathf.Max(reach, size + length * 0.8f);
            }
            var lean = _climb.sqrMagnitude > 0.01f ? _climb.normalized : away;
            for (var k = 0; k < FieldRoots; k++)
            {
                var angle = _curls.Range(0f, Tau);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var heading = lean.sqrMagnitude > 0.01f ? Vector3.Lerp(outward, lean, 0.5f) : outward;
                var length = size * _curls.Range(1f, 1.8f);
                BlightShapes.Roots(mesh, _curls, outward * (size * 0.9f), heading, length, size * _curls.Range(0.035f, 0.05f), 1);
                reach = Mathf.Max(reach, size * 0.9f + length * 0.7f);
            }
        }

        private static ThornMass Finish(ArenaKit kit, Transform parent, MeshBuilder mesh, Vector3 foot, Vector3 extent, float pulseDistance, float level, float crumble, float volume, bool crust)
        {
            var shape = mesh.ToMesh("Blight Mass");
            Mesh glow = null;
            if (BlightShapes.PoreCount > 0 && kit.Materials.FxGlow != null)
            {
                glow = BlightShapes.PoreMesh(mesh, kit.CardFacing, "Blight Pores");
            }
            var materials = kit.Materials;
            var skin = crust ? BlightMaterials.Crust(materials) : BlightMaterials.Flesh(materials);
            var set = ArenaMaterials.Set(skin, BlightMaterials.Bone(materials), BlightMaterials.Sinew(materials));
            var mass = ThornMass.Create(kit, "Blight Mass", parent, foot, shape, set, extent, 0f, glow, _poreColor * level, false, volume, crumble);
            mass.MakeGrowth(pulseDistance);
            kit.Clusters.Add(mass);
            MassCount++;
            return mass;
        }

        private static bool Usable(Vector3 foot, float size)
        {
            if (Mathf.Abs(foot.x) > EdgeX + 1f || foot.z < WorldLayout.SouthZ + 1f || foot.z > WorldLayout.NorthZ - 1f)
            {
                return false;
            }
            return Free(foot, size);
        }

        private static bool Free(Vector3 foot, float radius)
        {
            var dx = foot.x - WorldLayout.Camp.x;
            var dz = foot.z - WorldLayout.Camp.z;
            var keep = WorldLayout.CampRadius + 2.2f + radius;
            if (dx * dx + dz * dz < keep * keep)
            {
                return false;
            }
            for (var i = 0; i < _placed.Count; i++)
            {
                var other = _placed[i];
                var ox = foot.x - other.x;
                var oz = foot.z - other.y;
                var reach = (radius + other.z) * 0.85f;
                if (ox * ox + oz * oz < reach * reach)
                {
                    return false;
                }
            }
            return true;
        }

        private static float MouthDistance(Vector3 foot)
        {
            var mouth = WorldLayout.MouthPosition(WorldLayout.RegionAt(foot));
            var dx = foot.x - mouth.x;
            var dz = foot.z - mouth.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static int Coils(float pulseDistance)
        {
            if (pulseDistance < 10f)
            {
                return _curls.Range(2, 4);
            }
            if (pulseDistance < 20f)
            {
                return _curls.Range(1, 3);
            }
            return _curls.Value() < 0.35f ? 1 : 0;
        }

        private static float MouthScale(int region)
        {
            return Mathf.Max(0.5f, WorldLayout.MouthRadius(region) / 4f);
        }
    }
}
