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
        private const int Segments = 40;
        private const int RockCount = 6;
        private const int Bands = 4;
        private const float Tau = Mathf.PI * 2f;
        private const float BaseRadius = 4f;
        private const float FloorRadius = 1.9f;
        private const float CrestRadius = 2.9f;
        private const float OuterRadius = 4.1f;
        private const float ThornSinkSeconds = 1.3f;
        private const float RootSinkSeconds = 2.6f;
        private const float CloseSeconds = 3.4f;
        private const float OpenSeconds = 1.6f;
        private const float RestEmberRate = 4f;
        private const float DangerEmberRate = 14f;
        private const float RestSmokeRate = 3.2f;
        private const float LightShare = 0.4f;
        private const float FlinchDecay = 5f;
        private const float FlinchGlow = 1.4f;
        private const float FlinchSink = 0.1f;

        private static readonly Vector2[] _profile =
        {
            new Vector2(0f, 0.03f), new Vector2(1f, 0.03f), new Vector2(1.9f, 0.06f), new Vector2(2.2f, 0.42f),
            new Vector2(2.6f, 0.86f), new Vector2(2.9f, 1f), new Vector2(3.25f, 0.8f), new Vector2(3.7f, 0.3f),
            new Vector2(4.1f, -0.06f)
        };

        private static readonly Color _coreColor = new Color(0.5f, 0.1f, 0.018f, 1f);
        private static readonly Color _heartColor = new Color(0.85f, 0.26f, 0.05f, 1f);
        private static readonly Color _hazeColor = new Color(0.8f, 0.2f, 0.04f, 1f);
        private static readonly Color _rootColor = new Color(0.42f, 0.085f, 0.015f, 1f);
        private static readonly Color _lightColor = new Color(1f, 0.32f, 0.12f);
        private static readonly List<Vector4> _blobs = new List<Vector4>(192);
        private static readonly List<int> _blobBands = new List<int>(192);
        private static readonly List<Transform> _thornList = new List<Transform>(16);
        private static readonly List<float> _depthList = new List<float>(16);

        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly SeededRandom _random;
        private readonly float _scale;
        private Light _light;
        private ParticleSystem _embers;
        private ParticleSystem _smoke;
        private Renderer _core;
        private Renderer _heart;
        private Renderer _haze;
        private Renderer[] _bands;
        private float[] _bandDistance;
        private Transform _roots;
        private Vector3 _rootsHome;
        private float _rootDepth;
        private GameObject[] _thornObjects;
        private Transform[] _thorns;
        private Vector3[] _thornHome;
        private float[] _thornDepth;
        private float[] _thornDelay;
        private GameObject[] _rockObjects;
        private Rigidbody[] _rocks;
        private Collider[] _rockColliders;
        private Vector3[] _rockDrop;
        private ObstacleSet _obstacles;
        private int _outerFrom;
        private int _outerTo;
        private float _intensity;
        private float _seed;
        private int _state;
        private float _stateTime;
        private float _health = 1f;
        private bool _rocksDropped;
        private int _rockPhase;
        private float _rockTimer;
        private float _emberRate = -1f;
        private float _flinch;
        private bool _smokeStopped;
        private bool _thornsFlinched;

        private RustMouth(Vector3 center, float radius, float scale, int seed)
        {
            Center = center;
            Radius = radius;
            _scale = scale;
            _random = new SeededRandom(seed * 7 + 3);
        }

        public Vector3 Center { get; }
        public float Radius { get; }
        public bool IsOpen => _state == StateOpen || _state == StateOpening;

        public static RustMouth Create(ArenaKit kit, string name, Vector3 center, float radius, int seed)
        {
            var scale = Mathf.Max(0.5f, radius / BaseRadius);
            var mouth = new RustMouth(center, radius, scale, seed);
            var random = new SeededRandom(seed);
            var host = kit.Group(name, kit.DynamicRoot);
            host.position = center;
            var materials = kit.Materials;
            kit.Piece(name + " Crater", kit.StaticRoot, center, Quaternion.identity, kit.Own(BuildCrater(seed, scale)), ArenaMaterials.Set(materials.StoneBlack, materials.StoneChar != null ? materials.StoneChar : materials.StoneDark), true, true);
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(1.4f);
            var rimRocks = Mathf.RoundToInt(7f * scale);
            for (var i = 0; i < rimRocks; i++)
            {
                var angle = (i + random.Range(-0.35f, 0.35f)) * Tau / rimRocks;
                var distance = random.Range(2.45f, 3.45f) * scale;
                var height = SurfaceHeight(distance / scale) * scale - 0.18f * scale;
                var radii = new Vector3(random.Range(0.35f, 0.75f), random.Range(0.3f, 0.62f), random.Range(0.35f, 0.75f)) * scale;
                mesh.Offset(new Vector2(random.Value(), random.Value()));
                mesh.Rock(new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance), radii, seed * 31 + i, 0.32f, 0.35f);
            }
            kit.Piece(name + " Rim Rocks", kit.StaticRoot, center, Quaternion.identity, mesh.ToMesh(name + " Rim Rocks"), ArenaMaterials.Set(materials.StoneDark), true, true);
            mouth.BuildRoots(kit, name, host, random);
            mouth.BuildThorns(kit, host, random);
            mouth.BuildCollapseRocks(kit, host, seed);
            mouth._intensity = kit.MouthIntensity * scale * LightShare;
            mouth._seed = random.Range(0f, 100f);
            mouth._light = kit.PointLight("Mouth Light", host, center + Vector3.up * (1.8f * scale), _lightColor, mouth._intensity, kit.MouthRange * scale, false);
            mouth._core = kit.Glow(host, center + Vector3.up * 0.1f, Quaternion.Euler(90f, 0f, 0f), FloorRadius * 1.05f * scale, _coreColor);
            mouth._heart = kit.Glow(host, center + Vector3.up * 0.14f, Quaternion.Euler(90f, 0f, 0f), FloorRadius * 0.32f * scale, _heartColor);
            mouth._haze = null;
            mouth._embers = ParticleKit.Embers(host, center + Vector3.up * 0.2f, 0.8f * scale, RestEmberRate * scale, FloorRadius * 0.85f * scale, 1.3f, materials.FxEmber);
            mouth._smoke = ParticleKit.Smoke(host, center + Vector3.up * 0.6f, 1.6f * scale, RestSmokeRate * scale, new Color(0.12f, 0.085f, 0.065f, 0.55f), materials.FxSmoke);
            kit.Obstacles.Add(center, (CrestRadius + 0.3f) * scale);
            return mouth;
        }

        public void SetHealth(float health01)
        {
            var health = Mathf.Clamp01(health01);
            if (_state == StateOpen && health < _health - 0.004f && _embers != null)
            {
                _embers.Emit(Mathf.Clamp(Mathf.RoundToInt((_health - health) * 70f), 1, 24));
            }
            _health = health;
        }

        public void Hit(float strength)
        {
            if (_state != StateOpen)
            {
                return;
            }
            _flinch = Mathf.Max(_flinch, Mathf.Clamp01(strength));
            if (_embers != null)
            {
                _embers.Emit(Mathf.RoundToInt(2f + 4f * strength));
            }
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
            if (_obstacles != null && _outerTo > _outerFrom)
            {
                _obstacles.Disable(_outerFrom, _outerTo);
            }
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
            ParticleKit.SetRate(_embers, RestEmberRate * _scale);
            _emberRate = RestEmberRate * _scale;
            ParticleKit.SetRate(_smoke, RestSmokeRate * _scale);
            return true;
        }

        public void Tick(float deltaTime, float time, float night)
        {
            _stateTime += deltaTime;
            _flinch = Mathf.Max(0f, _flinch - deltaTime * FlinchDecay);
            switch (_state)
            {
                case StateOpen:
                    TickOpen(time, night);
                    break;
                case StateClosing:
                    TickClosing(time);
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

        private void TickOpen(float time, float night)
        {
            var danger = 1f - _health;
            var beat = BlightLife.Wave(time, 0f);
            var flicker = Mathf.PerlinNoise(time * 4.3f, _seed);
            var tremor = danger * 0.24f * (0.5f + 0.5f * Mathf.Sin(time * 23f + _seed));
            var flare = 1f + FlinchGlow * _flinch;
            var level = (0.62f + 0.12f * beat + 0.12f * flicker + tremor) * (1f + 0.6f * danger) * Mathf.Lerp(1f, 1.3f, night) * flare;
            Apply(level);
            ApplyRoots(time, Mathf.Lerp(1f, 1.25f, night) * (1f + 0.4f * danger) * flare);
            if (_flinch > 0f || _thornsFlinched)
            {
                var sink = FlinchSink * _flinch * _flinch;
                for (var i = 0; i < _thorns.Length; i++)
                {
                    _thorns[i].position = _thornHome[i] - Vector3.up * (_thornDepth[i] * sink);
                }
                _thornsFlinched = _flinch > 0f;
            }
            var rate = Mathf.Lerp(RestEmberRate, DangerEmberRate, danger) * _scale;
            if (Mathf.Abs(rate - _emberRate) > 0.5f)
            {
                _emberRate = rate;
                ParticleKit.SetRate(_embers, rate);
            }
        }

        private void TickClosing(float time)
        {
            var t = _stateTime;
            var level = t < 0.12f ? 1f + 12f * t : Mathf.Max(0f, 2.44f * (1f - (t - 0.12f) / 0.9f));
            Apply(level);
            var rootGlow = t < 0.15f ? 1f + 6f * t : Mathf.Max(0f, 1.9f * (1f - (t - 0.15f) / 1.4f));
            ApplyRoots(time, rootGlow);
            SinkRoots(Mathf.Clamp01((t - 0.6f) / RootSinkSeconds));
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
                SinkRoots(1f);
                SetVisible(false);
            }
        }

        private void TickOpening(float time)
        {
            var t = _stateTime;
            var ramp = WorldNoise.Smoothstep(0f, 1f, t);
            Apply(ramp * (0.8f + 0.2f * Mathf.PerlinNoise(time * 4.3f, _seed)));
            ApplyRoots(time, ramp);
            SinkRoots(1f - Mathf.Clamp01(t / OpenSeconds));
            for (var i = 0; i < _thorns.Length; i++)
            {
                var local = Mathf.Clamp01((t - _thornDelay[i] * 0.5f) / 0.8f);
                var eased = 1f - (1f - local) * (1f - local);
                _thorns[i].position = _thornHome[i] - Vector3.up * (_thornDepth[i] * (1f - eased));
            }
            if (t >= OpenSeconds)
            {
                _state = StateOpen;
                SinkRoots(0f);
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

        private void ApplyRoots(float time, float strength)
        {
            for (var b = 0; b < Bands; b++)
            {
                var band = _bands[b];
                if (band == null)
                {
                    continue;
                }
                var beat = BlightLife.Wave(time, _bandDistance[b]);
                Tint(band, _rootColor * (strength * (0.15f + 0.85f * beat)));
            }
        }

        private void SinkRoots(float t)
        {
            if (_roots == null)
            {
                return;
            }
            var eased = t * t * (3f - 2f * t);
            _roots.position = _rootsHome - Vector3.up * (_rootDepth * eased);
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
            for (var b = 0; b < Bands; b++)
            {
                if (_bands[b] != null)
                {
                    _bands[b].enabled = visible;
                }
            }
        }

        private void BuildRoots(ArenaKit kit, string name, Transform host, SeededRandom random)
        {
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(1.2f);
            _blobs.Clear();
            _blobBands.Clear();
            var count = _scale > 1.1f ? 10 : 7;
            var bandWidth = 1.7f * _scale;
            var firstBand = OuterRadius * _scale * 0.95f;
            var turn = random.Range(0f, Tau);
            for (var r = 0; r < count; r++)
            {
                var angle = turn + (r + random.Range(-0.3f, 0.3f)) * Tau / count;
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var startDistance = CrestRadius * _scale * random.Range(0.92f, 1.04f);
                var rise = SurfaceHeight(startDistance / _scale) * _scale * 0.85f;
                var length = random.Range(4.6f, 7.6f) * _scale;
                var rootRadius = random.Range(0.2f, 0.34f) * _scale;
                var heading = Quaternion.Euler(0f, random.Range(-20f, 20f), 0f) * outward;
                mesh.Paint(BlightShapes.Paint(0.35f, 1f, 0f, 1f));
                ThornShapes.Root(mesh, random, outward * startDistance, heading, length, rootRadius, rise, random.Range(1, 3));
                var points = ThornShapes.PathCount;
                for (var p = 1; p < points - 1; p++)
                {
                    var point = ThornShapes.PathPoint(p);
                    var distance = new Vector2(point.x, point.z).magnitude;
                    if (distance < firstBand || point.y > rootRadius * 0.9f)
                    {
                        continue;
                    }
                    if ((p + r) % 4 != 0)
                    {
                        continue;
                    }
                    var t = (float)p / (points - 1);
                    var size = rootRadius * Mathf.Lerp(0.8f, 0.45f, t) + 0.05f;
                    _blobs.Add(new Vector4(point.x, point.z, size, Mathf.Lerp(1f, 0.45f, t)));
                    _blobBands.Add(Mathf.Clamp(Mathf.FloorToInt((distance - firstBand) / bandWidth), 0, Bands - 1));
                }
            }
            var rootMaterial = BlightMaterials.Sinew(kit.Materials);
            if (rootMaterial == null)
            {
                rootMaterial = kit.Materials.IronBlack;
            }
            var rootObject = kit.Piece(name + " Roots", host, Center, Quaternion.identity, mesh.ToMesh(name + " Roots"), ArenaMaterials.Set(rootMaterial), true, false);
            _roots = rootObject.transform;
            _rootsHome = _roots.position;
            _rootDepth = 0.5f * _scale;
            _bands = new Renderer[Bands];
            _bandDistance = new float[Bands];
            for (var b = 0; b < Bands; b++)
            {
                _bandDistance[b] = firstBand + (b + 0.5f) * bandWidth;
                mesh.Begin(1);
                var any = false;
                for (var i = 0; i < _blobs.Count; i++)
                {
                    if (_blobBands[i] != b)
                    {
                        continue;
                    }
                    any = true;
                    var blob = _blobs[i];
                    mesh.Paint(new Color(blob.w, blob.w, blob.w, 1f));
                    SetDressing.Blob(mesh, new Vector3(blob.x, 0.06f + (i % 5) * 0.003f, blob.y), blob.z, blob.z * random.Range(0.7f, 1f), random.Range(0f, 180f));
                }
                if (any)
                {
                    _bands[b] = kit.GlowMesh("Root Glow", _roots, mesh.ToMesh("Root Glow"), _rootColor);
                }
            }
        }

        private void BuildThorns(ArenaKit kit, Transform host, SeededRandom random)
        {
            var mesh = kit.Mesh;
            var sinew = BlightMaterials.Sinew(kit.Materials);
            var crust = BlightMaterials.Crust(kit.Materials);
            var materials = ArenaMaterials.Set(sinew != null ? sinew : kit.Materials.IronBlack, crust != null ? crust : kit.Materials.ThornRust);
            var parent = kit.Group("Thorns", host);
            var ring = Mathf.RoundToInt(8f * _scale);
            var outer = _scale > 1.1f ? 5 : 0;
            _thornList.Clear();
            _depthList.Clear();
            _obstacles = kit.Obstacles;
            _outerFrom = kit.Obstacles.Count;
            for (var g = 0; g < ring + outer; g++)
            {
                var inner = g < ring;
                var slots = inner ? ring : outer;
                var slot = inner ? g : g - ring;
                var angle = (slot + random.Range(-0.3f, 0.3f)) * Tau / slots + (inner ? 0f : 0.31f);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var distance = (inner ? random.Range(2.4f, 3.3f) : random.Range(4.3f, 5.1f)) * _scale;
                var foot = Center + outward * distance + Vector3.up * (SurfaceHeight(distance / _scale) * _scale - 0.15f);
                mesh.Begin(2);
                mesh.Tile(1f);
                var bulb = (inner ? 0.42f : 0.55f) * _scale;
                var tallest = BlightShapes.Cluster(mesh, Vector3.zero, bulb * (inner ? 1f : 1.1f), random.Range(0, 100000), 1, 1, 1, 0, 0.05f, 0);
                if (inner)
                {
                    mesh.Submesh(0);
                    var heading = Quaternion.Euler(0f, random.Range(-35f, 35f), 0f) * outward;
                    var local = new Vector3(random.Range(-0.3f, 0.3f), 0f, random.Range(-0.3f, 0.3f)) * _scale;
                    var radius = random.Range(0.13f, 0.2f) * _scale;
                    if ((g & 1) == 1)
                    {
                        BlightShapes.Cord(mesh, random, local - heading * (bulb * 0.9f) + Vector3.up * (bulb * 0.2f), local + heading * (bulb * 1.1f), radius * 0.3f, -bulb * 0.7f, 5);
                        BlightShapes.Roots(mesh, random, local + heading * (bulb * 1.1f), heading, random.Range(1.2f, 3.5f) * _scale, radius * 0.38f, 2);
                    }
                    else if (random.Value() < 0.6f)
                    {
                        var fang = Quaternion.Euler(0f, random.Range(-35f, 35f), 0f) * -outward;
                        var root = local + Vector3.up * (bulb * 0.25f);
                        tallest = Mathf.Max(tallest, root.y + BlightShapes.Hook(mesh, random, root, fang, random.Range(1.2f, 2.4f) * _scale, radius * 0.65f, random.Range(120f, 190f), 5));
                    }
                }
                var thorn = kit.Piece("Mouth Thorns", parent, foot, Quaternion.identity, mesh.ToMesh("Mouth Thorns"), materials, true, false);
                _thornList.Add(thorn.transform);
                _depthList.Add(tallest + 0.6f);
                if (!inner)
                {
                    kit.Obstacles.Add(foot, 0.9f * _scale);
                }
            }
            _outerTo = kit.Obstacles.Count;
            _thorns = _thornList.ToArray();
            _thornDepth = _depthList.ToArray();
            _thornObjects = new GameObject[_thorns.Length];
            _thornHome = new Vector3[_thorns.Length];
            _thornDelay = new float[_thorns.Length];
            for (var i = 0; i < _thorns.Length; i++)
            {
                _thornObjects[i] = _thorns[i].gameObject;
                _thornHome[i] = _thorns[i].position;
                _thornDelay[i] = random.Range(0f, 0.9f);
            }
        }

        private void BuildCollapseRocks(ArenaKit kit, Transform host, int seed)
        {
            var mesh = kit.Mesh;
            var shapes = new Mesh[2];
            for (var i = 0; i < shapes.Length; i++)
            {
                mesh.Begin(1);
                mesh.Tile(1.3f);
                var size = (0.5f + 0.22f * i) * _scale;
                mesh.Rock(Vector3.zero, new Vector3(size, size * 0.8f, size * 0.9f), seed * 17 + i, 0.3f, 1f);
                shapes[i] = mesh.ToMesh("Collapse Rock");
            }
            var parent = kit.Group("Collapse", host);
            _rockObjects = new GameObject[RockCount];
            _rocks = new Rigidbody[RockCount];
            _rockColliders = new Collider[RockCount];
            _rockDrop = new Vector3[RockCount];
            for (var i = 0; i < RockCount; i++)
            {
                var shape = shapes[i % shapes.Length];
                var rock = kit.Piece("Collapse Rock", parent, host.position, Quaternion.identity, shape, ArenaMaterials.Set(kit.Materials.StoneDark), true, false);
                var collider = rock.AddComponent<MeshCollider>();
                collider.sharedMesh = shape;
                collider.convex = true;
                var body = rock.AddComponent<Rigidbody>();
                body.mass = (55f + 20f * (i % shapes.Length)) * _scale;
                body.linearDamping = 0.05f;
                body.angularDamping = 0.3f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.maxLinearVelocity = 12f;
                body.maxDepenetrationVelocity = 3f;
                rock.SetActive(false);
                _rockObjects[i] = rock;
                _rocks[i] = body;
                _rockColliders[i] = collider;
                var angle = (i + _random.Range(0f, 0.6f)) * Tau / RockCount;
                var distance = _random.Range(0.7f, 2.3f) * _scale;
                _rockDrop[i] = Center + new Vector3(Mathf.Cos(angle) * distance, _random.Range(2.2f, 4.2f) * _scale, Mathf.Sin(angle) * distance);
            }
        }

        public static float SurfaceHeight(float distance)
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

        private static Mesh BuildCrater(int seed, float scale)
        {
            var rings = _profile.Length - 1;
            var vertices = new Vector3[1 + rings * Segments];
            var uvs = new Vector2[vertices.Length];
            vertices[0] = new Vector3(0f, _profile[0].y * scale, 0f);
            uvs[0] = Vector2.zero;
            for (var j = 1; j <= rings; j++)
            {
                for (var k = 0; k < Segments; k++)
                {
                    var angle = k * Tau / Segments;
                    var c = Mathf.Cos(angle);
                    var s = Mathf.Sin(angle);
                    var probe = new Vector3(c * 1.4f, 0f, s * 1.4f);
                    var radiusNoise = WorldNoise.Field(probe, seed);
                    var heightNoise = WorldNoise.Field(probe * 1.7f + Vector3.up * 3f, seed + 5);
                    var r = _profile[j].x * scale;
                    var y = _profile[j].y * scale;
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
    }
}
