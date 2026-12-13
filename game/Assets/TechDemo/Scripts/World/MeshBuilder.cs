using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class MeshBuilder
    {
        private const int MaxSubmeshes = 4;
        private const float Tau = Mathf.PI * 2f;

        private static readonly Vector3[] _ico = BuildIco();

        private static readonly int[] _icoFaces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        private readonly List<Vector3> _vertices = new List<Vector3>(8192);
        private readonly List<Vector3> _normals = new List<Vector3>(8192);
        private readonly List<Vector2> _uvs = new List<Vector2>(8192);
        private readonly List<Color> _colors = new List<Color>(8192);
        private readonly List<int>[] _indices = new List<int>[MaxSubmeshes];
        private readonly Vector3[] _ringA = new Vector3[64];
        private readonly Vector3[] _ringB = new Vector3[64];
        private int _submesh;
        private int _submeshCount = 1;
        private float _uvScale = 0.5f;
        private Vector2 _uvOffset;
        private Matrix4x4 _matrix = Matrix4x4.identity;
        private Color _color = Color.white;

        public MeshBuilder()
        {
            for (var i = 0; i < MaxSubmeshes; i++)
            {
                _indices[i] = new List<int>(16384);
            }
        }

        public int VertexCount => _vertices.Count;

        public float UvScale => _uvScale;

        public List<Object> Sink { get; set; }

        public void Begin(int submeshCount)
        {
            _vertices.Clear();
            _normals.Clear();
            _uvs.Clear();
            _colors.Clear();
            for (var i = 0; i < MaxSubmeshes; i++)
            {
                _indices[i].Clear();
            }
            _submeshCount = Mathf.Clamp(submeshCount, 1, MaxSubmeshes);
            _submesh = 0;
            _uvScale = 0.5f;
            _uvOffset = Vector2.zero;
            _matrix = Matrix4x4.identity;
            _color = Color.white;
        }

        public void Submesh(int index)
        {
            _submesh = Mathf.Clamp(index, 0, _submeshCount - 1);
        }

        public void Paint(Color color)
        {
            _color = color;
        }

        public int Vertex(Vector3 local, Vector3 localNormal, Vector2 uvMeters)
        {
            var index = _vertices.Count;
            AddExplicit(local, localNormal, uvMeters);
            return index;
        }

        public void Indices(int a, int b, int c)
        {
            var list = _indices[_submesh];
            list.Add(a);
            list.Add(b);
            list.Add(c);
        }

        public void QuadUv(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvMin, Vector2 uvMax)
        {
            var n = Vector3.Cross(c - a, d - b);
            if (n.sqrMagnitude < 1e-12f)
            {
                return;
            }
            n.Normalize();
            var start = _vertices.Count;
            AddFixed(a, n, uvMin);
            AddFixed(b, n, new Vector2(uvMin.x, uvMax.y));
            AddFixed(c, n, uvMax);
            AddFixed(d, n, new Vector2(uvMax.x, uvMin.y));
            var list = _indices[_submesh];
            list.Add(start);
            list.Add(start + 1);
            list.Add(start + 2);
            list.Add(start);
            list.Add(start + 2);
            list.Add(start + 3);
        }

        public void Tube(Vector3[] points, float[] radii, int count, int sides, float phase, bool baseCap)
        {
            if (count < 2)
            {
                return;
            }
            sides = Mathf.Clamp(sides, 3, 32);
            var tangent = PathDirection(points, 0, count);
            Frame(tangent, out var right, out _);
            FillRing(_ringA, points[0], tangent, right, radii[0], sides, phase);
            if (baseCap && radii[0] > 0.0005f)
            {
                for (var k = 0; k < sides; k++)
                {
                    Triangle(points[0], _ringA[k], _ringA[(k + 1) % sides]);
                }
            }
            for (var i = 1; i < count; i++)
            {
                tangent = PathDirection(points, i, count);
                right -= tangent * Vector3.Dot(right, tangent);
                if (right.sqrMagnitude < 1e-8f)
                {
                    Frame(tangent, out right, out _);
                }
                else
                {
                    right.Normalize();
                }
                if (radii[i] <= 0.0005f)
                {
                    for (var k = 0; k < sides; k++)
                    {
                        Triangle(_ringA[k], points[i], _ringA[(k + 1) % sides]);
                    }
                    return;
                }
                FillRing(_ringB, points[i], tangent, right, radii[i], sides, phase);
                for (var k = 0; k < sides; k++)
                {
                    var n = (k + 1) % sides;
                    Quad(_ringA[k], _ringB[k], _ringB[n], _ringA[n]);
                }
                for (var k = 0; k < sides; k++)
                {
                    _ringA[k] = _ringB[k];
                }
            }
        }

        public void Tile(float meters)
        {
            _uvScale = 1f / Mathf.Max(0.05f, meters);
        }

        public void Offset(Vector2 offset)
        {
            _uvOffset = offset;
        }

        public void Place(Vector3 position, Quaternion rotation)
        {
            _matrix = Matrix4x4.TRS(position, rotation, Vector3.one);
        }

        public void Place(Vector3 position)
        {
            _matrix = Matrix4x4.Translate(position);
        }

        public Vector3 Placed(Vector3 local)
        {
            return _matrix.MultiplyPoint3x4(local);
        }

        public Vector3 PlacedDirection(Vector3 local)
        {
            return _matrix.MultiplyVector(local);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var n = Vector3.Cross(c - a, d - b);
            if (n.sqrMagnitude < 1e-12f)
            {
                return;
            }
            n.Normalize();
            var start = _vertices.Count;
            AddProjected(a, n);
            AddProjected(b, n);
            AddProjected(c, n);
            AddProjected(d, n);
            var list = _indices[_submesh];
            list.Add(start);
            list.Add(start + 1);
            list.Add(start + 2);
            list.Add(start);
            list.Add(start + 2);
            list.Add(start + 3);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f)
            {
                return;
            }
            n.Normalize();
            var start = _vertices.Count;
            AddProjected(a, n);
            AddProjected(b, n);
            AddProjected(c, n);
            var list = _indices[_submesh];
            list.Add(start);
            list.Add(start + 1);
            list.Add(start + 2);
        }

        public void Hexa(Vector3 b0, Vector3 b1, Vector3 b2, Vector3 b3, Vector3 t0, Vector3 t1, Vector3 t2, Vector3 t3, bool bottom)
        {
            Quad(b0, t0, t1, b1);
            Quad(b2, t2, t3, b3);
            Quad(b3, t3, t0, b0);
            Quad(b1, t1, t2, b2);
            Quad(t0, t3, t2, t1);
            if (bottom)
            {
                Quad(b1, b2, b3, b0);
            }
        }

        public void Box(Vector3 center, Vector3 size, bool bottom)
        {
            var h = size * 0.5f;
            Hexa(
                center + new Vector3(-h.x, -h.y, -h.z),
                center + new Vector3(h.x, -h.y, -h.z),
                center + new Vector3(h.x, -h.y, h.z),
                center + new Vector3(-h.x, -h.y, h.z),
                center + new Vector3(-h.x, h.y, -h.z),
                center + new Vector3(h.x, h.y, -h.z),
                center + new Vector3(h.x, h.y, h.z),
                center + new Vector3(-h.x, h.y, h.z),
                bottom);
        }

        public void Slope(Vector3 baseCenter, float width, float depth, float frontHeight, float backHeight)
        {
            var x = width * 0.5f;
            var z = depth * 0.5f;
            Hexa(
                baseCenter + new Vector3(-x, 0f, -z),
                baseCenter + new Vector3(x, 0f, -z),
                baseCenter + new Vector3(x, 0f, z),
                baseCenter + new Vector3(-x, 0f, z),
                baseCenter + new Vector3(-x, frontHeight, -z),
                baseCenter + new Vector3(x, frontHeight, -z),
                baseCenter + new Vector3(x, backHeight, z),
                baseCenter + new Vector3(-x, backHeight, z),
                false);
        }

        public void Beam(Vector3 from, Vector3 to, float widthFrom, float widthTo)
        {
            var axis = to - from;
            var length = axis.magnitude;
            if (length < 1e-4f)
            {
                return;
            }
            var up = axis / length;
            Frame(up, out var right, out var forward);
            var a = widthFrom * 0.5f;
            var b = widthTo * 0.5f;
            Hexa(
                from - right * a - forward * a,
                from + right * a - forward * a,
                from + right * a + forward * a,
                from - right * a + forward * a,
                to - right * b - forward * b,
                to + right * b - forward * b,
                to + right * b + forward * b,
                to - right * b + forward * b,
                true);
        }

        public void Spike(Vector3 basePosition, Vector3 direction, float length, float baseRadius, float tipRadius, int sides, float phase, bool baseCap)
        {
            if (length < 1e-4f || direction.sqrMagnitude < 1e-8f)
            {
                return;
            }
            sides = Mathf.Clamp(sides, 3, 32);
            var up = direction.normalized;
            Frame(up, out var right, out var forward);
            var tip = basePosition + up * length;
            for (var k = 0; k < sides; k++)
            {
                var angle = phase + k * Tau / sides;
                var radial = right * Mathf.Cos(angle) + forward * Mathf.Sin(angle);
                _ringA[k] = basePosition + radial * baseRadius;
                _ringB[k] = tip + radial * tipRadius;
            }
            var pointed = tipRadius <= 0.0005f;
            for (var k = 0; k < sides; k++)
            {
                var n = (k + 1) % sides;
                if (pointed)
                {
                    Triangle(_ringA[k], tip, _ringA[n]);
                }
                else
                {
                    Quad(_ringA[k], _ringB[k], _ringB[n], _ringA[n]);
                    Triangle(tip, _ringB[n], _ringB[k]);
                }
                if (baseCap)
                {
                    Triangle(basePosition, _ringA[k], _ringA[n]);
                }
            }
        }

        public void Shaft(Vector3 basePosition, float radius, float height, int sides, float tilt, float jag, int seed, float phase)
        {
            sides = Mathf.Clamp(sides, 3, 32);
            var tiltAngle = WorldNoise.Hash(seed, 3) * Tau;
            var tiltX = Mathf.Cos(tiltAngle);
            var tiltZ = Mathf.Sin(tiltAngle);
            var sum = 0f;
            for (var k = 0; k < sides; k++)
            {
                var angle = phase + k * Tau / sides;
                var c = Mathf.Cos(angle);
                var s = Mathf.Sin(angle);
                var top = height + tilt * (c * tiltX + s * tiltZ) + (WorldNoise.Hash(k, seed) - 0.5f) * jag;
                top = Mathf.Max(top, 0.15f);
                sum += top;
                _ringA[k] = basePosition + new Vector3(c * radius, 0f, s * radius);
                _ringB[k] = basePosition + new Vector3(c * radius, top, s * radius);
            }
            for (var k = 0; k < sides; k++)
            {
                var n = (k + 1) % sides;
                Quad(_ringA[k], _ringB[k], _ringB[n], _ringA[n]);
            }
            var center = basePosition + new Vector3(radius * 0.18f * tiltX, sum / sides + jag * 0.25f, radius * 0.18f * tiltZ);
            for (var k = 0; k < sides; k++)
            {
                var n = (k + 1) % sides;
                Triangle(center, _ringB[n], _ringB[k]);
            }
        }

        public void Lathe(Vector2[] profile, int segments, bool smooth, float phase)
        {
            var count = profile.Length;
            if (count < 2 || segments < 3)
            {
                return;
            }
            if (!smooth)
            {
                LatheFlat(profile, segments, phase);
                return;
            }
            var reference = 0.05f;
            for (var i = 0; i < count; i++)
            {
                reference = Mathf.Max(reference, profile[i].x);
            }
            var circumference = Tau * reference;
            var baseIndex = _vertices.Count;
            var along = 0f;
            for (var j = 0; j < count; j++)
            {
                if (j > 0)
                {
                    along += (profile[j] - profile[j - 1]).magnitude;
                }
                var n2 = PointNormal(profile, j);
                for (var k = 0; k <= segments; k++)
                {
                    var t = (float)k / segments;
                    var angle = phase + t * Tau;
                    var c = Mathf.Cos(angle);
                    var s = Mathf.Sin(angle);
                    var position = new Vector3(profile[j].x * c, profile[j].y, profile[j].x * s);
                    var normal = new Vector3(n2.x * c, n2.y, n2.x * s);
                    AddExplicit(position, normal, new Vector2(t * circumference, along));
                }
            }
            var list = _indices[_submesh];
            var stride = segments + 1;
            for (var j = 0; j < count - 1; j++)
            {
                if ((profile[j + 1] - profile[j]).sqrMagnitude < 1e-8f)
                {
                    continue;
                }
                for (var k = 0; k < segments; k++)
                {
                    var a = baseIndex + j * stride + k;
                    var b = baseIndex + (j + 1) * stride + k;
                    list.Add(a);
                    list.Add(b);
                    list.Add(b + 1);
                    list.Add(a);
                    list.Add(b + 1);
                    list.Add(a + 1);
                }
            }
        }

        public void Rock(Vector3 center, Vector3 radii, int seed, float roughness, float flatten)
        {
            for (var f = 0; f < 20; f++)
            {
                var a = _ico[_icoFaces[f * 3]];
                var b = _ico[_icoFaces[f * 3 + 1]];
                var c = _ico[_icoFaces[f * 3 + 2]];
                var ab = (a + b).normalized;
                var bc = (b + c).normalized;
                var ca = (c + a).normalized;
                RockFace(center, a, ab, ca, radii, seed, roughness, flatten);
                RockFace(center, b, bc, ab, radii, seed, roughness, flatten);
                RockFace(center, c, ca, bc, radii, seed, roughness, flatten);
                RockFace(center, ab, bc, ca, radii, seed, roughness, flatten);
            }
        }

        public void Link(float radiusX, float radiusY, float thickness, int major, int minor)
        {
            var start = _vertices.Count;
            for (var i = 0; i <= major; i++)
            {
                var a = i * Tau / major;
                var ca = Mathf.Cos(a);
                var sa = Mathf.Sin(a);
                var center = new Vector3(radiusX * ca, radiusY * sa, 0f);
                var outward = new Vector3(ca / radiusX, sa / radiusY, 0f).normalized;
                for (var j = 0; j <= minor; j++)
                {
                    var b = j * Tau / minor;
                    var n = outward * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    AddExplicit(center + n * thickness, n, new Vector2((float)i / major, (float)j / minor));
                }
            }
            var list = _indices[_submesh];
            var stride = minor + 1;
            for (var i = 0; i < major; i++)
            {
                for (var j = 0; j < minor; j++)
                {
                    var v00 = start + i * stride + j;
                    var v10 = start + (i + 1) * stride + j;
                    list.Add(v00);
                    list.Add(v10);
                    list.Add(v10 + 1);
                    list.Add(v00);
                    list.Add(v10 + 1);
                    list.Add(v00 + 1);
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh();
            mesh.name = name;
            if (Sink != null)
            {
                Sink.Add(mesh);
            }
            if (_vertices.Count > 65000)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetColors(_colors);
            mesh.subMeshCount = _submeshCount;
            for (var i = 0; i < _submeshCount; i++)
            {
                mesh.SetTriangles(_indices[i], i, false);
            }
            mesh.RecalculateBounds();
            if (_vertices.Count > 0)
            {
                mesh.RecalculateTangents();
            }
            return mesh;
        }

        private void LatheFlat(Vector2[] profile, int segments, float phase)
        {
            for (var j = 0; j < profile.Length - 1; j++)
            {
                var p0 = profile[j];
                var p1 = profile[j + 1];
                if ((p1 - p0).sqrMagnitude < 1e-8f)
                {
                    continue;
                }
                for (var k = 0; k < segments; k++)
                {
                    var a0 = phase + k * Tau / segments;
                    var a1 = phase + (k + 1) * Tau / segments;
                    var c0 = Mathf.Cos(a0);
                    var s0 = Mathf.Sin(a0);
                    var c1 = Mathf.Cos(a1);
                    var s1 = Mathf.Sin(a1);
                    var lower0 = new Vector3(p0.x * c0, p0.y, p0.x * s0);
                    var upper0 = new Vector3(p1.x * c0, p1.y, p1.x * s0);
                    var upper1 = new Vector3(p1.x * c1, p1.y, p1.x * s1);
                    var lower1 = new Vector3(p0.x * c1, p0.y, p0.x * s1);
                    if (p0.x < 1e-4f)
                    {
                        Triangle(lower0, upper0, upper1);
                    }
                    else if (p1.x < 1e-4f)
                    {
                        Triangle(lower0, upper0, lower1);
                    }
                    else
                    {
                        Quad(lower0, upper0, upper1, lower1);
                    }
                }
            }
        }

        private void RockFace(Vector3 center, Vector3 a, Vector3 b, Vector3 c, Vector3 radii, int seed, float roughness, float flatten)
        {
            var pa = RockPoint(a, radii, seed, roughness, flatten);
            var pb = RockPoint(b, radii, seed, roughness, flatten);
            var pc = RockPoint(c, radii, seed, roughness, flatten);
            var normal = Vector3.Cross(pb - pa, pc - pa);
            var outward = pa + pb + pc;
            if (Vector3.Dot(normal, outward) < 0f)
            {
                var swap = pb;
                pb = pc;
                pc = swap;
            }
            Triangle(center + pa, center + pb, center + pc);
        }

        private static Vector3 RockPoint(Vector3 direction, Vector3 radii, int seed, float roughness, float flatten)
        {
            var noise = WorldNoise.Field(direction * 1.6f, seed);
            var r = 1f + (noise - 0.5f) * 2f * roughness;
            var p = new Vector3(direction.x * radii.x, direction.y * radii.y, direction.z * radii.z) * r;
            var floor = -radii.y * flatten;
            if (p.y < floor)
            {
                p.y = floor;
            }
            return p;
        }

        private void AddProjected(Vector3 local, Vector3 localNormal)
        {
            var ax = Mathf.Abs(localNormal.x);
            var ay = Mathf.Abs(localNormal.y);
            var az = Mathf.Abs(localNormal.z);
            Vector2 uv;
            if (ay >= ax && ay >= az)
            {
                uv = new Vector2(local.x, local.z);
            }
            else if (ax >= az)
            {
                uv = new Vector2(local.z, local.y);
            }
            else
            {
                uv = new Vector2(local.x, local.y);
            }
            _vertices.Add(_matrix.MultiplyPoint3x4(local));
            _normals.Add(_matrix.MultiplyVector(localNormal).normalized);
            _uvs.Add(uv * _uvScale + _uvOffset);
            _colors.Add(_color);
        }

        private void AddExplicit(Vector3 local, Vector3 localNormal, Vector2 uvMeters)
        {
            _vertices.Add(_matrix.MultiplyPoint3x4(local));
            var n = _matrix.MultiplyVector(localNormal);
            _normals.Add(n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up);
            _uvs.Add(uvMeters * _uvScale + _uvOffset);
            _colors.Add(_color);
        }

        private void AddFixed(Vector3 local, Vector3 localNormal, Vector2 uv)
        {
            _vertices.Add(_matrix.MultiplyPoint3x4(local));
            var n = _matrix.MultiplyVector(localNormal);
            _normals.Add(n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up);
            _uvs.Add(uv);
            _colors.Add(_color);
        }

        private static Vector3 PathDirection(Vector3[] points, int index, int count)
        {
            var d = points[Mathf.Min(count - 1, index + 1)] - points[Mathf.Max(0, index - 1)];
            return d.sqrMagnitude > 1e-10f ? d.normalized : Vector3.up;
        }

        private static void FillRing(Vector3[] ring, Vector3 center, Vector3 tangent, Vector3 right, float radius, int sides, float phase)
        {
            var forward = Vector3.Cross(right, tangent);
            for (var k = 0; k < sides; k++)
            {
                var angle = phase + k * Tau / sides;
                ring[k] = center + (right * Mathf.Cos(angle) + forward * Mathf.Sin(angle)) * radius;
            }
        }

        private static Vector2 SegmentNormal(Vector2 a, Vector2 b)
        {
            var d = b - a;
            var n = new Vector2(d.y, -d.x);
            return n.sqrMagnitude > 1e-10f ? n.normalized : Vector2.zero;
        }

        private static Vector2 PointNormal(Vector2[] profile, int j)
        {
            var n = Vector2.zero;
            if (j > 0)
            {
                n += SegmentNormal(profile[j - 1], profile[j]);
            }
            if (j < profile.Length - 1)
            {
                n += SegmentNormal(profile[j], profile[j + 1]);
            }
            return n.sqrMagnitude > 1e-10f ? n.normalized : Vector2.up;
        }

        private static void Frame(Vector3 up, out Vector3 right, out Vector3 forward)
        {
            if (Mathf.Abs(up.y) < 0.99f)
            {
                forward = Vector3.Cross(up, Vector3.up).normalized;
            }
            else
            {
                forward = Vector3.forward;
            }
            right = Vector3.Cross(up, forward).normalized;
        }

        private static Vector3[] BuildIco()
        {
            var t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var points = new[]
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f), new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t), new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f)
            };
            for (var i = 0; i < points.Length; i++)
            {
                points[i] = points[i].normalized;
            }
            return points;
        }
    }
}
