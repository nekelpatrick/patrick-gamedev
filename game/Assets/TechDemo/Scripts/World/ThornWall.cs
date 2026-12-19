using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class ThornWall
    {
        private const float HalfSpan = WorldLayout.HalfWidth + 4f;
        private const float SegmentWidth = 6f;
        private const float SweepSeconds = 0.9f;
        private const float FadeSeconds = 3f;
        private const float WallHeight = 6f;
        private const float Depth = 1.6f;
        private const float Stump = 0.24f;

        private static readonly Color _glowColor = new Color(0.38f, 0.075f, 0.016f, 1f);
        private static readonly Color _lightColor = new Color(1f, 0.42f, 0.16f);

        private readonly ArenaKit _kit;
        private readonly ThornMass[] _segments;
        private readonly float[] _segmentX;
        private readonly Light _light;
        private readonly float _lightIntensity;
        private readonly Renderer _glow;
        private readonly ParticleSystem _embers;
        private float _fade = 1f;
        private bool _fading;

        private ThornWall(ArenaKit kit, float z, ThornMass[] segments, float[] segmentX, Light light, Renderer glow, ParticleSystem embers)
        {
            _kit = kit;
            Z = z;
            _segments = segments;
            _segmentX = segmentX;
            _light = light;
            _lightIntensity = light != null ? light.intensity : 0f;
            _glow = glow;
            _embers = embers;
        }

        public float Z { get; }

        public bool IsOpen { get; private set; }

        public static ThornWall Create(ArenaKit kit, int index, float z, float roadHalfWidth, float lightIntensity, float lightRange)
        {
            var group = kit.Group("Thorn Wall " + index, kit.DynamicRoot);
            var count = Mathf.RoundToInt(HalfSpan * 2f / SegmentWidth);
            var segments = new ThornMass[count];
            var xs = new float[count];
            var random = new SeededRandom(kit.Seed * 13 + index * 977 + 5);
            var materials = kit.Materials;
            var sinew = BlightMaterials.Sinew(materials);
            var crust = BlightMaterials.Flesh(materials);
            if (sinew == null)
            {
                sinew = materials.IronBlack;
            }
            if (crust == null)
            {
                crust = materials.ThornRust;
            }
            for (var s = 0; s < count; s++)
            {
                var x = -HalfSpan + (s + 0.5f) * SegmentWidth;
                xs[s] = x;
                var side = Mathf.Abs(x) > roadHalfWidth;
                var edge = Mathf.Abs(x) > HalfSpan - SegmentWidth;
                var height = (side ? 0.86f : 1.04f) * random.Range(0.9f, 1.1f);
                var foot = new Vector3(x, 0f, z);
                var mesh = BuildSegment(kit.Mesh, random, edge, height);
                var extent = new Vector3(SegmentWidth * 0.5f, WallHeight * height, Depth);
                segments[s] = ThornMass.Create(kit, "Thorn Segment", group, foot, mesh, ArenaMaterials.Set(sinew, crust), extent, side ? Stump : 0f, null, Color.black, true, 0f, 0f);
                if (side)
                {
                    var inner = Mathf.Sign(x) * (Mathf.Abs(x) - SegmentWidth * 0.5f + 0.6f);
                    var outer = Mathf.Sign(x) * Mathf.Min(WorldLayout.HalfWidth - 0.6f, Mathf.Abs(x) + SegmentWidth * 0.5f);
                    kit.Obstacles.AddLine(new Vector3(inner, 0f, z), new Vector3(outer, 0f, z), 1.6f);
                }
            }
            var builder = kit.Mesh;
            builder.Begin(1);
            for (var x = -HalfSpan + 0.6f; x < HalfSpan; x += random.Range(2.6f, 4.8f))
            {
                var size = random.Range(0.3f, 0.6f);
                var tint = random.Range(0.4f, 1f);
                builder.Paint(new Color(tint, tint, tint, 1f));
                SetDressing.Blob(builder, new Vector3(x, 0.05f + random.Range(0f, 0.02f), z + random.Range(-1.5f, -0.4f)), size, size * random.Range(0.6f, 1f), random.Range(0f, 180f));
            }
            var glow = kit.GlowMesh("Thorn Wall Embers", group, builder.ToMesh("Thorn Wall Embers"), _glowColor);
            var light = kit.PointLight("Thorn Wall Light", group, new Vector3(0f, 1.1f, z - 2f), _lightColor, lightIntensity, lightRange, false);
            var embers = ParticleKit.EmberField(group, new Vector3(0f, 0.3f, z), new Vector3(HalfSpan * 2f - 4f, 0.6f, 2.8f), 9f, materials.FxEmber);
            return new ThornWall(kit, z, segments, xs, light, glow, embers);
        }

        public void Open(float originX)
        {
            if (IsOpen)
            {
                return;
            }
            IsOpen = true;
            _fading = true;
            var start = originX < 0f ? -HalfSpan : HalfSpan;
            for (var s = 0; s < _segments.Length; s++)
            {
                _segments[s].Crumble(Mathf.Abs(_segmentX[s] - start) / (HalfSpan * 2f) * SweepSeconds);
            }
            if (_embers != null)
            {
                _embers.Emit(140);
                ParticleKit.SetRate(_embers, 0f);
            }
        }

        public void Tick(float deltaTime)
        {
            if (!_fading)
            {
                return;
            }
            _fade = Mathf.Max(0f, _fade - deltaTime / FadeSeconds);
            if (_light != null)
            {
                _light.intensity = _lightIntensity * _fade;
            }
            if (_glow != null)
            {
                _kit.Tint(_glow, _glowColor * _fade);
            }
            if (_fade > 0f)
            {
                return;
            }
            _fading = false;
            if (_light != null)
            {
                _light.enabled = false;
            }
            if (_glow != null)
            {
                _glow.enabled = false;
            }
        }

        private static Mesh BuildSegment(MeshBuilder mesh, SeededRandom random, bool edge, float height)
        {
            mesh.Begin(2);
            mesh.Tile(1.1f);
            var half = SegmentWidth * 0.5f;
            var big = edge ? 5 : 7;
            for (var i = 0; i < big; i++)
            {
                var x = -half + (i + 0.5f) * (SegmentWidth / big) + random.Range(-0.3f, 0.3f);
                var root = new Vector3(x, -0.1f, random.Range(-1f, 1f));
                var heading = new Vector3(random.Range(-0.6f, 0.6f), 0f, random.Range(-1f, 0.25f));
                var length = random.Range(3.8f, WallHeight + 0.6f) * height;
                BlightShapes.Bundle(mesh, random, root, heading, length, random.Range(0.26f, 0.4f), random.Range(40f, 120f), 3, 6);
            }
            for (var i = 0; i < 7; i++)
            {
                var root = new Vector3(random.Range(-half, half), 0f, random.Range(-1.3f, 1.3f));
                var facing = random.Value() < 0.7f ? -1f : 1f;
                var heading = new Vector3(random.Range(-0.5f, 0.5f), 0f, facing);
                BlightShapes.Tendril(mesh, random, root, heading, random.Range(1.4f, 2.8f), random.Range(0.1f, 0.17f), random.Range(150f, 300f), 7);
            }
            for (var i = 0; i < 6; i++)
            {
                var from = new Vector3(-half - 0.6f, random.Range(0.25f, 1.5f), random.Range(-1.4f, 1.4f));
                var to = new Vector3(half + 0.6f, random.Range(0.25f, 1.5f), random.Range(-1.4f, 1.4f));
                BlightShapes.Cord(mesh, random, from, to, random.Range(0.1f, 0.17f), random.Range(0.1f, 0.4f), 7);
            }
            for (var i = 0; i < 4; i++)
            {
                var from = new Vector3(-half - 0.4f, random.Range(1.8f, 3.8f) * height, random.Range(-1f, 1f));
                var to = new Vector3(half + 0.4f, random.Range(1.8f, 3.8f) * height, random.Range(-1f, 1f));
                BlightShapes.Cord(mesh, random, from, to, random.Range(0.07f, 0.12f), random.Range(0.3f, 0.9f), 6);
            }
            for (var i = 0; i < 3; i++)
            {
                var from = new Vector3(random.Range(-half, half), -0.2f, random.Range(-1.2f, 0.6f));
                var to = new Vector3(from.x + random.Range(-2.6f, 2.6f), random.Range(2.4f, 4.6f) * height, random.Range(-0.8f, 1f));
                BlightShapes.Cord(mesh, random, from, to, random.Range(0.09f, 0.15f), 0.2f, 6);
            }
            mesh.Submesh(1);
            for (var i = 0; i < 3; i++)
            {
                var center = new Vector3(-half + (i + 0.5f) * (SegmentWidth / 3f) + random.Range(-0.4f, 0.4f), -0.2f, random.Range(-0.6f, 0.6f));
                var radii = new Vector3(random.Range(1.2f, 1.7f), random.Range(0.55f, 0.85f), random.Range(0.95f, 1.3f));
                BlightShapes.Nodule(mesh, center, radii, random.Range(0, 100000), 0.3f, 0.6f, 1);
                BlightShapes.Buds(mesh, center, radii, random.Range(0, 100000), 1, 1, 0, 0f, 0.1f, 0, 1f);
                mesh.Submesh(1);
            }
            for (var i = 0; i < 4; i++)
            {
                var center = new Vector3(random.Range(-half, half), random.Range(0.2f, 0.7f), random.Range(-1.2f, 0.4f));
                var size = random.Range(0.3f, 0.55f);
                BlightShapes.Nodule(mesh, center, new Vector3(size, size * random.Range(0.7f, 1f), size), random.Range(0, 100000), 0.3f, 0.3f, 0);
            }
            return mesh.ToMesh("Thorn Segment");
        }
    }
}
