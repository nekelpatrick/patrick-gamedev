using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class RootField
    {
        public const float WallObstacleRadius = 0.5f;
        public const float Idle = -1000000f;
        public const float SnagPad = 0.12f;
        public const float GapApproach = 1.4f;
        public const float GapExit = 2.6f;
        private const int Slots = 4;

        private static readonly int CleanseId = Shader.PropertyToID("_BlightRootCleanse");
        private static readonly int TimingId = Shader.PropertyToID("_BlightRootTiming");
        private static readonly int LayoutId = Shader.PropertyToID("_BlightRootLayout");

        private readonly Vector4[] _cleanse = new Vector4[Slots];
        private readonly int[] _wallFrom = new int[WorldLayout.RegionCount];
        private readonly int[] _wallTo = new int[WorldLayout.RegionCount];
        private readonly bool[] _cleansed = new bool[WorldLayout.RegionCount];
        private readonly ObstacleSet _obstacles;
        private readonly Vector4 _timing;

        private RootField(RootNetwork network, ObstacleSet obstacles, float crumbleSeconds, float burnSeconds)
        {
            Network = network;
            _obstacles = obstacles;
            _timing = new Vector4(Mathf.Max(0.1f, crumbleSeconds), Mathf.Max(0.5f, burnSeconds), 0f, 0f);
            for (var i = 0; i < Slots; i++)
            {
                _cleanse[i] = new Vector4(0f, 0f, Idle, 1f);
            }
        }

        public RootNetwork Network { get; }

        public FootingGrid Footing => Network.Footing;

        public int RendererCount { get; private set; }

        public int TriangleCount { get; private set; }

        public static RootSite Survey(ArenaKit kit)
        {
            var site = RootSite.Plain(kit.Seed + 5153);
            var obstacles = kit.Obstacles;
            site.Blocked = (point, margin) => obstacles.Blocked(new Vector3(point.x, 0f, point.y), margin);
            var points = kit.Points;
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var mouth = WorldLayout.MouthPosition(region);
                var beacon = mouth + new Vector3(0f, 0f, -(WorldLayout.MouthRadius(region) * 1.12f + 0.8f));
                site.KeepOuts.Add(new Vector3(beacon.x, beacon.z, 1.8f));
                for (var i = 0; i < points.SurvivorCount(region); i++)
                {
                    var spot = points.Survivor(region, i);
                    site.KeepOuts.Add(new Vector3(spot.x, spot.z, 1.7f));
                    site.Survivors.Add(new Vector3(spot.x, spot.z, region));
                }
                for (var i = 0; i < points.DormantCount(region); i++)
                {
                    var spot = points.Dormant(region, i);
                    site.KeepOuts.Add(new Vector3(spot.x, spot.z, 1.2f));
                }
            }
            for (var i = 0; i < kit.Climbs.Count; i++)
            {
                site.Climbs.Add(kit.Climbs[i]);
            }
            var decals = kit.Decals;
            for (var i = 0; i < decals.Count; i++)
            {
                decals.Get(i, out var position, out var size, out _);
                site.Bodies.Add(new Vector3(position.x, position.z, size));
            }
            return site;
        }

        public static RootField Build(ArenaKit kit, RootSite site, float crumbleSeconds, float burnSeconds)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var field = Attach(new RootNetwork(site), kit.Obstacles, crumbleSeconds, burnSeconds);
            var grown = clock.ElapsedMilliseconds;
            field.AddRenderers(kit, site.Seed);
            Debug.Log(field.Summary(grown, clock.ElapsedMilliseconds));
            return field;
        }

        public string Summary(long grownMs, long totalMs)
        {
            var network = Network;
            return "Roots: " + network.Strands.Count + " strands, " + network.Nodes.Count + " nodes, " + TriangleCount + " triangles in " + RendererCount
                + " renderers, trunk " + network.Length(RootStrand.Trunk).ToString("0") + " m, branch " + network.Length(RootStrand.Branch).ToString("0")
                + " m, cover " + network.RegionCover(0).ToString("0.00") + "/" + network.RegionCover(1).ToString("0.00") + "/" + network.RegionCover(2).ToString("0.00")
                + ", thickets " + network.Thickets.Count + ", pools " + network.Pools.Count + ", chokes " + network.Chokes.Count + ", snags " + network.Snags.Count
                + ", debris " + network.Debris.Count + ", mounds " + network.Mounds.Count + ", lanes " + network.Lanes.Count + ", grown in " + grownMs + " ms, built in " + totalMs + " ms" + ChokeList();
        }

        private string ChokeList()
        {
            var text = string.Empty;
            for (var i = 0; i < Network.Chokes.Count; i++)
            {
                var choke = Network.Chokes[i];
                text += ", choke r" + choke.Region + " at " + choke.Center.x.ToString("0.0") + "/" + choke.Center.y.ToString("0.0");
            }
            return text;
        }

        public static RootField Attach(RootNetwork network, ObstacleSet obstacles, float crumbleSeconds, float burnSeconds)
        {
            var field = new RootField(network, obstacles, crumbleSeconds, burnSeconds);
            field.AddWalls(obstacles);
            field.Push();
            return field;
        }

        public float CrumbleAt(Vector2 position, float now)
        {
            var region = WorldLayout.RegionAt(new Vector3(position.x, 0f, position.y));
            if (region < 0 || !_cleansed[region])
            {
                return 0f;
            }
            var cleanse = _cleanse[region];
            return RootBurn.Crumble(now, cleanse.z, Vector2.Distance(position, new Vector2(cleanse.x, cleanse.y)), cleanse.w, _timing.x);
        }

        public Vector4 CleanseSlot(int region)
        {
            return region >= 0 && region < Slots ? _cleanse[region] : Vector4.zero;
        }

        private void AddWalls(ObstacleSet obstacles)
        {
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                _wallFrom[region] = obstacles.Count;
                for (var c = 0; c < Network.Chokes.Count; c++)
                {
                    var choke = Network.Chokes[c];
                    if (choke.Region != region)
                    {
                        continue;
                    }
                    for (var side = 0; side < 2; side++)
                    {
                        choke.ArmEnds(side, out var inner, out var outer);
                        var along = (outer - inner).normalized;
                        var from = inner + along * WallObstacleRadius;
                        obstacles.AddLine(new Vector3(from.x, 0f, from.y), new Vector3(outer.x, 0f, outer.y), WallObstacleRadius);
                    }
                }
                for (var i = 0; i < Network.Snags.Count; i++)
                {
                    var snag = Network.Snags[i];
                    if (WorldLayout.RegionAt(new Vector3(snag.x, 0f, snag.y)) == region)
                    {
                        obstacles.Add(new Vector3(snag.x, 0f, snag.y), snag.z + SnagPad);
                    }
                }
                for (var i = 0; i < Network.Mounds.Count; i++)
                {
                    var mound = Network.Mounds[i];
                    if ((int)mound.w == region)
                    {
                        obstacles.Add(new Vector3(mound.x, 0f, mound.y), mound.z + SnagPad);
                    }
                }
                _wallTo[region] = obstacles.Count;
            }
        }

        private void AddRenderers(ArenaKit kit, int seed)
        {
            var writers = RootMesher.Write(Network, seed);
            var materials = new[] { RootMaterials.Root(kit.Materials), RootMaterials.Tar(kit.Materials) };
            var parent = kit.Group("Blight Roots", kit.DynamicRoot);
            for (var i = 0; i < writers.Length; i++)
            {
                var writer = writers[i];
                if (writer.Empty)
                {
                    continue;
                }
                var mesh = kit.Own(writer.ToMesh("Roots " + i));
                var host = new GameObject("Roots " + i);
                host.transform.SetParent(parent, false);
                host.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = host.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                RendererCount++;
                TriangleCount += writer.TriangleCount;
            }
        }

        public float FootingFactor(Vector2 position, float mat, float thicket, float tar)
        {
            return FootingMath.Factor(Footing.StateAt(position.x, position.y), mat, thicket, tar);
        }

        public bool IsCleansed(int region)
        {
            return region >= 0 && region < _cleansed.Length && _cleansed[region];
        }

        public void Cleanse(int region, float time, float speed, bool instant)
        {
            if (region < 0 || region >= WorldLayout.RegionCount || _cleansed[region])
            {
                return;
            }
            _cleansed[region] = true;
            var mouth = WorldLayout.MouthPosition(region);
            _cleanse[region] = new Vector4(mouth.x, mouth.z, instant ? time - 1000f : time, Mathf.Max(0.1f, speed));
            _obstacles.Disable(_wallFrom[region], _wallTo[region]);
            Push();
        }

        public bool Detour(Vector2 from, Vector2 to, out Vector2 via)
        {
            via = to;
            var chokes = Network.Chokes;
            for (var c = 0; c < chokes.Count; c++)
            {
                var choke = chokes[c];
                if (_cleansed[choke.Region] || !Crosses(choke, from, to))
                {
                    continue;
                }
                var side = Vector2.Dot(to - choke.Center, choke.Along) >= 0f ? 1f : -1f;
                var near = choke.Center - choke.Along * (side * GapApproach);
                var through = choke.Center + choke.Along * (side * GapExit);
                var close = (from - choke.Center).sqrMagnitude < GapApproach * GapApproach || (from - near).sqrMagnitude < 0.64f;
                via = close ? through : near;
                return true;
            }
            return false;
        }

        private static bool Crosses(RootChoke choke, Vector2 from, Vector2 to)
        {
            for (var side = 0; side < 2; side++)
            {
                choke.ArmEnds(side, out var inner, out var outer);
                if (SegmentsCross(from, to, inner, outer))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            var ab = Cross(b - a, c - a) * Cross(b - a, d - a);
            var cd = Cross(d - c, a - c) * Cross(d - c, b - c);
            return ab < 0f && cd < 0f;
        }

        private static float Cross(Vector2 u, Vector2 v)
        {
            return u.x * v.y - u.y * v.x;
        }

        public int WallObstacles(int region)
        {
            return region >= 0 && region < _wallTo.Length ? _wallTo[region] - _wallFrom[region] : 0;
        }

        public void Push()
        {
            Shader.SetGlobalVectorArray(CleanseId, _cleanse);
            Shader.SetGlobalVector(TimingId, _timing);
            Shader.SetGlobalVector(LayoutId, new Vector4(WorldLayout.SouthZ, WorldLayout.RegionDepth, WorldLayout.RegionCount, 0f));
        }

        public static void Reset()
        {
            var idle = new Vector4[Slots];
            for (var i = 0; i < Slots; i++)
            {
                idle[i] = new Vector4(0f, 0f, Idle, 1f);
            }
            Shader.SetGlobalVectorArray(CleanseId, idle);
        }
    }
}
