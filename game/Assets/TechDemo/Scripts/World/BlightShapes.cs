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

        private static readonly Vector3[] _grid = new Vector3[(MaxColumns + 1) * (MaxRows + 1)];
        private static readonly Vector3[] _path = new Vector3[PathSize + 1];
        private static readonly float[] _radii = new float[PathSize + 1];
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

        public static float Cluster(MeshBuilder mesh, SeededRandom random, Vector3 center, float size, int seed, int detail, int living, int dead, int black, float deadShare, int pores)
        {
            mesh.Submesh(living);
            var baseRadii = new Vector3(random.Range(1f, 1.2f), random.Range(0.24f, 0.34f), random.Range(0.95f, 1.15f)) * size;
            var baseCenter = center + new Vector3(0f, -baseRadii.y * 0.2f, 0f);
            Nodule(mesh, baseCenter, baseRadii, seed, 0.24f, 0.6f, Mathf.Min(detail, 1));
            var height = baseRadii.y * 0.8f;
            var budDetail = detail >= 2 ? 0 : -1;
            var lobeDetail = Mathf.Max(-1, detail - 1);
            var small = size < 0.4f;
            var top = Buds(mesh, random, baseCenter, baseRadii, seed + 7, living, dead, black, deadShare, 0.4f, budDetail, small ? 0.4f : 0.6f);
            height = Mathf.Max(height, top - center.y);
            var lobes = Mathf.Clamp(Mathf.RoundToInt(size * 3f) + random.Range(1, 3), 2, small ? 3 : 5);
            var turn = random.Range(0f, Tau);
            var poresLeft = pores;
            for (var k = 0; k < lobes; k++)
            {
                var angle = turn + (k + random.Range(-0.3f, 0.3f)) * Tau / lobes;
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var reach = random.Range(0.2f, 0.62f) * size;
                var radius = random.Range(0.3f, 0.48f) * size;
                var share = reach / (size * 1.1f);
                var rise = Mathf.Sqrt(Mathf.Max(0f, 1f - share * share)) * baseRadii.y * 0.75f;
                var lobeCenter = center + outward * reach + Vector3.up * (rise - radius * 0.1f);
                var lobeRadii = new Vector3(radius * random.Range(0.85f, 1.15f), radius * random.Range(0.62f, 0.92f), radius * random.Range(0.85f, 1.15f));
                mesh.Submesh(Pick(random, living, dead, black, deadShare * 0.5f));
                Nodule(mesh, lobeCenter, lobeRadii, seed + 31 * (k + 1), 0.22f, 0.5f, lobeDetail);
                top = Buds(mesh, random, lobeCenter, lobeRadii, seed + 97 * (k + 1), living, dead, black, deadShare, -0.25f, budDetail, small ? 0.75f : 1f);
                height = Mathf.Max(height, top - center.y);
                if (poresLeft > 0 && k % 2 == 0)
                {
                    var between = angle + Tau / lobes * 0.5f;
                    var crevice = center + new Vector3(Mathf.Cos(between), 0f, Mathf.Sin(between)) * (reach * 0.95f) + Vector3.up * Mathf.Max(0.08f, rise * 0.55f);
                    AddPore(crevice, radius * random.Range(0.18f, 0.28f));
                    poresLeft--;
                }
            }
            mesh.Submesh(living);
            return height;
        }

        public static float Buds(MeshBuilder mesh, SeededRandom random, Vector3 center, Vector3 radii, int seed, int living, int dead, int black, float deadShare, float lowest, int detail, float share)
        {
            var lobe = Mathf.Max(radii.x, radii.z);
            var count = Mathf.Max(1, Mathf.RoundToInt(BlightBuds.Count(lobe, random.Value()) * Mathf.Clamp01(share)));
            var spin = random.Range(0f, Tau);
            var top = center.y;
            for (var i = 0; i < count; i++)
            {
                var direction = BlightBuds.Direction(i, count, lowest, spin + random.Range(-0.35f, 0.35f), random.Range(-0.08f, 0.08f));
                var ratio = BlightBuds.Ratio(i, count, random.Value());
                var bud = lobe * ratio;
                var surface = new Vector3(direction.x * radii.x, direction.y * radii.y, direction.z * radii.z) * BlightBuds.Sink(ratio);
                var budCenter = center + surface;
                mesh.Submesh(Pick(random, living, dead, black, deadShare * 0.8f + 0.06f));
                Nodule(mesh, budCenter, new Vector3(bud, bud * random.Range(0.75f, 1f), bud), seed + 13 * i, 0.2f, 0.15f, detail);
                top = Mathf.Max(top, budCenter.y + bud);
            }
            return top;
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
            mesh.Submesh(living);
            for (var t = 0; t < tongues; t++)
            {
                var x = (t + 0.5f + random.Range(-0.15f, 0.15f)) * lane - width * 0.5f;
                var reach = height * random.Range(0.6f, 1f);
                var skin = random.Range(0.13f, 0.2f);
                var tongueCenter = foot + along * x + Vector3.up * (reach * 0.42f) + normal * (skin * 0.25f);
                Nodule(mesh, tongueCenter, Oriented(along, normal, lane * random.Range(0.5f, 0.64f), reach * 0.58f, skin), seed + 101 * (t + 1), 0.34f, 1f, Mathf.Max(0, detail + 1), SkinSwell);
            }
            var columns = Mathf.Clamp(Mathf.RoundToInt(width / 0.36f), 2, 14);
            var rows = Mathf.Clamp(Mathf.RoundToInt(height / 0.32f), 2, 10);
            var cell = width / columns;
            var rise = height / rows;
            for (var r = 0; r < rows; r++)
            {
                var y01 = (r + 0.5f) / rows;
                for (var c = 0; c < columns; c++)
                {
                    var edge = Mathf.Abs((c + 0.5f) / columns * 2f - 1f);
                    var keep = BlightBuds.Climb(Mathf.Clamp01(y01 + edge * edge * 0.45f), random.Value());
                    if (random.Value() > keep)
                    {
                        continue;
                    }
                    var x = (c + 0.5f + random.Range(-0.35f, 0.35f)) * cell - width * 0.5f;
                    var y = (r + 0.5f + random.Range(-0.3f, 0.3f)) * rise;
                    var bud = Mathf.Max(cell, rise) * random.Range(0.6f, 0.9f) * Mathf.Lerp(1.1f, 0.7f, y01);
                    var depth = bud * random.Range(0.5f, 0.75f);
                    var budCenter = foot + along * x + Vector3.up * y + normal * (0.08f + depth * 0.3f);
                    mesh.Submesh(Pick(random, living, dead, black, deadShare));
                    Nodule(mesh, budCenter, Oriented(along, normal, bud, bud * random.Range(0.8f, 1.05f), depth), seed + 17 * (r * columns + c), 0.24f, 0.1f, detail);
                }
            }
            mesh.Submesh(living);
        }

        public static float Sleeve(MeshBuilder mesh, SeededRandom random, Vector3 foot, float postRadius, float height, int seed, int detail)
        {
            if (height < 0.2f)
            {
                return 0f;
            }
            var reach = height * random.Range(0.7f, 1f);
            var girth = postRadius + random.Range(0.12f, 0.18f);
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
            var position = new Vector3(start.x, 0f, start.z);
            var step = length / StrandSteps;
            var curl = random.Range(-0.25f, 0.25f);
            for (var i = 0; i <= StrandSteps; i++)
            {
                var t = (float)i / StrandSteps;
                var r = i == StrandSteps ? 0f : radius * Mathf.Pow(1f - t * 0.92f, 1.1f) * random.Range(0.85f, 1.15f);
                var lift = start.y * (1f - WorldNoise.Smoothstep(0f, 0.3f, t));
                _path[i] = new Vector3(position.x, lift + r * 0.3f, position.z);
                _radii[i] = r;
                heading = Quaternion.Euler(0f, (curl + random.Range(-0.45f, 0.45f)) * 30f, 0f) * heading;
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
            heading.y = 0f;
            if (heading.sqrMagnitude < 1e-6f)
            {
                heading = Vector3.forward;
            }
            heading.Normalize();
            if (length < 0.1f || radius < 0.004f)
            {
                return 0f;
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
            Tube(mesh, _path, _radii, TendrilSteps + 1, Mathf.Clamp(sides, 4, 12), 0.04f, length / TendrilSpan, 0f, 1f, false);
            return top - root.y;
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

        public static void Spiral(MeshBuilder mesh, SeededRandom random, Vector3 foot, float postRadius, float height, float radius)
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
                var ring = postRadius + radius * 0.7f;
                _path[i] = foot + new Vector3(Mathf.Cos(angle) * ring, t * height, Mathf.Sin(angle) * ring);
                _radii[i] = i == PathSize ? 0f : radius * (1f - t * 0.7f);
            }
            Tube(mesh, _path, _radii, PathSize + 1, 5, 0.06f, height / TendrilSpan, 0f, 0.1f, false);
        }

        private static int Pick(SeededRandom random, int living, int dead, int black, float deadShare)
        {
            var roll = random.Value();
            if (roll < deadShare)
            {
                return dead;
            }
            return roll < deadShare + 0.3f ? black : living;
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
