using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class FxCrumble
    {
        private const int Runs = 6;
        private const float RunSpeed = 36f;
        private const float Spread = 0.9f;
        private const float ChunksPerMeter = 6f;
        private const float DustPerMeter = 1.3f;
        private const float EmbersPerMeter = 2.6f;
        private const float GritPerMeter = 3.5f;
        private const float InstantLength = 4f;
        private const float LengthPerScale = 2f;
        private const float WallSnap = 3f;
        private const float WallScale = 4f;

        private readonly ParticleSystem _chunks;
        private readonly ParticleSystem _dust;
        private readonly ParticleSystem _embers;
        private readonly ParticleSystem _grit;
        private readonly Vector3[] _center = new Vector3[Runs];
        private readonly Vector3[] _along = new Vector3[Runs];
        private readonly float[] _half = new float[Runs];
        private readonly float[] _height = new float[Runs];
        private readonly float[] _progress = new float[Runs];
        private readonly bool[] _active = new bool[Runs];
        private readonly Color32[] _chunkColors;
        private readonly Color32 _dustColor;
        private readonly Color32 _emberColor;
        private readonly Color32 _gritColor;
        private readonly SeededRandom _random;
        private int _cursor;

        public FxCrumble(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            _random = random;
            var root = FxParticles.Root(parent, "Thorn Crumble");

            _chunks = FxParticles.Layer(root, "Chunks", m.Get(FxMaterialKind.Flake), 900, 5f);
            FxParticles.Loop(_chunks, 0f);
            FxParticles.Gravity(_chunks, 1.7f);
            FxParticles.Spin(_chunks, 8f);
            FxParticles.Collide(_chunks, ground, 0.25f, 0.5f, 0f);
            FxParticles.Colors(_chunks, FxParticles.Fade(Color.white, 0f, 0.8f));

            _dust = FxParticles.Layer(root, "Dust", m.Get(FxMaterialKind.Dust), 260, 5f);
            FxParticles.Loop(_dust, 0f);
            FxParticles.Grow(_dust, 0.6f, 1.7f);
            FxParticles.Spin(_dust, 0.5f);
            FxParticles.Drag(_dust, 1.2f);
            FxParticles.Colors(_dust, FxParticles.Fade(Color.white, 0.08f, 0.4f));
            FxParticles.Sort(_dust, 25f);

            _embers = FxParticles.Layer(root, "Embers", m.Get(FxMaterialKind.Ember, 3.5f), 400, 5f);
            FxParticles.Loop(_embers, 0f);
            FxParticles.Gravity(_embers, -0.2f);
            FxParticles.Noise(_embers, 0.5f, 1f);
            FxParticles.Colors(_embers, FxParticles.Cool(Color.white, FxPalette.Ember, FxPalette.EmberDeep, 0.45f));
            FxParticles.Sort(_embers, -20f);

            _grit = FxParticles.Layer(root, "Grit", m.Get(FxMaterialKind.Flake), 500, 5f);
            FxParticles.Loop(_grit, 0f);
            FxParticles.Gravity(_grit, 2.4f);
            FxParticles.Spin(_grit, 9f);
            FxParticles.Collide(_grit, ground, 0.3f, 0.5f, 0f);

            _chunkColors = new[]
            {
                FxParticles.Rgba(FxPalette.Rust, 1f),
                FxParticles.Rgba(FxPalette.RustDark, 1f),
                FxParticles.Rgba(FxPalette.Iron, 1f),
                FxParticles.Rgba(FxPalette.Soot, 1f)
            };
            _dustColor = FxParticles.Rgba(FxPalette.ThornDust, 0.55f);
            _emberColor = FxParticles.Rgba(FxPalette.Ember, 1f);
            _gritColor = FxParticles.Rgba(FxPalette.RustDark, 1f);

            root.gameObject.SetActive(true);
            _chunks.Play(false);
            _dust.Play(false);
            _embers.Play(false);
            _grit.Play(false);
        }

        public void Play(Vector3 center, Vector3 direction, float scale)
        {
            var s = Mathf.Max(0.3f, scale);
            var length = Mathf.Clamp(LengthPerScale * s, 1f, WorldLayout.Width + 6f);
            var along = Along(center, direction, s);
            var height = Mathf.Lerp(1.3f, 3f, Mathf.InverseLerp(1f, 6f, s));
            var ground = new Vector3(center.x, 0f, center.z);
            if (length <= InstantLength)
            {
                Segment(ground, along, -length * 0.5f, length * 0.5f, height);
                return;
            }

            var slot = Free();
            _center[slot] = ground;
            _along[slot] = along;
            _half[slot] = length * 0.5f;
            _height[slot] = height;
            _progress[slot] = 0f;
            _active[slot] = true;
        }

        public void Tick(float deltaTime)
        {
            for (var i = 0; i < Runs; i++)
            {
                if (!_active[i])
                {
                    continue;
                }

                var from = _progress[i];
                var to = Mathf.Min(_half[i], from + RunSpeed * deltaTime);
                if (to <= from)
                {
                    continue;
                }

                Segment(_center[i], _along[i], from, to, _height[i]);
                Segment(_center[i], _along[i], -to, -from, _height[i]);
                _progress[i] = to;
                if (to >= _half[i])
                {
                    _active[i] = false;
                }
            }
        }

        private static Vector3 Along(Vector3 center, Vector3 direction, float scale)
        {
            if (scale >= WallScale)
            {
                for (var w = 0; w < WorldLayout.WallCount; w++)
                {
                    if (Mathf.Abs(center.z - WorldLayout.WallZ(w)) < WallSnap)
                    {
                        return Vector3.right;
                    }
                }
            }

            var flat = new Vector3(direction.x, 0f, direction.z);
            return flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.right;
        }

        private void Segment(Vector3 center, Vector3 along, float from, float to, float height)
        {
            var length = to - from;
            if (length <= 0f)
            {
                return;
            }

            var side = new Vector3(-along.z, 0f, along.x);
            var chunks = Count(length * ChunksPerMeter);
            for (var i = 0; i < chunks; i++)
            {
                var lateral = _random.Range(-Spread, Spread);
                var position = center + along * _random.Range(from, to) + side * lateral + Vector3.up * _random.Range(0.2f, height);
                var push = lateral >= 0f ? 1f : -1f;
                var velocity = side * (push * _random.Range(0.5f, 2.6f)) + along * _random.Range(-0.6f, 0.6f) + Vector3.up * _random.Range(1.2f, 4.2f);
                var color = _chunkColors[_random.Range(0, _chunkColors.Length)];
                FxParticles.Emit(_chunks, position, velocity, _random.Range(0.08f, 0.36f), _random.Range(1.2f, 2.2f), color);
            }

            var dust = Count(length * DustPerMeter);
            for (var i = 0; i < dust; i++)
            {
                var position = center + along * _random.Range(from, to) + side * _random.Range(-Spread, Spread) + Vector3.up * _random.Range(0.3f, 1.4f);
                var velocity = side * _random.Range(-0.5f, 0.5f) + Vector3.up * _random.Range(0.3f, 1f);
                FxParticles.Emit(_dust, position, velocity, _random.Range(1.2f, 2.6f), _random.Range(2.2f, 3.6f), _dustColor);
            }

            var embers = Count(length * EmbersPerMeter);
            for (var i = 0; i < embers; i++)
            {
                var position = center + along * _random.Range(from, to) + side * _random.Range(-Spread, Spread) + Vector3.up * _random.Range(0.3f, height);
                var velocity = side * _random.Range(-0.6f, 0.6f) + Vector3.up * _random.Range(1f, 3f);
                FxParticles.Emit(_embers, position, velocity, _random.Range(0.03f, 0.06f), _random.Range(0.8f, 1.8f), _emberColor);
            }

            var grit = Count(length * GritPerMeter);
            for (var i = 0; i < grit; i++)
            {
                var position = center + along * _random.Range(from, to) + side * _random.Range(-Spread, Spread) + Vector3.up * _random.Range(0.5f, height);
                var velocity = side * _random.Range(-1f, 1f) + Vector3.up * _random.Range(0f, 1.5f);
                FxParticles.Emit(_grit, position, velocity, _random.Range(0.025f, 0.05f), _random.Range(0.6f, 1.2f), _gritColor);
            }
        }

        private int Count(float expected)
        {
            var whole = (int)expected;
            return _random.Value() < expected - whole ? whole + 1 : whole;
        }

        private int Free()
        {
            for (var n = 0; n < Runs; n++)
            {
                var index = (_cursor + n) % Runs;
                if (!_active[index])
                {
                    _cursor = (index + 1) % Runs;
                    return index;
                }
            }

            var next = _cursor;
            _cursor = (_cursor + 1) % Runs;
            return next;
        }
    }
}
