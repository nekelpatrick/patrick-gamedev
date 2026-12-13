using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class BlightShapes
    {
        public const float SwellSpan = 0.9f;
        public const float TendrilSpan = 6f;
        public const float SkinSwell = 0.06f;
        private const float Tau = Mathf.PI * 2f;
        private const int MaxColumns = 16;
        private const int MaxRows = 11;
        private const int StrandSteps = 9;
        private const int TendrilSteps = 12;
        private const int CordSteps = 10;
        private const int PathSize = 16;
        public const float MinFibre = 0.038f;
        public const float MaxFibre = 0.085f;
        public const int MinFibres = 2;
        public const int MaxFibres = 8;
        public const float SacCordShare = 0.22f;
        public const int CordSides = 5;
        public const float StrandThinning = 0.65f;
        public const int MaxSacs = 8;
        public const float MinSacElevation = 0.25f;
        public const float MaxSacElevation = 1.15f;
        private const float FibreShare = 0.1f;
        private const float MaxSacSwell = 0.45f;

        private static readonly SeededRandom _stream = new SeededRandom(1);
        private static readonly Vector3[] _sacAnchors = new Vector3[MaxSacs];
        private static readonly Vector3[] _sacFacings = new Vector3[MaxSacs];
        private static readonly float[] _sacSizes = new float[MaxSacs];
        private static readonly Vector3[] _grid = new Vector3[(MaxColumns + 1) * (MaxRows + 1)];
        private static readonly Vector3[] _path = new Vector3[PathSize + 1];
        private static readonly float[] _radii = new float[PathSize + 1];
        private static readonly Vector3[] _spine = new Vector3[PathSize + 1];
        private static readonly List<Vector4> _pores = new List<Vector4>(64);

        public static int PoreCount => _pores.Count;

        public static Vector4 Pore(int index)
        {
            return _pores[index];
        }

        public static void ClearPores()
        {
            _pores.Clear();
        }

        public static void AddPore(Vector3 position, float size)
        {
            _pores.Add(new Vector4(position.x, position.y, position.z, size));
        }

        public static Mesh PoreMesh(MeshBuilder mesh, Quaternion facing, string name)
        {
            mesh.Begin(1);
            var right = facing * Vector3.right;
            var up = facing * Vector3.up;
            for (var i = 0; i < _pores.Count; i++)
            {
                var pore = _pores[i];
                var center = new Vector3(pore.x, pore.y, pore.z);
                var half = pore.w * 0.5f;
                mesh.QuadUv(center - right * half - up * half, center - right * half + up * half, center + right * half + up * half, center + right * half - up * half, Vector2.zero, Vector2.one);
            }
            return mesh.ToMesh(name);
        }

        public static Color Paint(float swell, float flesh, float span, float rigid)
        {
            return new Color(Mathf.Clamp01(swell), Mathf.Clamp01(flesh), Mathf.Clamp01(span), Mathf.Clamp01(rigid));
        }

        public static void Nodule(MeshBuilder mesh, Vector3 center, Vector3 radii, int seed, float lump, float sink, int detail, float swell = -1f)
        {
            mesh.Paint(Paint(swell < 0f ? Mathf.Max(radii.x, Mathf.Max(radii.y, radii.z)) / SwellSpan : swell, 1f, 0f, 1f));
            var columns = detail >= 2 ? MaxColumns : (detail == 1 ? 11 : (detail == 0 ? 8 : 6));
            var rows = detail >= 2 ? MaxRows : (detail == 1 ? 8 : (detail == 0 ? 6 : 4));
            var stride = columns + 1;
            var floor = -radii.y * Mathf.Clamp01(sink);
            for (var j = 0; j <= rows; j++)
            {
                var polar = (float)j / rows * Mathf.PI;
                var y = Mathf.Cos(polar);
                var ring = Mathf.Sin(polar);
                for (var i = 0; i <= columns; i++)
                {
                    var azimuth = (i == columns ? 0f : (float)i / columns) * Tau;
                    var direction = new Vector3(Mathf.Cos(azimuth) * ring, y, Mathf.Sin(azimuth) * ring);
                    var point = Displace(direction, radii, seed, lump);
                    if (point.y < floor)
                    {
                        point.y = floor + (point.y - floor) * 0.1f;
                    }
                    _grid[j * stride + i] = point;
                }
            }
            var start = mesh.VertexCount;
            var girth = Tau * Mathf.Max(radii.x, radii.z);
            var meridian = Mathf.PI * radii.y;
            for (var j = 0; j <= rows; j++)
            {
                for (var i = 0; i <= columns; i++)
                {
                    var normal = GridNormal(i, j, columns, rows, stride);
                    mesh.Vertex(center + _grid[j * stride + i], normal, new Vector2((float)i / columns * girth, (float)j / rows * meridian));
                }
            }
            for (var j = 0; j < rows; j++)
            {
                for (var i = 0; i < columns; i++)
                {
                    var a = start + j * stride + i;
                    var c = a + stride;
                    mesh.Indices(a, a + 1, c + 1);
                    mesh.Indices(a, c + 1, c);
                }
            }
        }

        public static int FibreCount(float size, int detail)
        {
            return Mathf.Clamp(2 + Mathf.Clamp(detail, -1, 2) + Mathf.RoundToInt(size * 3f), MinFibres, MaxFibres);
        }

        public static float FibreRadius(float size)
        {
            return Mathf.Clamp(size * FibreShare, MinFibre, MaxFibre);
        }

        public static float SacCord(float bud)
        {
            return Mathf.Clamp(bud * SacCordShare, MinFibre, MaxFibre);
        }

        public static int SacCount(float size, int detail)
        {
            if (size < 0.4f)
            {
                return 2 + Mathf.Clamp(detail, 0, 1);
            }
            return Mathf.Clamp(3 + Mathf.RoundToInt(size * 2.5f) + Mathf.Clamp(detail, 0, 2), 3, MaxSacs);
        }

        public static Vector3 SacDirection(int index, float spin, float rise)
        {
            var azimuth = spin + index * 2.39996323f;
            var elevation = Mathf.Lerp(MinSacElevation, MaxSacElevation, Mathf.Clamp01(rise));
            var ring = Mathf.Cos(elevation);
            return new Vector3(Mathf.Cos(azimuth) * ring, Mathf.Sin(elevation), Mathf.Sin(azimuth) * ring);
        }

        public static float Cluster(MeshBuilder mesh, Vector3 center, float size, int seed, int detail, int living, int dead, int black, float deadShare, int pores)
        {
            var rng = Stream(seed);
            var small = size < 0.4f;
            var matRadii = new Vector3(size * rng.Range(0.95f, 1.15f), size * rng.Range(0.34f, 0.46f), size * rng.Range(0.85f, 1.05f));
            var matLift = matRadii.y * 0.3f;
            var matCenter = center + Vector3.up * matLift;
            BlightLumps.Begin(seed + 3, 0.4f, 0.2f);
            BlightLumps.Lobe(Vector3.zero, matRadii);
            var lobes = small ? 1 : rng.Range(2, 5);
            var turn = rng.Range(0f, Tau);
            for (var k = 0; k < lobes; k++)
            {
                var angle = turn + (k + rng.Range(-0.3f, 0.3f)) * Tau / lobes;
                var lobe = size * rng.Range(0.5f, 0.75f);
                var offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (size * rng.Range(0.35f, 0.65f)) + Vector3.up * (size * rng.Range(-0.05f, 0.12f));
                BlightLumps.Lobe(offset, new Vector3(lobe, lobe * rng.Range(0.45f, 0.7f), lobe * rng.Range(0.85f, 1.15f)));
            }
            var matSwell = Mathf.Min(size / SwellSpan, MaxSacSwell) * 0.6f;
            mesh.Submesh(rng.Value() < deadShare * 0.5f ? dead : living);
            mesh.Paint(Paint(matSwell, 1f, 0f, 1f));
            var top = BlightLumps.Sac(mesh, matCenter, -matLift, detail >= 2 && !small ? 3 : 2);
            var sacs = SacCount(size, detail);
            var spin = rng.Range(0f, Tau);
            for (var s = 0; s < sacs; s++)
            {
                var direction = SacDirection(s, spin + rng.Range(-0.3f, 0.3f), rng.Value());
                _sacAnchors[s] = matCenter + direction * BlightLumps.Radius(direction);
                _sacFacings[s] = direction;
                _sacSizes[s] = size * rng.Range(0.3f, 0.46f) * (s == 0 ? 1.25f : 1f);
            }
            mesh.Submesh(black);
            BlightFibres.Bind(mesh, rng, matCenter, -matLift, FibreCount(size, detail), FibreRadius(size), matSwell, size * 1.2f, CordSides);
            var poresLeft = pores;
            for (var s = 0; s < sacs; s++)
            {
                var bud = _sacSizes[s];
                var facing = _sacFacings[s];
                var budCenter = _sacAnchors[s] + facing * (bud * rng.Range(0.05f, 0.3f));
                var budRadii = new Vector3(bud * rng.Range(0.9f, 1.2f), bud * rng.Range(0.65f, 0.9f), bud * rng.Range(0.9f, 1.2f));
                var floor = center.y - budCenter.y;
                BlightLumps.Begin(seed + 101 * (s + 1), 0.3f, 0.14f);
                BlightLumps.Lobe(Vector3.zero, budRadii);
                BlightLumps.Lobe(new Vector3(rng.Range(-0.5f, 0.5f), rng.Range(0f, 0.3f), rng.Range(-0.5f, 0.5f)) * bud, budRadii * rng.Range(0.55f, 0.8f));
                if (rng.Value() < 0.5f)
                {
                    BlightLumps.Lobe(new Vector3(rng.Range(-0.5f, 0.5f), rng.Range(-0.1f, 0.2f), rng.Range(-0.5f, 0.5f)) * bud, budRadii * rng.Range(0.45f, 0.65f));
                }
                var budSwell = Mathf.Min(bud / SwellSpan + matSwell, MaxSacSwell);
                mesh.Submesh(rng.Value() < deadShare ? dead : living);
                mesh.Paint(Paint(budSwell, 0f, 0f, 1f));
                top = Mathf.Max(top, BlightLumps.Sac(mesh, budCenter, floor, 2));
                mesh.Submesh(black);
                BlightFibres.Bind(mesh, rng, budCenter, floor, rng.Range(1, 3), SacCord(bud), budSwell, bud * 1.5f, CordSides);
                if (poresLeft > 0 && s > 0)
                {
                    var between = (_sacAnchors[s] + _sacAnchors[s - 1]) * 0.5f;
                    AddPore(between + Vector3.up * (bud * 0.2f), bud * rng.Range(0.35f, 0.5f));
                    poresLeft--;
                }
            }
            mesh.Submesh(living);
            return top - center.y;
        }

        public static float Buds(MeshBuilder mesh, Vector3 center, Vector3 radii, int seed, int living, int dead, int black, float deadShare, float lowest, int detail, float share)
        {
            var rng = Stream(seed);
            var lobe = Mathf.Max(radii.x, radii.z);
            var count = Mathf.Max(1, Mathf.RoundToInt(BlightBuds.Count(lobe, rng.Value()) * Mathf.Clamp01(share)));
            var spin = rng.Range(0f, Tau);
            var top = center.y;
            for (var i = 0; i < count; i++)
            {
                var direction = BlightBuds.Direction(i, count, lowest, spin + rng.Range(-0.35f, 0.35f), rng.Range(-0.08f, 0.08f));
                var ratio = BlightBuds.Ratio(i, count, rng.Value());
                var bud = lobe * ratio;
                var surface = new Vector3(direction.x * radii.x, direction.y * radii.y, direction.z * radii.z) * BlightBuds.Sink(ratio);
                var budCenter = center + surface;
                var budRadii = new Vector3(bud, bud * rng.Range(0.7f, 0.95f), bud);
                BlightLumps.Begin(seed + 13 * (i + 1), 0.24f, 0.08f);
                BlightLumps.Lobe(Vector3.zero, budRadii);
                BlightLumps.Lobe(direction * (bud * 0.35f) + new Vector3(rng.Range(-0.3f, 0.3f), 0f, rng.Range(-0.3f, 0.3f)) * bud, budRadii * rng.Range(0.55f, 0.8f));
                var skin = SacSkin(rng, living, dead, black, deadShare * 0.8f + 0.06f);
                mesh.Submesh(skin);
                mesh.Paint(Paint(Mathf.Min(bud / SwellSpan, MaxSacSwell), skin == black ? 1f : 0f, 0f, 1f));
                top = Mathf.Max(top, BlightLumps.Sac(mesh, budCenter, -budRadii.y * 0.5f, 2));
            }
            mesh.Submesh(black);
            BlightLumps.Begin(seed + 7, 0f, 0f);
            BlightLumps.Lobe(Vector3.zero, radii * 1.06f);
            BlightFibres.Bind(mesh, rng, center, -center.y, Mathf.Clamp(count, 2, 4), FibreRadius(lobe * 0.9f), 0.05f, lobe * 1.2f, CordSides);
            return top;
        }

        public static float Hook(MeshBuilder mesh, SeededRandom random, Vector3 root, Vector3 heading, float length, float radius, float curl, int sides)
        {
            return BlightFibres.Hook(mesh, random, root, heading, length, radius, curl, Mathf.Clamp(sides, 4, 6));
        }

        private static SeededRandom Stream(int seed)
        {
            _stream.Reseed(seed);
            return _stream;
        }

        private static int SacSkin(SeededRandom random, int living, int dead, int black, float deadShare)
        {
            var roll = random.Value();
            if (roll < deadShare)
            {
                return dead;
            }
            return roll < deadShare + 0.15f ? black : living;
        }

        public static void Sheet(MeshBuilder mesh, SeededRandom random, Vector3 foot, Vector3 normal, float width, float height, int seed, int living, int dead, int black, float deadShare, int detail)
        {
            normal.y = 0f;
            if (normal.sqrMagnitude < 1e-6f || width < 0.1f || height < 0.1f)
            {
                return;
            }
            normal.Normalize();
            var along = new Vector3(-normal.z, 0f, normal.x);
            var tongues = Mathf.Clamp(Mathf.RoundToInt(width / 1.2f), 1, 6);
            var lane = width / tongues;
            for (var t = 0; t < tongues; t++)
            {
                var x = (t + 0.5f + random.Range(-0.15f, 0.15f)) * lane - width * 0.5f;
                var reach = height * random.Range(0.6f, 1f);
                var skin = random.Range(0.13f, 0.2f);
                var tongueCenter = foot + along * x + Vector3.up * (reach * 0.42f) + normal * (skin * 0.25f);
                var radii = Oriented(along, normal, lane * random.Range(0.5f, 0.64f), reach * 0.58f, skin);
                mesh.Submesh(living);
                Nodule(mesh, tongueCenter, radii, seed + 101 * (t + 1), 0.34f, 1f, Mathf.Max(0, detail + 1), SkinSwell);
                mesh.Submesh(black);
                BlightLumps.Begin(seed + 7 * (t + 1), 0f, 0f);
                BlightLumps.Lobe(Vector3.zero, radii * 1.08f);
                BlightFibres.Bind(mesh, random, tongueCenter, -reach * 0.42f, Mathf.Clamp(Mathf.RoundToInt(lane / 0.5f), 1, 3), MinFibre, SkinSwell, 0.5f, CordSides);
            }
            var sacs = Mathf.Clamp(Mathf.RoundToInt(width * height * 0.7f) + 1, 1, 7);
            for (var s = 0; s < sacs; s++)
            {
                var y01 = random.Value();
                y01 *= y01 * 0.85f;
                if (random.Value() > BlightBuds.Climb(y01, random.Value()))
                {
                    continue;
                }
                var x = random.Range(-0.45f, 0.45f) * width;
                var bud = random.Range(0.14f, 0.26f) * Mathf.Lerp(1.15f, 0.7f, y01);
                var depth = bud * random.Range(0.55f, 0.8f);
                var rise = y01 * height + bud * 0.6f;
                var center = foot + along * x + Vector3.up * rise + normal * (0.08f + depth * 0.5f);
                var radii = Oriented(along, normal, bud, bud * random.Range(0.8f, 1.05f), depth);
                BoundSac(mesh, random, center, radii, -rise, seed + 17 * (s + 1), SacSkin(random, living, dead, black, deadShare), black, detail >= 0 ? 2 : 1, 2);
            }
            mesh.Submesh(living);
        }

        public static float BoundSac(MeshBuilder mesh, SeededRandom random, Vector3 center, Vector3 radii, float floor, int seed, int skin, int black, int level, int fibres)
        {
            BlightLumps.Begin(seed, 0.26f, 0.09f);
            BlightLumps.Lobe(Vector3.zero, radii);
            var size = Mathf.Max(radii.x, radii.z);
            BlightLumps.Lobe(new Vector3(random.Range(-0.45f, 0.45f), random.Range(0f, 0.35f), random.Range(-0.45f, 0.45f)) * size, radii * random.Range(0.55f, 0.8f));
            var swell = Mathf.Min(size / SwellSpan, MaxSacSwell);
            mesh.Submesh(skin);
            mesh.Paint(Paint(swell, skin == black ? 1f : 0f, 0f, 1f));
            var top = BlightLumps.Sac(mesh, center, floor, level);
            mesh.Submesh(black);
            BlightFibres.Bind(mesh, random, center, floor, fibres, SacCord(size), swell, size * 1.3f, CordSides);
            return top;
        }

        public static float Sleeve(MeshBuilder mesh, SeededRandom random, Vector3 foot, float postRadius, float height, int seed, int detail, out float girth)
        {
            girth = postRadius;
            if (height < 0.2f)
            {
                return 0f;
            }
            var reach = height * random.Range(0.7f, 1f);
            girth = postRadius + random.Range(0.12f, 0.18f);
            Nodule(mesh, foot + Vector3.up * (reach * 0.4f), new Vector3(girth * random.Range(0.95f, 1.1f), reach * 0.56f, girth * random.Range(0.95f, 1.1f)), seed, 0.34f, 1f, detail, SkinSwell);
            if (reach > 1.1f)
            {
                var upper = postRadius + random.Range(0.06f, 0.11f);
                Nodule(mesh, foot + Vector3.up * (reach * 0.86f), new Vector3(upper, reach * 0.26f, upper), seed + 7, 0.3f, 1f, Mathf.Max(-1, detail - 1), SkinSwell);
            }
            return reach;
        }

        private static Vector3 Oriented(Vector3 along, Vector3 normal, float alongRadius, float upRadius, float outRadius)
        {
            var x = Mathf.Abs(along.x) * alongRadius + Mathf.Abs(normal.x) * outRadius;
            var z = Mathf.Abs(along.z) * alongRadius + Mathf.Abs(normal.z) * outRadius;
            return new Vector3(Mathf.Max(x, 0.01f), upRadius, Mathf.Max(z, 0.01f));
        }

        public static void Strand(MeshBuilder mesh, SeededRandom random, Vector3 start, Vector3 heading, float length, float radius, int sides)
        {
            heading.y = 0f;
            if (heading.sqrMagnitude < 1e-6f || length < 0.2f || radius < 0.01f)
            {
                return;
            }
            heading.Normalize();
            radius *= StrandThinning;
            var position = new Vector3(start.x, 0f, start.z);
            var step = length / StrandSteps;
            var curl = random.Range(-0.3f, 0.3f);
            for (var i = 0; i <= StrandSteps; i++)
            {
                var t = (float)i / StrandSteps;
                var r = i == StrandSteps ? 0f : radius * Mathf.Pow(1f - t * 0.92f, 1.4f) * random.Range(0.85f, 1.15f);
                var lift = start.y * (1f - WorldNoise.Smoothstep(0f, 0.14f, t));
                _path[i] = new Vector3(position.x, lift + r * 0.3f, position.z);
                _radii[i] = r;
                heading = Quaternion.Euler(0f, (curl + random.Range(-0.6f, 0.6f)) * 30f, 0f) * heading;
                position += heading * step;
            }
            Tube(mesh, _path, _radii, StrandSteps + 1, Mathf.Clamp(sides, 4, 10), 0.08f, length / TendrilSpan, 0f, 0.45f, false);
        }

        public static int Roots(MeshBuilder mesh, SeededRandom random, Vector3 root, Vector3 heading, float length, float radius, int forks)
        {
            heading.y = 0f;
            if (heading.sqrMagnitude < 1e-6f || length < 0.4f || radius < 0.01f)
            {
                return 0;
            }
            heading.Normalize();
            Strand(mesh, random, root, heading, length, radius, 5);
            var count = Mathf.Clamp(forks, 0, 3);
            var fork0 = Vector3.zero;
            var fork1 = Vector3.zero;
            var fork2 = Vector3.zero;
            var way0 = heading;
            var way1 = heading;
            var way2 = heading;
            for (var f = 0; f < count; f++)
            {
                var at = Mathf.Clamp(Mathf.RoundToInt(random.Range(0.25f, 0.7f) * StrandSteps), 1, StrandSteps - 1);
                var along = _path[at + 1] - _path[at];
                along.y = 0f;
                if (along.sqrMagnitude < 1e-6f)
                {
                    along = heading;
                }
                var side = (f % 2 == 0 ? 1f : -1f) * random.Range(28f, 58f);
                var way = Quaternion.Euler(0f, side, 0f) * along.normalized;
                var start = _path[at];
                if (f == 0)
                {
                    fork0 = start;
                    way0 = way;
                }
                else if (f == 1)
                {
                    fork1 = start;
                    way1 = way;
                }
                else
                {
                    fork2 = start;
                    way2 = way;
                }
            }
            for (var f = 0; f < count; f++)
            {
                var start = f == 0 ? fork0 : (f == 1 ? fork1 : fork2);
                var way = f == 0 ? way0 : (f == 1 ? way1 : way2);
                Strand(mesh, random, start, way, length * random.Range(0.35f, 0.6f), radius * 0.62f, 4);
            }
            return count + 1;
        }

        public static float Tendril(MeshBuilder mesh, SeededRandom random, Vector3 root, Vector3 heading, float length, float radius, float curl, int sides)
        {
            if (!TendrilPath(random, root, heading, length, radius, curl, out var top))
            {
                return 0f;
            }
            Tube(mesh, _path, _radii, TendrilSteps + 1, Mathf.Clamp(sides, 4, 12), 0.04f, length / TendrilSpan, 0f, 1f, false);
            return top;
        }

        private static bool TendrilPath(SeededRandom random, Vector3 root, Vector3 heading, float length, float radius, float curl, out float rise)
        {
            rise = 0f;
            heading.y = 0f;
            if (heading.sqrMagnitude < 1e-6f)
            {
                heading = Vector3.forward;
            }
            heading.Normalize();
            if (length < 0.1f || radius < 0.004f)
            {
                return false;
            }
            var axis = Vector3.Cross(Vector3.up, heading).normalized;
            var lean = random.Range(0.12f, 0.42f);
            var direction = (Vector3.up * (1f - lean) + heading * lean).normalized;
            var step = length / TendrilSteps;
            var twist = random.Range(-18f, 18f) / TendrilSteps;
            var wobble = random.Range(0f, 10f);
            var weightSum = 0f;
            for (var i = 0; i < TendrilSteps; i++)
            {
                var mid = (i + 0.5f) / TendrilSteps;
                weightSum += 0.25f + 2.2f * mid * mid;
            }
            var position = root;
            var top = root.y;
            for (var i = 0; i <= TendrilSteps; i++)
            {
                var t = (float)i / TendrilSteps;
                var bulge = 1f + 0.18f * Mathf.Sin(t * 13f + wobble) * (1f - t);
                _path[i] = position;
                _radii[i] = i == TendrilSteps ? 0f : radius * Mathf.Pow(1f - t, 0.72f) * bulge;
                top = Mathf.Max(top, position.y);
                if (i == TendrilSteps)
                {
                    break;
                }
                var middle = (i + 0.5f) / TendrilSteps;
                var turn = curl * (0.25f + 2.2f * middle * middle) / weightSum;
                direction = Quaternion.AngleAxis(turn, axis) * direction;
                var spin = Quaternion.AngleAxis(twist + Mathf.Sin(middle * 7f + wobble) * 5f, Vector3.up);
                direction = spin * direction;
                axis = spin * axis;
                position += direction * step;
            }
            rise = top - root.y;
            return true;
        }

        public static float Bundle(MeshBuilder mesh, SeededRandom random, Vector3 root, Vector3 heading, float length, float radius, float curl, int strands, int sides)
        {
            var count = Mathf.Clamp(strands, 2, 5);
            var spread = radius * 0.62f;
            var strand = radius * BundleStrandShare(count);
            if (!TendrilPath(random, root, heading, length, spread, curl, out var top))
            {
                return 0f;
            }
            for (var i = 0; i <= TendrilSteps; i++)
            {
                _spine[i] = _path[i];
            }
            var turns = random.Range(1.3f, 2.4f) * (random.Value() < 0.5f ? -1f : 1f);
            var phase = random.Range(0f, Tau);
            var wobble = random.Range(0f, 10f);
            var right = Vector3.zero;
            for (var k = 0; k < count; k++)
            {
                for (var i = 0; i <= TendrilSteps; i++)
                {
                    var t = (float)i / TendrilSteps;
                    var tangent = _spine[Mathf.Min(TendrilSteps, i + 1)] - _spine[Mathf.Max(0, i - 1)];
                    tangent = tangent.sqrMagnitude > 1e-10f ? tangent.normalized : Vector3.up;
                    if (i == 0)
                    {
                        right = Vector3.Cross(Vector3.up, tangent);
                        if (right.sqrMagnitude < 1e-6f)
                        {
                            right = Vector3.right;
                        }
                    }
                    right -= tangent * Vector3.Dot(right, tangent);
                    right = right.sqrMagnitude > 1e-8f ? right.normalized : Vector3.right;
                    var up = Vector3.Cross(tangent, right);
                    var angle = phase + Tau * k / count + t * turns * Tau;
                    var reach = spread * Mathf.Pow(1f - t, 0.72f);
                    _path[i] = _spine[i] + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * reach;
                    var bulge = 1f + 0.2f * Mathf.Sin(t * 11f + wobble + k * 2.1f);
                    _radii[i] = i == TendrilSteps ? 0f : strand * Mathf.Pow(1f - t, 0.6f) * bulge;
                }
                Tube(mesh, _path, _radii, TendrilSteps + 1, Mathf.Clamp(sides, 4, 12), 0.04f, length / TendrilSpan, 0f, 1f, false);
            }
            return top;
        }

        public static float BundleStrandShare(int strands)
        {
            return Mathf.Clamp(strands, 2, 5) <= 2 ? 0.62f : 0.52f;
        }

        public static void Cord(MeshBuilder mesh, SeededRandom random, Vector3 from, Vector3 to, float radius, float sag, int sides)
        {
            var span = to - from;
            var length = span.magnitude;
            if (length < 0.2f || radius < 0.005f)
            {
                return;
            }
            var side = Vector3.Cross(Vector3.up, span / length);
            if (side.sqrMagnitude < 1e-6f)
            {
                side = Vector3.right;
            }
            side.Normalize();
            var wobble = random.Range(0f, 10f);
            var drift = random.Range(-0.3f, 0.3f);
            for (var i = 0; i <= CordSteps; i++)
            {
                var t = (float)i / CordSteps;
                var hang = 4f * t * (1f - t);
                _path[i] = Vector3.Lerp(from, to, t) + Vector3.down * (sag * hang) + side * (drift * hang + Mathf.Sin(t * 9f + wobble) * radius * 0.6f);
                _radii[i] = radius * (0.72f + 0.4f * Mathf.Abs(Mathf.Sin(t * 8.5f + wobble))) * (1f - 0.25f * Mathf.Abs(t - 0.5f));
            }
            Tube(mesh, _path, _radii, CordSteps + 1, Mathf.Clamp(sides, 4, 10), 0.1f, length / TendrilSpan, 0f, 0.55f, true);
        }

        public static void Vine(MeshBuilder mesh, SeededRandom random, Vector3 foot, Vector3 normal, Vector3 along, float height, float radius)
        {
            if (height < 0.2f || radius < 0.005f)
            {
                return;
            }
            var wobble = random.Range(0f, 10f);
            var drift = random.Range(-0.35f, 0.35f) * height;
            for (var i = 0; i <= PathSize; i++)
            {
                var t = (float)i / PathSize;
                var side = drift * t + Mathf.Sin(t * 7f + wobble) * 0.12f;
                var hug = radius * 0.6f + Mathf.Abs(Mathf.Sin(t * 11f + wobble)) * radius * 0.5f;
                _path[i] = foot + Vector3.up * (t * height) + along * side + normal * hug;
                _radii[i] = i == PathSize ? 0f : radius * (1f - t * 0.75f) * (0.8f + 0.4f * Mathf.Abs(Mathf.Sin(t * 9f + wobble)));
            }
            Tube(mesh, _path, _radii, PathSize + 1, 5, 0.06f, height / TendrilSpan, 0f, 0.12f, false);
        }

        public static float SpiralRing(float postRadius, float radius, float girth, float sleeve, float height)
        {
            var ring = postRadius + radius * 0.7f;
            if (sleeve <= 0.01f || girth <= postRadius)
            {
                return ring;
            }
            var v = (height - sleeve * 0.4f) / (sleeve * 0.56f);
            var bulge = Mathf.Sqrt(Mathf.Max(0f, 1f - v * v));
            return Mathf.Max(ring, postRadius + (girth - postRadius) * bulge * 1.1f + radius * 0.6f);
        }

        public static void Spiral(MeshBuilder mesh, SeededRandom random, Vector3 foot, float postRadius, float height, float radius, float girth, float sleeve)
        {
            if (height < 0.2f || radius < 0.005f)
            {
                return;
            }
            var turns = random.Range(0.6f, 1.4f) * Mathf.Max(0.5f, height / 1.6f);
            var start = random.Range(0f, Tau);
            var direction = random.Value() < 0.5f ? -1f : 1f;
            for (var i = 0; i <= PathSize; i++)
            {
                var t = (float)i / PathSize;
                var angle = start + direction * turns * Tau * t;
                var ring = SpiralRing(postRadius, radius, girth, sleeve, t * height);
                _path[i] = foot + new Vector3(Mathf.Cos(angle) * ring, t * height, Mathf.Sin(angle) * ring);
                _radii[i] = i == PathSize ? 0f : radius * (1f - t * 0.7f);
            }
            Tube(mesh, _path, _radii, PathSize + 1, 5, 0.06f, height / TendrilSpan, 0f, 0.1f, false);
        }

        private static Vector3 Displace(Vector3 direction, Vector3 radii, int seed, float lump)
        {
            var broad = WorldNoise.Field(direction * 1.35f, seed) - 0.5f;
            var fine = WorldNoise.Field(direction * 3.2f + new Vector3(4.1f, 2.3f, 7.7f), seed + 29) - 0.5f;
            var scale = 1f + lump * (broad * 2.4f + fine * 1.3f);
            return new Vector3(direction.x * radii.x, direction.y * radii.y, direction.z * radii.z) * scale;
        }

        private static Vector3 GridNormal(int i, int j, int columns, int rows, int stride)
        {
            var left = i == 0 ? columns - 1 : i - 1;
            var right = i == columns ? 1 : i + 1;
            var up = Mathf.Max(0, j - 1);
            var down = Mathf.Min(rows, j + 1);
            var across = _grid[j * stride + right] - _grid[j * stride + left];
            var along = _grid[down * stride + i] - _grid[up * stride + i];
            var normal = Vector3.Cross(across, along);
            if (normal.sqrMagnitude < 1e-10f)
            {
                var point = _grid[j * stride + i];
                return point.sqrMagnitude > 1e-10f ? point.normalized : Vector3.up;
            }
            return normal.normalized;
        }

        private static void Tube(MeshBuilder mesh, Vector3[] points, float[] radii, int count, int sides, float swell, float span, float flexFrom, float flexTo, bool belly)
        {
            var start = mesh.VertexCount;
            var stride = sides + 1;
            var right = Vector3.zero;
            var along = 0f;
            var total = 0f;
            for (var i = 1; i < count; i++)
            {
                total += (points[i] - points[i - 1]).magnitude;
            }
            total = Mathf.Max(total, 1e-4f);
            var scale = Mathf.Max(mesh.UvScale, 1e-4f);
            for (var i = 0; i < count; i++)
            {
                var tangent = points[Mathf.Min(count - 1, i + 1)] - points[Mathf.Max(0, i - 1)];
                tangent = tangent.sqrMagnitude > 1e-10f ? tangent.normalized : Vector3.forward;
                if (i == 0)
                {
                    right = Vector3.Cross(Vector3.up, tangent);
                    if (right.sqrMagnitude < 1e-6f)
                    {
                        right = Vector3.right;
                    }
                }
                right -= tangent * Vector3.Dot(right, tangent);
                right = right.sqrMagnitude > 1e-8f ? right.normalized : Vector3.right;
                var up = Vector3.Cross(tangent, right);
                if (i > 0)
                {
                    along += (points[i] - points[i - 1]).magnitude;
                }
                var t = along / total;
                var bend = belly ? Mathf.Sin(t * Mathf.PI) : Mathf.Pow(t, 1.3f);
                var flex = Mathf.Lerp(flexFrom, flexTo, bend);
                mesh.Paint(Paint(swell, 1f, span, 1f - flex));
                var girth = Tau * Mathf.Max(radii[i], 0.02f);
                for (var k = 0; k <= sides; k++)
                {
                    var angle = (k == sides ? 0f : (float)k / sides) * Tau;
                    var radial = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    mesh.Vertex(points[i] + radial * radii[i], radial, new Vector2((float)k / sides * girth, along / scale));
                }
            }
            for (var i = 0; i < count - 1; i++)
            {
                for (var k = 0; k < sides; k++)
                {
                    var a = start + i * stride + k;
                    var c = a + stride;
                    mesh.Indices(a, a + 1, c + 1);
                    mesh.Indices(a, c + 1, c);
                }
            }
        }
    }
}
