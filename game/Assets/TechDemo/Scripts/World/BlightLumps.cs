using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public static class BlightLumps
    {
        public const int MaxLobes = 6;
        public const int MaxLevel = 3;
        public const float Inside = 0.85f;
        public const float CreaseDepth = 0.09f;
        public const float CreaseWidth = 0.07f;
        public const float CoarseFrequency = 2.2f;
        public const float FineFrequency = 5.4f;
        private const float BillowGain = 3.3f;
        private const float FloorSquash = 0.12f;

        private static readonly int[] _icosahedron =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        private static readonly Vector3[][] _points = new Vector3[MaxLevel + 1][];
        private static readonly int[][] _faces = new int[MaxLevel + 1][];
        private static readonly Vector3[] _lobeCenters = new Vector3[MaxLobes];
        private static readonly Vector3[] _lobeRadii = new Vector3[MaxLobes];
        private static readonly Vector3[] _positions;
        private static readonly Vector3[] _normals;
        private static int _lobes;
        private static int _seed;
        private static float _coarse;
        private static float _fine;

        static BlightLumps()
        {
            BuildSpheres();
            _positions = new Vector3[_points[MaxLevel].Length];
            _normals = new Vector3[_points[MaxLevel].Length];
        }

        public static int LobeCount => _lobes;

        public static int PointCount(int level)
        {
            return _points[Mathf.Clamp(level, 0, MaxLevel)].Length;
        }

        public static int FaceCount(int level)
        {
            return _faces[Mathf.Clamp(level, 0, MaxLevel)].Length / 3;
        }

        public static Vector3 Point(int level, int index)
        {
            return _points[Mathf.Clamp(level, 0, MaxLevel)][index];
        }

        public static int Corner(int level, int face, int corner)
        {
            return _faces[Mathf.Clamp(level, 0, MaxLevel)][face * 3 + corner];
        }

        public static void Begin(int seed, float coarse, float fine)
        {
            _lobes = 0;
            _seed = seed;
            _coarse = Mathf.Max(0f, coarse);
            _fine = Mathf.Max(0f, fine);
        }

        public static Vector3 Lobe(Vector3 center, Vector3 radii)
        {
            radii = Vector3.Max(radii, new Vector3(0.01f, 0.01f, 0.01f));
            if (_lobes >= MaxLobes)
            {
                return center;
            }
            var inside = new Vector3(center.x / radii.x, center.y / radii.y, center.z / radii.z).magnitude;
            if (inside > Inside)
            {
                center *= Inside / inside;
            }
            _lobeCenters[_lobes] = center;
            _lobeRadii[_lobes] = radii;
            _lobes++;
            return center;
        }

        public static float Reach(Vector3 direction, Vector3 center, Vector3 radii)
        {
            var q = new Vector3(direction.x / radii.x, direction.y / radii.y, direction.z / radii.z);
            var m = new Vector3(-center.x / radii.x, -center.y / radii.y, -center.z / radii.z);
            var a = Vector3.Dot(q, q);
            if (a < 1e-12f)
            {
                return 0f;
            }
            var b = Vector3.Dot(q, m);
            var c = Vector3.Dot(m, m) - 1f;
            var disc = b * b - a * c;
            if (disc <= 0f)
            {
                return 0f;
            }
            return Mathf.Max(0f, (-b + Mathf.Sqrt(disc)) / a);
        }

        public static float Hull(Vector3 direction)
        {
            var best = 0f;
            var second = 0f;
            for (var i = 0; i < _lobes; i++)
            {
                var t = Reach(direction, _lobeCenters[i], _lobeRadii[i]);
                if (t > best)
                {
                    second = best;
                    best = t;
                }
                else if (t > second)
                {
                    second = t;
                }
            }
            if (second <= 0f)
            {
                return best;
            }
            var gap = (best - second) / (best * CreaseWidth);
            return best * (1f - CreaseDepth * Mathf.Exp(-gap * gap));
        }

        public static float Billow(Vector3 direction, int seed, float frequency)
        {
            var n = (WorldNoise.Field(direction * frequency, seed) - 0.5f) * BillowGain;
            return Mathf.Min(1f, Mathf.Abs(n));
        }

        public static float Radius(Vector3 direction)
        {
            var hull = Hull(direction);
            var bumps = 1f;
            if (_coarse > 0f)
            {
                bumps += _coarse * (Billow(direction, _seed, CoarseFrequency) - 0.5f);
            }
            if (_fine > 0f)
            {
                bumps += _fine * (Billow(direction, _seed + 41, FineFrequency) - 0.5f);
            }
            return hull * bumps;
        }

        public static float Sac(MeshBuilder mesh, Vector3 center, float floor, int level)
        {
            level = Mathf.Clamp(level, 0, MaxLevel);
            var points = _points[level];
            var faces = _faces[level];
            var top = float.MinValue;
            for (var v = 0; v < points.Length; v++)
            {
                var d = points[v];
                var p = d * Radius(d);
                if (p.y < floor)
                {
                    p.y = floor + (p.y - floor) * FloorSquash;
                }
                _positions[v] = p;
                _normals[v] = Vector3.zero;
                top = Mathf.Max(top, p.y);
            }
            for (var f = 0; f < faces.Length; f += 3)
            {
                var a = faces[f];
                var b = faces[f + 1];
                var c = faces[f + 2];
                var n = Vector3.Cross(_positions[b] - _positions[a], _positions[c] - _positions[a]);
                _normals[a] += n;
                _normals[b] += n;
                _normals[c] += n;
            }
            var start = mesh.VertexCount;
            for (var v = 0; v < points.Length; v++)
            {
                var n = _normals[v];
                n = n.sqrMagnitude > 1e-14f ? n.normalized : points[v];
                var p = _positions[v];
                mesh.Vertex(center + p, n, new Vector2(p.x + p.z * 0.5f, p.y + p.z * 0.5f));
            }
            for (var f = 0; f < faces.Length; f += 3)
            {
                mesh.Indices(start + faces[f], start + faces[f + 1], start + faces[f + 2]);
            }
            return center.y + top;
        }

        private static void BuildSpheres()
        {
            var t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var points = new List<Vector3>(_icosahedron.Length)
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f), new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t), new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f)
            };
            for (var i = 0; i < points.Count; i++)
            {
                points[i] = points[i].normalized;
            }
            var faces = new List<int>(_icosahedron);
            Store(0, points, faces);
            var cache = new Dictionary<long, int>();
            for (var level = 1; level <= MaxLevel; level++)
            {
                cache.Clear();
                var next = new List<int>(faces.Count * 4);
                for (var f = 0; f < faces.Count; f += 3)
                {
                    var a = faces[f];
                    var b = faces[f + 1];
                    var c = faces[f + 2];
                    var ab = Midpoint(points, cache, a, b);
                    var bc = Midpoint(points, cache, b, c);
                    var ca = Midpoint(points, cache, c, a);
                    next.Add(a);
                    next.Add(ab);
                    next.Add(ca);
                    next.Add(b);
                    next.Add(bc);
                    next.Add(ab);
                    next.Add(c);
                    next.Add(ca);
                    next.Add(bc);
                    next.Add(ab);
                    next.Add(bc);
                    next.Add(ca);
                }
                faces = next;
                Store(level, points, faces);
            }
        }

        private static void Store(int level, List<Vector3> points, List<int> faces)
        {
            _points[level] = points.ToArray();
            var oriented = faces.ToArray();
            for (var f = 0; f < oriented.Length; f += 3)
            {
                var a = points[oriented[f]];
                var b = points[oriented[f + 1]];
                var c = points[oriented[f + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                {
                    var swap = oriented[f + 1];
                    oriented[f + 1] = oriented[f + 2];
                    oriented[f + 2] = swap;
                }
            }
            _faces[level] = oriented;
        }

        private static int Midpoint(List<Vector3> points, Dictionary<long, int> cache, int a, int b)
        {
            var low = Mathf.Min(a, b);
            var high = Mathf.Max(a, b);
            var key = ((long)low << 32) | (uint)high;
            if (cache.TryGetValue(key, out var index))
            {
                return index;
            }
            index = points.Count;
            points.Add(((points[a] + points[b]) * 0.5f).normalized);
            cache.Add(key, index);
            return index;
        }
    }
}
