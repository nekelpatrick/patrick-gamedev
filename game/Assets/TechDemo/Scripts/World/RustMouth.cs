using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class RustMouth
    {
        private const int StateOpen = 0;
        private const int StateClosing = 1;
        private const int StateClosed = 2;
        private const int StateOpening = 3;
        private const int RocksResting = 0;
        private const int RocksErupting = 1;
        private const int RocksSinking = 2;
        private const int Segments = 36;
        private const int ThornCount = 14;
        private const int RockCount = 6;
        private const float FloorRadius = 1.9f;
        private const float CrestRadius = 2.9f;
        private const float ThornSinkSeconds = 1.3f;
        private const float CloseSeconds = 2.8f;
        private const float OpenSeconds = 1.4f;
        private const float RestEmberRate = 12f;
        private const float RestSmokeRate = 3.2f;

        private static readonly Vector2[] _profile =
        {
            new Vector2(0f, 0.03f), new Vector2(1f, 0.03f), new Vector2(1.9f, 0.06f), new Vector2(2.2f, 0.42f),
            new Vector2(2.6f, 0.86f), new Vector2(2.9f, 1f), new Vector2(3.25f, 0.8f), new Vector2(3.7f, 0.3f),
            new Vector2(4.1f, -0.06f)
        };

        private static readonly Color _coreColor = new Color(2.6f, 0.68f, 0.13f, 1f);
        private static readonly Color _heartColor = new Color(3.4f, 1.45f, 0.4f, 1f);
        private static readonly Color _hazeColor = new Color(0.8f, 0.2f, 0.04f, 1f);
        private static readonly Color _lightColor = new Color(1f, 0.36f, 0.1f);

        private readonly SeededRandom _random;
        private readonly Light _light;
        private readonly ParticleSystem _embers;
        private readonly ParticleSystem _smoke;
        private readonly Renderer _core;
        private readonly Renderer _heart;
        private readonly Renderer _haze;
        private readonly GameObject[] _thornObjects;
        private readonly Transform[] _thorns;
        private readonly Vector3[] _thornHome;
        private readonly float[] _thornDepth;
        private readonly float[] _thornDelay;
        private readonly GameObject[] _rockObjects;
        private readonly Rigidbody[] _rocks;
        private readonly Collider[] _rockColliders;
        private readonly Vector3[] _rockDrop;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly float _intensity;
        private readonly float _seed;
        private int _state;
        private float _stateTime;
        private float _health = 1f;
        private float _phase;
        private bool _rocksDropped;
        private int _rockPhase;
        private float _rockTimer;
        private float _emberRate = -1f;
        private bool _smokeStopped;

        private RustMouth(ArenaKit kit, Vector3 center, float radius, Light light, ParticleSystem embers, ParticleSystem smoke, Renderer core, Renderer heart, Renderer haze, List<Transform> thorns, List<float> depths, List<GameObject> rocks)
        {
            _random = kit.Random;
            Center = center;
            Radius = radius;
            _light = light;
            _embers = embers;
            _smoke = smoke;
            _core = core;
            _heart = heart;
            _haze = haze;
            _intensity = kit.MouthIntensity;
            _seed = kit.Range(0f, 100f);
            _thorns = thorns.ToArray();
            _thornObjects = new GameObject[_thorns.Length];
            _thornHome = new Vector3[_thorns.Length];
            _thornDepth = depths.ToArray();
            _thornDelay = new float[_thorns.Length];
            for (var i = 0; i < _thorns.Length; i++)
            {
                _thornObjects[i] = _thorns[i].gameObject;
                _thornHome[i] = _thorns[i].position;
                _thornDelay[i] = kit.Range(0f, 0.9f);
            }
            _rockObjects = rocks.ToArray();
            _rocks = new Rigidbody[_rockObjects.Length];
            _rockColliders = new Collider[_rockObjects.Length];
            _rockDrop = new Vector3[_rockObjects.Length];
            for (var i = 0; i < _rockObjects.Length; i++)
            {
                _rocks[i] = _rockObjects[i].GetComponent<Rigidbody>();
                _rockColliders[i] = _rockObjects[i].GetComponent<Collider>();
                var angle = (i + kit.Range(0f, 0.6f)) * Mathf.PI * 2f / _rockObjects.Length;
                var distance = kit.Range(0.7f, 2.3f);
                _rockDrop[i] = center + new Vector3(Mathf.Cos(angle) * distance, kit.Range(2.2f, 4.2f), Mathf.Sin(angle) * distance);
            }
        }

        public Vector3 Center { get; }
        public float Radius { get; }
        public bool IsOpen => _state == StateOpen || _state == StateOpening;

        public static RustMouth Create(ArenaKit kit, string name, Vector3 center, float radius, int seed)
        {
            var host = kit.Group(name, kit.DynamicRoot);
            host.position = center;
            var materials = kit.Materials;
            var crater = BuildCrater(seed);
            kit.Piece(name + " Crater", kit.StaticRoot, center, Quaternion.identity, crater, ArenaMaterials.Set(materials.StoneBlack, materials.StoneRust), true, true);
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(1.4f);
            for (var i = 0; i < 11; i++)
            {
                var angle = (i + kit.Range(-0.35f, 0.35f)) * Mathf.PI * 2f / 11f;
                var distance = kit.Range(2.45f, 3.45f);
                var height = SurfaceHeight(distance) - 0.18f;
                var radii = new Vector3(kit.Range(0.35f, 0.75f), kit.Range(0.3f, 0.62f), kit.Range(0.35f, 0.75f));
                mesh.Offset(kit.UvJitter());
                mesh.Rock(new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance), radii, seed * 31 + i, 0.32f, 0.35f);
            }
            kit.Piece(name + " Rim Rocks", kit.StaticRoot, center, Quaternion.identity, mesh.ToMesh(name + " Rim Rocks"), ArenaMaterials.Set(materials.StoneRust), true, true);
            var thornMeshes = new Mesh[3];
            for (var i = 0; i < thornMeshes.Length; i++)
            {
                thornMeshes[i] = BuildThorn(mesh, 1f + 0.8f * i, 0.13f + 0.065f * i, i);
            }
            var thorns = new List<Transform>(ThornCount);
            var depths = new List<float>(ThornCount);
            var thornParent = kit.Group("Thorns", host);
            for (var i = 0; i < ThornCount; i++)
            {
                var angle = (i + kit.Range(-0.4f, 0.4f)) * Mathf.PI * 2f / ThornCount;
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var distance = kit.Range(2.3f, 4.6f);
                var variant = distance < 3.4f ? 2 - (i % 2) : i % 2;
                var scale = kit.Range(0.8f, 1.15f);
                var direction = (Vector3.up + outward * kit.Range(0.2f, 0.8f) + new Vector3(kit.Range(-0.15f, 0.15f), 0f, kit.Range(-0.15f, 0.15f))).normalized;
                var position = center + outward * distance + Vector3.up * (SurfaceHeight(distance) - 0.1f);
                var rotation = Quaternion.FromToRotation(Vector3.up, direction) * Quaternion.Euler(0f, kit.Range(0f, 360f), 0f);
                var thorn = kit.Piece("Thorn", thornParent, position, rotation, thornMeshes[variant], ArenaMaterials.Set(materials.IronRust), true, false);
                thorn.transform.localScale = new Vector3(scale, scale, scale);
                thorns.Add(thorn.transform);
                depths.Add((1.3f + 0.8f * variant) * scale + 0.45f);
            }
            var rocks = BuildCollapseRocks(kit, host, seed);
            var light = kit.PointLight("Mouth Light", host, center + Vector3.up * 1.1f, _lightColor, kit.MouthIntensity, kit.MouthRange, false);
            var core = kit.Glow(host, center + Vector3.up * 0.1f, Quaternion.Euler(90f, 0f, 0f), FloorRadius * 2.5f, _coreColor);
            var heart = kit.Glow(host, center + Vector3.up * 0.14f, Quaternion.Euler(90f, 0f, 0f), FloorRadius * 1.2f, _heartColor);
            var haze = kit.Glow(host, center + Vector3.up * 1f, kit.CardFacing, 3.4f, _hazeColor);
            var embers = ParticleKit.Embers(host, center + Vector3.up * 0.2f, 1.1f, RestEmberRate, FloorRadius * 0.85f, 2.1f, materials.FxEmber);
            var smoke = ParticleKit.Smoke(host, center + Vector3.up * 0.6f, 1.6f, RestSmokeRate, new Color(0.12f, 0.085f, 0.065f, 0.55f), materials.FxSmoke);
            kit.Obstacles.Add(center, CrestRadius + 0.3f);
            return new RustMouth(kit, center, radius, light, embers, smoke, core, heart, haze, thorns, depths, rocks);
        }

        public void SetHealth(float health01)
        {
            var health = Mathf.Clamp01(health01);
            if (_state == StateOpen && health < _health - 0.004f && _embers != null)
            {
                _embers.Emit(Mathf.Clamp(Mathf.RoundToInt((_health - health) * 140f), 2, 60));
            }
            _health = health;
        }

        public bool Close()
        {
            if (_state == StateClosing || _state == StateClosed)
            {
                return false;
            }
            _state = StateClosing;
            _stateTime = 0f;
            _smokeStopped = false;
            if (_rockPhase != RocksResting)
            {
                _rockPhase = RocksResting;
                _rocksDropped = false;
            }
            if (_embers != null)
            {
                _embers.Emit(90);
            }
            ParticleKit.SetRate(_embers, 0f);
            _emberRate = 0f;
            if (_smoke != null)
            {
                _smoke.Emit(16);
            }
            return true;
        }

        public bool Open()
        {
            if (IsOpen)
            {
                return false;
            }
            _state = StateOpening;
            _stateTime = 0f;
            _health = 1f;
            _light.enabled = true;
            SetVisible(true);
            for (var i = 0; i < _thorns.Length; i++)
            {
                _thornObjects[i].SetActive(true);
                _thorns[i].position = _thornHome[i] - Vector3.up * _thornDepth[i];
            }
            if (_rocksDropped)
            {
                Erupt();
            }
            if (_embers != null)
            {
                _embers.Emit(120);
            }
            ParticleKit.SetRate(_embers, RestEmberRate);
            _emberRate = RestEmberRate;
            ParticleKit.SetRate(_smoke, RestSmokeRate);
            return true;
        }

        public void Tick(float deltaTime, float time, float night)
        {
            _stateTime += deltaTime;
            switch (_state)
            {
                case StateOpen:
                    TickOpen(deltaTime, time, night);
                    break;
                case StateClosing:
                    TickClosing();
                    break;
                case StateOpening:
                    TickOpening(time);
                    break;
            }
            TickRocks(deltaTime);
        }

        public void Shockwave(Vector3 center, float radius, float force)
        {
            if (!_rocksDropped || _rockPhase == RocksSinking)
            {
                return;
            }
            var r2 = radius * radius;
            for (var i = 0; i < _rocks.Length; i++)
            {
                var body = _rocks[i];
                if ((body.position - center).sqrMagnitude > r2)
                {
                    continue;
                }
                body.AddExplosionForce(force * Mathf.Sqrt(body.mass * 10f) * 0.5f, center, radius, 0.4f, ForceMode.Impulse);
            }
        }

        private void TickOpen(float deltaTime, float time, float night)
        {
            var danger = 1f - _health;
            _phase += deltaTime * Mathf.Lerp(1.3f, 7.5f, danger);
            var pulse = 0.5f + 0.5f * Mathf.Sin(_phase);
            var flicker = Mathf.PerlinNoise(time * 4.3f, _seed);
            var level = (0.6f + 0.26f * pulse + 0.24f * flicker) * (1f + 0.7f * danger) * Mathf.Lerp(1f, 1.35f, night);
            Apply(level);
            var rate = Mathf.Lerp(RestEmberRate, 75f, danger);
            if (Mathf.Abs(rate - _emberRate) > 0.5f)
            {
                _emberRate = rate;
                ParticleKit.SetRate(_embers, rate);
            }
        }

        private void TickClosing()
        {
            var t = _stateTime;
            var level = t < 0.12f ? 1f + 12f * t : Mathf.Max(0f, 2.44f * (1f - (t - 0.12f) / 0.9f));
            Apply(level);
            for (var i = 0; i < _thorns.Length; i++)
            {
                if (!_thornObjects[i].activeSelf)
                {
                    continue;
                }
                var local = (t - _thornDelay[i]) / ThornSinkSeconds;
                if (local <= 0f)
                {
                    continue;
                }
                var eased = Mathf.Clamp01(local);
                _thorns[i].position = _thornHome[i] - Vector3.up * (_thornDepth[i] * eased * eased);
                if (local >= 1f)
                {
                    _thornObjects[i].SetActive(false);
                }
            }
            if (!_rocksDropped && t >= 0.25f)
            {
                DropRocks();
            }
            if (!_smokeStopped && t >= 1.6f)
            {
                _smokeStopped = true;
                ParticleKit.SetRate(_smoke, 0f);
            }
            if (t >= CloseSeconds)
            {
                _state = StateClosed;
                _light.enabled = false;
                SetVisible(false);
            }
        }

        private void TickOpening(float time)
        {
            var t = _stateTime;
            var level = WorldNoise.Smoothstep(0f, 1f, t) * (0.8f + 0.2f * Mathf.PerlinNoise(time * 4.3f, _seed));
            Apply(level);
            for (var i = 0; i < _thorns.Length; i++)
            {
                var local = Mathf.Clamp01((t - _thornDelay[i] * 0.5f) / 0.8f);
                var eased = 1f - (1f - local) * (1f - local);
                _thorns[i].position = _thornHome[i] - Vector3.up * (_thornDepth[i] * (1f - eased));
            }
            if (t >= OpenSeconds)
            {
                _state = StateOpen;
                for (var i = 0; i < _thorns.Length; i++)
                {
                    _thorns[i].position = _thornHome[i];
                }
            }
        }

        private void TickRocks(float deltaTime)
        {
            if (_rockPhase == RocksErupting)
            {
                _rockTimer -= deltaTime;
                if (_rockTimer <= 0f)
                {
                    _rockPhase = RocksSinking;
                    _rockTimer = 1.4f;
                    for (var i = 0; i < _rocks.Length; i++)
                    {
                        _rockColliders[i].enabled = false;
                        _rocks[i].isKinematic = true;
                        _rocks[i].interpolation = RigidbodyInterpolation.None;
                    }
                }
            }
            else if (_rockPhase == RocksSinking)
            {
                _rockTimer -= deltaTime;
                for (var i = 0; i < _rocks.Length; i++)
                {
                    var transform = _rockObjects[i].transform;
                    var position = transform.position;
                    position.y -= 1.1f * deltaTime;
                    transform.position = position;
                }
                if (_rockTimer <= 0f)
                {
                    _rockPhase = RocksResting;
                    _rocksDropped = false;
                    for (var i = 0; i < _rockObjects.Length; i++)
                    {
                        _rockObjects[i].SetActive(false);
                    }
                }
            }
        }

        private void DropRocks()
        {
            _rocksDropped = true;
            _rockPhase = RocksResting;
            for (var i = 0; i < _rocks.Length; i++)
            {
                var drop = _rockDrop[i];
                var rotation = Quaternion.Euler(_random.Range(0f, 360f), _random.Range(0f, 360f), _random.Range(0f, 360f));
                _rockObjects[i].transform.SetPositionAndRotation(drop, rotation);
                _rockObjects[i].SetActive(true);
                var body = _rocks[i];
                body.isKinematic = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                _rockColliders[i].enabled = true;
                body.position = drop;
                body.rotation = rotation;
                var inward = Center - drop;
                inward.y = 0f;
                body.linearVelocity = inward.normalized * _random.Range(0.4f, 1.6f) + Vector3.down * 1.5f;
                body.angularVelocity = new Vector3(_random.Range(-3f, 3f), _random.Range(-3f, 3f), _random.Range(-3f, 3f));
            }
        }

        private void Erupt()
        {
            _rockPhase = RocksErupting;
            _rockTimer = 2.4f;
            for (var i = 0; i < _rocks.Length; i++)
            {
                var body = _rocks[i];
                if (body.isKinematic)
                {
                    continue;
                }
                var outward = body.position - Center;
                outward.y = 0f;
                if (outward.sqrMagnitude < 1e-4f)
                {
                    outward = Vector3.right;
                }
                body.AddForce(Vector3.up * _random.Range(5.5f, 8.5f) + outward.normalized * _random.Range(1.5f, 3.5f), ForceMode.VelocityChange);
                body.AddTorque(new Vector3(_random.Range(-4f, 4f), _random.Range(-4f, 4f), _random.Range(-4f, 4f)), ForceMode.VelocityChange);
            }
        }

        private void Apply(float level)
        {
            _light.intensity = _intensity * level;
            Tint(_core, _coreColor * level);
            Tint(_heart, _heartColor * (0.35f + 0.65f * level));
            Tint(_haze, _hazeColor * level);
        }

        private void Tint(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }
            _block.SetColor(ArenaMaterials.BaseColorId, color);
            _block.SetColor(ArenaMaterials.ColorId, color);
            renderer.SetPropertyBlock(_block);
        }

        private void SetVisible(bool visible)
        {
            if (_core != null)
            {
                _core.enabled = visible;
            }
            if (_heart != null)
            {
                _heart.enabled = visible;
            }
            if (_haze != null)
            {
                _haze.enabled = visible;
            }
        }

        private static float SurfaceHeight(float distance)
        {
            for (var i = 0; i < _profile.Length - 1; i++)
            {
                var a = _profile[i];
                var b = _profile[i + 1];
                if (distance <= b.x)
                {
                    return Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(a.x, b.x, distance));
                }
            }
            return 0f;
        }

        private static Mesh BuildCrater(int seed)
        {
            var rings = _profile.Length - 1;
            var vertices = new Vector3[1 + rings * Segments];
            var uvs = new Vector2[vertices.Length];
            vertices[0] = new Vector3(0f, _profile[0].y, 0f);
            uvs[0] = Vector2.zero;
            for (var j = 1; j <= rings; j++)
            {
                for (var k = 0; k < Segments; k++)
                {
                    var angle = k * Mathf.PI * 2f / Segments;
                    var c = Mathf.Cos(angle);
                    var s = Mathf.Sin(angle);
                    var probe = new Vector3(c * 1.4f, 0f, s * 1.4f);
                    var radiusNoise = WorldNoise.Field(probe, seed);
                    var heightNoise = WorldNoise.Field(probe * 1.7f + Vector3.up * 3f, seed + 5);
                    var r = _profile[j].x;
                    var y = _profile[j].y;
                    if (j >= 2)
                    {
                        r *= 1f + (radiusNoise - 0.5f) * 0.24f;
                    }
                    if (j >= 3 && j <= rings - 1)
                    {
                        y *= 0.7f + 0.6f * heightNoise;
                    }
                    var index = 1 + (j - 1) * Segments + k;
                    vertices[index] = new Vector3(c * r, y, s * r);
                    uvs[index] = new Vector2(c * r, s * r) * 0.45f;
                }
            }
            var floor = new List<int>(Segments * 9);
            var rim = new List<int>(Segments * 6 * rings);
            for (var k = 0; k < Segments; k++)
            {
                var n = (k + 1) % Segments;
                floor.Add(0);
                floor.Add(1 + n);
                floor.Add(1 + k);
            }
            for (var j = 1; j < rings; j++)
            {
                var target = j < 2 ? floor : rim;
                for (var k = 0; k < Segments; k++)
                {
                    var n = (k + 1) % Segments;
                    var inner = 1 + (j - 1) * Segments;
                    var outer = 1 + j * Segments;
                    target.Add(inner + k);
                    target.Add(inner + n);
                    target.Add(outer + n);
                    target.Add(inner + k);
                    target.Add(outer + n);
                    target.Add(outer + k);
                }
            }
            var mesh = new Mesh();
            mesh.name = "Mouth Crater";
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(floor, 0);
            mesh.SetTriangles(rim, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildThorn(MeshBuilder mesh, float length, float radius, int seed)
        {
            mesh.Begin(1);
            mesh.Tile(0.9f);
            var lower = length * 0.55f + 0.3f;
            var start = new Vector3(0f, -0.3f, 0f);
            mesh.Spike(start, Vector3.up, lower, radius, radius * 0.55f, 5, seed * 0.7f, false);
            var bend = Quaternion.Euler(0f, seed * 47f, 12f + seed * 4f) * Vector3.up;
            mesh.Spike(start + Vector3.up * (lower - 0.02f), bend, length * 0.5f, radius * 0.56f, 0f, 5, seed * 0.7f, false);
            return mesh.ToMesh("Thorn");
        }

        private static List<GameObject> BuildCollapseRocks(ArenaKit kit, Transform host, int seed)
        {
            var mesh = kit.Mesh;
            var shapes = new Mesh[2];
            for (var i = 0; i < shapes.Length; i++)
            {
                mesh.Begin(1);
                mesh.Tile(1.3f);
                var size = 0.5f + 0.22f * i;
                mesh.Rock(Vector3.zero, new Vector3(size, size * 0.8f, size * 0.9f), seed * 17 + i, 0.3f, 1f);
                shapes[i] = mesh.ToMesh("Collapse Rock");
            }
            var rocks = new List<GameObject>(RockCount);
            var parent = kit.Group("Collapse", host);
            for (var i = 0; i < RockCount; i++)
            {
                var shape = shapes[i % shapes.Length];
                var rock = kit.Piece("Collapse Rock", parent, host.position, Quaternion.identity, shape, ArenaMaterials.Set(kit.Materials.StoneRust), true, false);
                var collider = rock.AddComponent<MeshCollider>();
                collider.sharedMesh = shape;
                collider.convex = true;
                var body = rock.AddComponent<Rigidbody>();
                body.mass = 55f + 20f * (i % shapes.Length);
                body.linearDamping = 0.05f;
                body.angularDamping = 0.3f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.maxLinearVelocity = 12f;
                body.maxDepenetrationVelocity = 3f;
                rock.SetActive(false);
                rocks.Add(rock);
            }
            return rocks;
        }
    }
}
