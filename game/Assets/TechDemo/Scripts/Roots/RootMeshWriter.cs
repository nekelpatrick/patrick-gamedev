using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class RootMeshWriter
    {
        public const byte WallRigid = 245;
        public const byte ClimbRigid = 232;
        public const byte InertRigid = 255;
        public const int RootSubmesh = 0;
        public const int TarSubmesh = 1;
        public const float SmoothBand = 0f;
        public const float RibbedBand = 2f;
        public const float SacBand = 4f;
        public const float MudBand = 6f;
        public const int SmoothFlag = 0;
        public const int RibbedFlag = 1;
        public const int SacFlag = 2;
        public const int MudFlag = 3;
        private const float Tau = Mathf.PI * 2f;

        private readonly List<Vector3> _vertices = new List<Vector3>(65536);
        private readonly List<Vector3> _normals = new List<Vector3>(65536);
        private readonly List<Color32> _colors = new List<Color32>(65536);
        private readonly List<Vector2> _uvs = new List<Vector2>(65536);
        private readonly List<int> _roots = new List<int>(196608);
        private readonly List<int> _tar = new List<int>(4096);
        private readonly List<float> _along = new List<float>(256);
        private readonly List<Vector3> _frameB = new List<Vector3>(256);

        public int VertexCount => _vertices.Count;

        public int TriangleCount => (_roots.Count + _tar.Count) / 3;

        public bool Empty => _vertices.Count == 0;

        public void Strand(List<RootNode> nodes, RootStrand strand, float twist)
        {
            Tube(nodes, strand, twist, false, default(Color32), Ribbed(strand.Kind, twist) ? RibbedBand : SmoothBand);
        }

        public void Tube(List<RootNode> nodes, RootStrand strand, float twist, bool fixedColor, Color32 fixedPaint)
        {
            Tube(nodes, strand, twist, fixedColor, fixedPaint, SmoothBand);
        }

        public static bool Ribbed(byte kind, float twist)
        {
            if (kind == RootStrand.Twig || kind == RootStrand.Climb)
            {
                return false;
            }
            var share = kind == RootStrand.Branch ? 0.45f : 0.62f;
            return WorldNoise.Hash(Mathf.RoundToInt(twist * 10f), 4211) < share;
        }

        public static int BandOf(float v)
        {
            return Mathf.FloorToInt(v * 0.5f + 0.25f);
        }

        public void Tube(List<RootNode> nodes, RootStrand strand, float twist, bool fixedColor, Color32 fixedPaint, float band)
        {
            var count = strand.Count;
            if (count < 2)
            {
                return;
            }
            var sides = strand.Sides;
            _along.Clear();
            _frameB.Clear();
            var total = 0f;
            for (var i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    total += (nodes[strand.First + i].Position - nodes[strand.First + i - 1].Position).magnitude;
                }
                _along.Add(total);
            }
            var lastB = Vector3.right;
            var start = _vertices.Count;
            for (var i = 0; i < count; i++)
            {
                var node = nodes[strand.First + i];
                var prev = nodes[strand.First + Mathf.Max(0, i - 1)].Position;
                var next = nodes[strand.First + Mathf.Min(count - 1, i + 1)].Position;
                var tangent = next - prev;
                tangent = tangent.sqrMagnitude > 1e-8f ? tangent.normalized : Vector3.forward;
                var b = Vector3.Cross(tangent, node.Press);
                if (b.sqrMagnitude < 0.02f)
                {
                    b = lastB - tangent * Vector3.Dot(lastB, tangent);
                }
                if (b.sqrMagnitude < 1e-6f)
                {
                    b = Vector3.Cross(tangent, Vector3.right);
                }
                b.Normalize();
                if (i > 0 && Vector3.Dot(b, lastB) < 0f)
                {
                    b = -b;
                }
                lastB = b;
                var n = Vector3.Cross(b, tangent).normalized;
                var flat = Mathf.Sqrt(Mathf.Max(1f, node.Flat));
                var wide = node.Radius * flat;
                var deep = node.Radius / flat;
                var t = total > 0f ? _along[i] / total : 0f;
                var color = fixedColor ? fixedPaint : Paint(strand.Kind, node, t);
                var knot = fixedColor ? 1f : Knot(_along[i], twist);
                var lumpy = fixedColor ? 0f : Mathf.Min(1f, node.Radius * 6f);
                for (var j = 0; j <= sides; j++)
                {
                    var theta = Tau * j / sides + twist;
                    var cos = Mathf.Cos(theta);
                    var sin = Mathf.Sin(theta);
                    var lump = knot * (1f + lumpy * (0.11f * Mathf.Sin(theta * 3f + _along[i] * 2.1f + twist) + 0.07f * Mathf.Sin(theta * 5f - _along[i] * 3.7f)));
                    _vertices.Add(node.Position + b * (cos * wide * lump) + n * (sin * deep * lump));
                    _normals.Add((b * (cos * deep) + n * (sin * wide)).normalized);
                    _colors.Add(color);
                    _uvs.Add(new Vector2(_along[i], band + (float)j / sides));
                }
            }
            var ring = sides + 1;
            for (var i = 0; i < count - 1; i++)
            {
                var a = start + i * ring;
                var c = a + ring;
                for (var j = 0; j < sides; j++)
                {
                    _roots.Add(a + j);
                    _roots.Add(c + j);
                    _roots.Add(a + j + 1);
                    _roots.Add(a + j + 1);
                    _roots.Add(c + j);
                    _roots.Add(c + j + 1);
                }
            }
        }

        public static float Knot(float along, float seed)
        {
            var wave = WorldNoise.Smooth(along * 1.35f + seed * 3.1f, 7) - 0.5f;
            var bulge = WorldNoise.Smooth(along * 0.55f + seed * 1.7f, 13);
            return 1f + wave * 0.3f + Mathf.Max(0f, bulge - 0.72f) * 1.1f;
        }

        public static Color32 Paint(byte kind, RootNode node, float t)
        {
            var swell = kind == RootStrand.Twig ? 0.2f : (kind == RootStrand.Climb ? 0.35f : Mathf.Clamp01(node.Radius / 0.3f));
            byte rigid;
            switch (kind)
            {
                case RootStrand.Wall:
                    rigid = WallRigid;
                    break;
                case RootStrand.Climb:
                    rigid = ClimbRigid;
                    break;
                default:
                    rigid = (byte)Mathf.RoundToInt(Mathf.Lerp(0.88f, 0.15f, Mathf.Pow(t, 1.5f)) * 255f);
                    break;
            }
            return new Color32(ToByte(swell), ToByte(node.Crust), ToByte(node.Bone), rigid);
        }

        public void Pool(Vector2 center, float radius, int seed)
        {
            const int segments = 36;
            const int rings = 5;
            var start = _vertices.Count;
            var tarColor = new Color32(0, 0, 0, InertRigid);
            _vertices.Add(new Vector3(center.x, 0.012f, center.y));
            _normals.Add(Vector3.up);
            _colors.Add(tarColor);
            _uvs.Add(center);
            for (var r = 1; r <= rings; r++)
            {
                var share = (float)r / rings;
                for (var s = 0; s < segments; s++)
                {
                    var angle = Tau * s / segments;
                    var reach = Edge(radius, angle, seed) * share;
                    var p = new Vector3(center.x + Mathf.Cos(angle) * reach, 0.012f, center.y + Mathf.Sin(angle) * reach);
                    _vertices.Add(p);
                    _normals.Add(Vector3.up);
                    _colors.Add(new Color32(0, ToByte(share * share), 0, InertRigid));
                    _uvs.Add(new Vector2(p.x, p.z));
                }
            }
            for (var s = 0; s < segments; s++)
            {
                var next = (s + 1) % segments;
                _tar.Add(start);
                _tar.Add(start + 1 + next);
                _tar.Add(start + 1 + s);
            }
            for (var r = 1; r < rings; r++)
            {
                var inner = start + 1 + (r - 1) * segments;
                var outer = inner + segments;
                for (var s = 0; s < segments; s++)
                {
                    var next = (s + 1) % segments;
                    _tar.Add(inner + s);
                    _tar.Add(inner + next);
                    _tar.Add(outer + s);
                    _tar.Add(inner + next);
                    _tar.Add(outer + next);
                    _tar.Add(outer + s);
                }
            }
            Rim(center, radius, seed, segments);
        }

        private void Rim(Vector2 center, float radius, int seed, int segments)
        {
            var offsets = new[] { -0.12f, 0.1f, 0.3f, 0.58f };
            var heights = new[] { 0.016f, 0.055f, 0.04f, -0.01f };
            var start = _vertices.Count;
            var rim = new Color32(0, 150, 0, WallRigid);
            for (var k = 0; k < offsets.Length; k++)
            {
                for (var s = 0; s <= segments; s++)
                {
                    var angle = Tau * s / segments;
                    var reach = Edge(radius, angle, seed) + offsets[k] * (0.85f + 0.3f * WorldNoise.Hash(s % segments, seed + k));
                    var p = new Vector3(center.x + Mathf.Cos(angle) * reach, heights[k], center.y + Mathf.Sin(angle) * reach);
                    _vertices.Add(p);
                    var tilt = k == 0 ? -0.5f : (k == 3 ? 0.35f : 0f);
                    _normals.Add((Vector3.up + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * tilt).normalized);
                    _colors.Add(rim);
                    _uvs.Add(new Vector2(s * 0.3f, MudBand + k * 0.25f));
                }
            }
            var ring = segments + 1;
            for (var k = 0; k < offsets.Length - 1; k++)
            {
                var a = start + k * ring;
                var c = a + ring;
                for (var s = 0; s < segments; s++)
                {
                    _roots.Add(a + s);
                    _roots.Add(a + s + 1);
                    _roots.Add(c + s);
                    _roots.Add(a + s + 1);
                    _roots.Add(c + s + 1);
                    _roots.Add(c + s);
                }
            }
        }

        public static float Edge(float radius, float angle, int seed)
        {
            var wobble = WorldNoise.Smooth(angle * 1.6f, seed) * 0.6f + WorldNoise.Smooth(angle * 3.7f, seed + 9) * 0.4f;
            return radius * (0.86f + 0.26f * wobble);
        }

        public void Ellipsoid(Vector3 center, Vector3 radii, Quaternion rotation, Color32 color, float sink)
        {
            const int segments = 10;
            const int rings = 6;
            var start = _vertices.Count;
            for (var r = 0; r <= rings; r++)
            {
                var v = (float)r / rings;
                var phi = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, v);
                for (var s = 0; s <= segments; s++)
                {
                    var theta = Tau * s / segments;
                    var unit = new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(theta));
                    var local = Vector3.Scale(unit, radii);
                    var p = center + rotation * local;
                    p.y -= sink;
                    _vertices.Add(p);
                    _normals.Add((rotation * new Vector3(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z)).normalized);
                    _colors.Add(color);
                    _uvs.Add(new Vector2(s * 0.2f, v));
                }
            }
            var ring = segments + 1;
            for (var r = 0; r < rings; r++)
            {
                var a = start + r * ring;
                var c = a + ring;
                for (var s = 0; s < segments; s++)
                {
                    _roots.Add(a + s);
                    _roots.Add(c + s);
                    _roots.Add(a + s + 1);
                    _roots.Add(a + s + 1);
                    _roots.Add(c + s);
                    _roots.Add(c + s + 1);
                }
            }
        }

        public void Sac(Vector3 center, Vector3 radii, Quaternion rotation, float swell, int seed)
        {
            const int segments = 10;
            const int rings = 7;
            var start = _vertices.Count;
            var color = new Color32(ToByte(swell), 0, 255, WallRigid);
            var phase = WorldNoise.Hash(seed, 77) * Tau;
            for (var r = 0; r <= rings; r++)
            {
                var v = (float)r / rings;
                var phi = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, v);
                for (var s = 0; s <= segments; s++)
                {
                    var theta = Tau * s / segments;
                    var unit = new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(theta));
                    var bulge = 1f + 0.1f * Mathf.Sin(theta * 3f + phase) * Mathf.Cos(phi * 2f) + 0.06f * Mathf.Sin(theta * 5f - phase * 1.7f + phi * 3f);
                    var local = Vector3.Scale(unit, radii) * bulge;
                    _vertices.Add(center + rotation * local);
                    _normals.Add((rotation * new Vector3(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z)).normalized);
                    _colors.Add(color);
                    _uvs.Add(new Vector2(s * 0.2f, SacBand + v * 0.95f));
                }
            }
            var ring = segments + 1;
            for (var r = 0; r < rings; r++)
            {
                var a = start + r * ring;
                var c = a + ring;
                for (var s = 0; s < segments; s++)
                {
                    _roots.Add(a + s);
                    _roots.Add(c + s);
                    _roots.Add(a + s + 1);
                    _roots.Add(a + s + 1);
                    _roots.Add(c + s);
                    _roots.Add(c + s + 1);
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = _vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(_roots, RootSubmesh, false);
            mesh.SetTriangles(_tar, TarSubmesh, false);
            mesh.RecalculateBounds();
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(1.2f, 1.2f, 1.2f));
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static byte ToByte(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
        }
    }
}
