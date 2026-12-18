using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class RustField : MonoBehaviour
    {
        public const string TuftMaterialPath = DemoPaths.Materials + "GrassTuft";
        public const string ThornMaterialPath = DemoPaths.Materials + "RustThorn";
        public const string AshSmokeMaterialPath = DemoPaths.Materials + "FxSmoke";
        public const string AshFleckMaterialPath = DemoPaths.Materials + "FxFlake";
        public const string CreepFlag = "-creep";
        public const int CreepPatches = 3;
        private const int ThornVariants = 3;
        private const int MouthSlots = 4;
        private const float CreepGap = 2.7f;
        private static readonly float[] CreepAngles = { 190f, 250f, 320f };

        private static readonly int RustMaskId = Shader.PropertyToID("_RustMask");
        private static readonly int RustMaskStId = Shader.PropertyToID("_RustMaskST");
        private static readonly int GlobalMaskId = Shader.PropertyToID("_BlightRustMask");
        private static readonly int GlobalMaskStId = Shader.PropertyToID("_BlightRustMaskST");
        private static readonly int ValleyId = Shader.PropertyToID("_Valley");
        private static readonly int CampId = Shader.PropertyToID("_Camp");
        private static readonly int PulseId = Shader.PropertyToID("_Pulse");
        private static readonly int StrengthId = Shader.PropertyToID("_CleanseStrength");
        private static readonly int ZMinId = Shader.PropertyToID("_CleanseZMin");
        private static readonly int ZMaxId = Shader.PropertyToID("_CleanseZMax");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int[] RingIds =
        {
            Shader.PropertyToID("_CleanseRing"),
            Shader.PropertyToID("_CleanseRing1"),
            Shader.PropertyToID("_CleanseRing2"),
            Shader.PropertyToID("_CleanseRing3")
        };
        private static readonly int[] MouthIds =
        {
            Shader.PropertyToID("_Mouth0"),
            Shader.PropertyToID("_Mouth1"),
            Shader.PropertyToID("_Mouth2"),
            Shader.PropertyToID("_Mouth3")
        };

        [SerializeField] private int _resolution = 256;
        [SerializeField] private float _groundMargin = 60f;
        [SerializeField] private float _groundQuad = 6f;
        [SerializeField] private float _ticksPerSecond = 12f;
        [SerializeField] private float _mapRefreshPerSecond = 4f;
        [SerializeField] private float _mapPixelsPerMeter = 1f;
        [SerializeField] private int _seed = 1931;
        [SerializeField] private float _regrowDelay = 5f;
        [SerializeField] private float _growSeconds = 2.8f;
        [SerializeField] private float _laneSpeed = 1.5f;
        [SerializeField] private float _fieldSpeed = 0.25f;
        [SerializeField] private float _youthSeconds = 7f;
        [SerializeField] private float _burnSeconds = 22f;
        [SerializeField] private float _cleanseBurnSeconds = 5f;
        [SerializeField] private float _greenSeconds = 3.2f;
        [SerializeField] private float _veinWakeSeconds = 0.8f;
        [SerializeField] private float _veinFadeSeconds = 1.3f;
        [SerializeField] private float _rustFloor = 0.22f;
        [SerializeField] private float _rustSpan = 0.28f;
        [SerializeField] private bool _emitFlakes = true;
        [SerializeField] private float _flakeScale = 0.6f;
        [SerializeField] private bool _grassTufts = true;
        [SerializeField] private float _tuftSpacing = 0.85f;
        [SerializeField] private float _tuftMinHeight = 0.4f;
        [SerializeField] private float _tuftMaxHeight = 0.8f;
        [SerializeField] private bool _ironThorns = true;
        [SerializeField] private float _thornSpacing = 2.9f;
        [SerializeField] private float _thornMinSize = 0.7f;
        [SerializeField] private float _thornMaxSize = 1.45f;
        [SerializeField] private float _thornNearReach = 16f;
        [SerializeField] private float _thornFarDensity = 0.035f;
        [SerializeField] private float _mouthClearLimit = 4f;
        [SerializeField] private Color _fallbackColor = new Color(0.24f, 0.13f, 0.09f, 1f);
        [SerializeField] private float _reachRange = 6f;
        [SerializeField] private float _gloomLiftSeconds = 4f;
        [SerializeField] private float _flinchReach = 3f;
        [SerializeField] private int _ashPuffs = 4;
        [SerializeField] private int _ashFlecks = 14;
        [SerializeField] private float _creepDelay = 0.6f;
        [SerializeField] private float _creepRadius = 2.3f;

        private float _creepAt = -1f;

        private DemoContext _context;
        private RustGrid _grid;
        private RustMap _map;
        private Texture2D _mask;
        private Material _material;
        private Mesh _groundMesh;
        private GrassTufts _tufts;
        private Material _tuftMaterial;
        private Mesh _tuftMeshA;
        private Mesh _tuftMeshB;
        private RustThorns _thorns;
        private Material _thornMaterial;
        private Mesh[] _thornMeshes;
        private float[] _veinGlow;
        private bool _rustShader;
        private bool _ringsShown;
        private bool _obstaclesApplied;
        private bool _mapDirty;
        private float _accumulator;
        private float _mapTimer;
        private Vector4 _strengths;
        private Vector4 _ringMinZ;
        private Vector4 _ringMaxZ;
        private BlightSense _sense;
        private ParticleSystem _ashSmoke;
        private ParticleSystem _ashFleckSystem;
        private ParticleSystem.EmitParams _ashParams;

        public float Coverage => _grid != null ? _grid.Coverage : 0f;

        public float CleansedFraction => _grid != null ? 1f - _grid.Coverage : 0f;

        public Texture MapTexture => _map != null ? _map.Texture : null;

        public static float CleanseReach(int region, Vector3 origin)
        {
            return RustGrid.RegionReach(Mathf.Clamp(region, 0, WorldLayout.RegionCount - 1), origin.x, origin.z);
        }

        public static float CleanseFront(float reach, float seconds, float elapsed)
        {
            return RustGrid.FrontRadius(reach, seconds, elapsed);
        }

        public static Vector3 CreepPatch(int region, int index)
        {
            region = Mathf.Clamp(region, 0, WorldLayout.RegionCount - 1);
            var angle = CreepAngles[Mathf.Clamp(index, 0, CreepPatches - 1)] * Mathf.Deg2Rad;
            var distance = WorldLayout.MouthRadius(region) + CreepGap;
            return WorldLayout.MouthPosition(region) + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
        }

        public void Build(DemoContext context)
        {
            _context = context;
            Bounds area = context.PlayArea;
            _grid = new RustGrid(area, _resolution, Settings());
            _grid.Take(new Vector2(WorldLayout.Camp.x, WorldLayout.Camp.z), WorldLayout.CampRadius);
            _veinGlow = new float[WorldLayout.RegionCount];
            _sense = new BlightSense(_reachRange, _flinchReach);
            CreateMask();
            CreateGround(area);
            CreateTufts(area);
            CreateThorns(area);
            CreateAsh();
            for (int i = 0; i < WorldLayout.RegionCount; i++)
            {
                AddMouth(WorldLayout.MouthPosition(i), WorldLayout.MouthRadius(i));
                _veinGlow[i] = 1f;
            }
            _map = new RustMap(_grid, _mapPixelsPerMeter, _seed + 77);
            for (int w = 0; w < WorldLayout.WallCount; w++)
            {
                _map.SetWall(w, true);
            }
            _map.Refresh(_grid, _veinGlow);
            if (_rustShader)
            {
                PushLayout();
                PushPulse();
            }
            PushMouths();
            _sense.Push(Time.time);
            if (PatrickGamedev.Core.CommandLine.Has(CreepFlag))
            {
                _creepAt = Time.time + Mathf.Max(0f, PatrickGamedev.Core.CommandLine.Float(CreepFlag, _creepDelay));
            }
        }

        public float RustAt(Vector3 position)
        {
            if (_grid == null)
            {
                return 0f;
            }
            float raw = _grid.Sample(position.x, position.z);
            return Mathf.Clamp01((raw - _rustFloor) / Mathf.Max(0.01f, _rustSpan));
        }

        public float RegionCoverage(int region)
        {
            return _grid != null ? _grid.RegionCoverage(region) : 0f;
        }

        public bool IsRegionCleansed(int region)
        {
            return _grid != null && _grid.IsRegionCleansed(region);
        }

        public void AddMouth(Vector3 center, float radius)
        {
            if (_grid == null)
            {
                return;
            }
            _grid.AddMouth(center.x, center.z, radius);
            float clear = Mathf.Clamp(radius, 0.5f, Mathf.Max(0.5f, _mouthClearLimit)) + 0.4f;
            if (_thorns != null)
            {
                _thorns.Block(center, clear);
            }
            if (_tufts != null)
            {
                _tufts.Block(center, clear);
            }
        }

        public void RemoveMouth(Vector3 center)
        {
            if (_grid != null)
            {
                _grid.RemoveMouth(center.x, center.z);
            }
        }

        public void Cleanse(Vector3 center, float radius, float seconds)
        {
            if (_grid != null)
            {
                _grid.Cleanse(center.x, center.z, radius, seconds);
            }
        }

        public void CleanseRegion(int region, Vector3 origin, float seconds)
        {
            if (_grid == null)
            {
                return;
            }
            _grid.CleanseRegion(region, origin.x, origin.z, seconds);
            _mapDirty = true;
        }

        public void BurnPatch(Vector3 center, float radius)
        {
            if (_grid == null)
            {
                return;
            }
            _grid.BurnPatch(center.x, center.z, radius);
            _mapDirty = true;
            Scorch(center, radius);
        }

        public void Scorch(Vector3 center, float radius)
        {
            if (_sense == null)
            {
                return;
            }
            _sense.Burn(center, radius, Time.time);
            EmitAsh(center, radius);
        }

        internal void Sense(List<Unit> living)
        {
            if (_sense != null)
            {
                _sense.Track(living);
            }
        }

        public void ClearGrass(Vector3 center, float radius)
        {
            if (_tufts != null)
            {
                _tufts.Block(center, radius);
            }
        }

        private void Update()
        {
            if (_grid == null)
            {
                return;
            }
            float deltaTime = Time.deltaTime;
            if (_creepAt >= 0f && Time.time >= _creepAt)
            {
                _creepAt = -1f;
                Creep();
            }
            _grid.AdvanceRings(deltaTime);
            _accumulator += deltaTime;
            if (_accumulator >= 1f / Mathf.Max(1f, _ticksPerSecond))
            {
                float step = Mathf.Min(_accumulator, 0.25f);
                _accumulator = 0f;
                _grid.Tick(step, Time.time);
                EmitFlakes();
                if (_tufts != null)
                {
                    _tufts.UpdateTargets(_grid);
                }
                if (_thorns != null)
                {
                    _thorns.UpdateTargets(_grid);
                }
                if (_grid.Dirty)
                {
                    Upload();
                    _mapDirty = true;
                }
            }
            UpdateVeins(deltaTime);
            RefreshMap(Time.unscaledDeltaTime);
            PushRings();
            if (_rustShader)
            {
                PushPulse();
            }
        }

        private void Creep()
        {
            for (int r = 0; r < WorldLayout.RegionCount; r++)
            {
                if (_grid.IsRegionCleansed(r))
                {
                    continue;
                }
                for (int i = 0; i < CreepPatches; i++)
                {
                    BurnPatch(CreepPatch(r, i), _creepRadius);
                }
            }
        }

        private void LateUpdate()
        {
            if (_grid == null)
            {
                return;
            }
            if (!_obstaclesApplied)
            {
                _obstaclesApplied = true;
                ApplyObstacles();
            }
            float gloom = AldeiaGloom.Strength(_grid.IsRegionCleansed(AldeiaGloom.Region) ? 0f : 1f);
            _sense.SetGloom(Mathf.MoveTowards(_sense.Gloom, gloom, Time.deltaTime * (1f - AldeiaGloom.CleansedShare) / Mathf.Max(0.1f, _gloomLiftSeconds)));
            _sense.Push(Time.time);
            if (_tufts != null)
            {
                _tufts.Render(Time.time, Time.deltaTime);
            }
            if (_thorns != null)
            {
                _thorns.Render(Time.deltaTime);
            }
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(GlobalMaskStId, Vector4.zero);
            Shader.SetGlobalTexture(GlobalMaskId, Texture2D.blackTexture);
            Release(_material);
            Release(_mask);
            Release(_groundMesh);
            Release(_tuftMaterial);
            Release(_tuftMeshA);
            Release(_tuftMeshB);
            Release(_thornMaterial);
            if (_thornMeshes != null)
            {
                for (int i = 0; i < _thornMeshes.Length; i++)
                {
                    Release(_thornMeshes[i]);
                }
            }
            if (_map != null)
            {
                _map.Release();
            }
        }

        private RustGrowthSettings Settings()
        {
            var settings = RustGrowthSettings.Default;
            settings.Seed = _seed;
            settings.RegrowDelay = Mathf.Max(0f, _regrowDelay);
            settings.GrowSeconds = Mathf.Max(0.2f, _growSeconds);
            settings.LaneSpeed = Mathf.Max(0.01f, _laneSpeed);
            settings.FieldSpeed = Mathf.Max(0.01f, _fieldSpeed);
            settings.YouthSeconds = Mathf.Max(0.2f, _youthSeconds);
            settings.BurnSeconds = Mathf.Max(0.5f, _burnSeconds);
            settings.CleanseBurnSeconds = Mathf.Max(0.5f, _cleanseBurnSeconds);
            settings.GreenSeconds = Mathf.Max(0.2f, _greenSeconds);
            return settings;
        }

        private void CreateMask()
        {
            _mask = new Texture2D(_grid.Width, _grid.Height, TextureFormat.RGBA32, false, true);
            _mask.name = "RustMask";
            _mask.wrapMode = TextureWrapMode.Clamp;
            _mask.filterMode = FilterMode.Bilinear;
            _mask.anisoLevel = 0;
            Upload();
            float width = _grid.Width * _grid.CellSize;
            float depth = _grid.Height * _grid.CellSize;
            Shader.SetGlobalTexture(GlobalMaskId, _mask);
            Shader.SetGlobalVector(GlobalMaskStId, new Vector4(1f / width, 1f / depth, -_grid.MinX / width, -_grid.MinZ / depth));
        }

        private void Upload()
        {
            _mask.SetPixelData(_grid.Pixels, 0);
            _mask.Apply(false, false);
            _grid.ClearDirty();
        }

        private void CreateGround(Bounds area)
        {
            var ground = new GameObject("Ground");
            ground.transform.SetParent(transform, false);
            ground.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            float sizeX = area.size.x + _groundMargin * 2f;
            float sizeZ = area.size.z + _groundMargin * 2f;
            var center = new Vector3(area.center.x, 0f, area.center.z);
            _groundMesh = GroundMeshes.Ground(center, sizeX, sizeZ, _groundQuad);
            ground.AddComponent<MeshFilter>().sharedMesh = _groundMesh;
            var meshRenderer = ground.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = true;
            _material = CreateMaterial();
            meshRenderer.sharedMaterial = _material;
            var box = ground.AddComponent<BoxCollider>();
            box.center = new Vector3(center.x, -0.5f, center.z);
            box.size = new Vector3(sizeX, 1f, sizeZ);
        }

        private Material CreateMaterial()
        {
            var template = Resources.Load<Material>(DemoPaths.RustGroundMaterial);
            if (template != null && template.shader != null && template.shader.isSupported)
            {
                var material = new Material(template);
                material.name = "RustGround Runtime";
                material.SetTexture(RustMaskId, _mask);
                material.SetVector(StrengthId, Vector4.zero);
                _rustShader = true;
                return material;
            }
            Debug.LogWarning("RustField: " + DemoPaths.RustGroundMaterial + " is missing or unsupported, the ground falls back to a plain material");
            var fallback = Resources.Load<Material>(DemoPaths.DirtMaterial);
            if (fallback == null)
            {
                fallback = Resources.Load<Material>(DemoPaths.StoneMaterial);
            }
            if (fallback == null)
            {
                return null;
            }
            var plain = new Material(fallback);
            plain.name = "RustGround Fallback";
            if (plain.HasProperty(BaseMapId))
            {
                plain.SetTextureScale(BaseMapId, new Vector2(0.25f, 0.25f));
            }
            if (plain.HasProperty(BaseColorId))
            {
                plain.SetColor(BaseColorId, _fallbackColor);
            }
            return plain;
        }

        private void PushLayout()
        {
            float width = _grid.Width * _grid.CellSize;
            float depth = _grid.Height * _grid.CellSize;
            _material.SetVector(RustMaskStId, new Vector4(1f / width, 1f / depth, -_grid.MinX / width, -_grid.MinZ / depth));
            _material.SetVector(ValleyId, new Vector4(WorldLayout.SouthZ, WorldLayout.RegionDepth, WorldLayout.RegionCount, 0f));
            _material.SetVector(CampId, new Vector4(WorldLayout.Camp.x, WorldLayout.Camp.z, WorldLayout.CampRadius, 0f));
            for (int i = WorldLayout.RegionCount; i < MouthSlots; i++)
            {
                _material.SetVector(MouthIds[i], new Vector4(0f, -1000f, 1f, 0f));
            }
        }

        private void PushMouths()
        {
            int count = Mathf.Min(WorldLayout.RegionCount, MouthSlots);
            for (int i = 0; i < count; i++)
            {
                Vector3 mouth = WorldLayout.MouthPosition(i);
                float radius = WorldLayout.MouthRadius(i);
                _sense.SetMouth(i, mouth, radius, _veinGlow[i]);
                if (_rustShader)
                {
                    _material.SetVector(MouthIds[i], new Vector4(mouth.x, mouth.z, radius, _veinGlow[i]));
                }
            }
        }

        private void PushPulse()
        {
            _material.SetVector(PulseId, new Vector4(Time.time, BlightLife.BeatPeriod, BlightLife.BeatWavelength, 0f));
        }

        private void CreateAsh()
        {
            _ashSmoke = ParticleKit.AshSmoke(transform, Resources.Load<Material>(AshSmokeMaterialPath));
            _ashFleckSystem = ParticleKit.AshFlecks(transform, Resources.Load<Material>(AshFleckMaterialPath));
            _ashParams = new ParticleSystem.EmitParams();
            _ashParams.applyShapeToPosition = true;
        }

        private void EmitAsh(Vector3 center, float radius)
        {
            float spread = Mathf.Clamp(radius, 0.4f, 4f);
            int puffs = Mathf.Clamp(Mathf.RoundToInt(_ashPuffs * (0.5f + spread * 0.35f)), 1, 10);
            int flecks = Mathf.Clamp(Mathf.RoundToInt(_ashFlecks * (0.5f + spread * 0.35f)), 2, 40);
            if (_ashSmoke != null)
            {
                for (int i = 0; i < puffs; i++)
                {
                    Vector2 offset = Random.insideUnitCircle * (spread * 0.6f);
                    _ashParams.position = new Vector3(center.x + offset.x, 0.25f, center.z + offset.y);
                    _ashSmoke.Emit(_ashParams, 1);
                }
            }
            if (_ashFleckSystem != null)
            {
                _ashParams.position = new Vector3(center.x, 0.2f, center.z);
                _ashFleckSystem.Emit(_ashParams, flecks);
            }
        }

        private void UpdateVeins(float deltaTime)
        {
            bool changed = false;
            for (int i = 0; i < _veinGlow.Length; i++)
            {
                bool alive = _grid.IsRegionAlive(i);
                float target = alive ? 1f : 0f;
                float current = _veinGlow[i];
                if (current == target)
                {
                    continue;
                }
                float seconds = alive ? _veinWakeSeconds : _veinFadeSeconds;
                _veinGlow[i] = Mathf.MoveTowards(current, target, deltaTime / Mathf.Max(0.05f, seconds));
                changed = true;
            }
            if (changed)
            {
                _mapDirty = true;
                PushMouths();
            }
        }

        private void RefreshMap(float deltaTime)
        {
            _mapTimer += deltaTime;
            if (_mapTimer < 1f / Mathf.Max(0.5f, _mapRefreshPerSecond))
            {
                return;
            }
            _mapTimer = 0f;
            var arena = _context != null ? _context.Arena : null;
            for (int w = 0; w < WorldLayout.WallCount; w++)
            {
                bool closed = arena != null ? !arena.IsWallOpen(w) : !_grid.IsRegionCleansed(w);
                if (closed != _map.WallClosed(w))
                {
                    _map.SetWall(w, closed);
                    _mapDirty = true;
                }
            }
            if (_mapDirty)
            {
                _mapDirty = false;
                _map.Refresh(_grid, _veinGlow);
            }
        }

        private void CreateTufts(Bounds area)
        {
            if (!_grassTufts || !SystemInfo.supportsInstancing)
            {
                return;
            }
            var template = Resources.Load<Material>(TuftMaterialPath);
            if (template == null || template.shader == null || !template.shader.isSupported)
            {
                Debug.LogWarning("RustField: " + TuftMaterialPath + " is missing, grass tufts are off");
                return;
            }
            _tuftMaterial = new Material(template);
            _tuftMaterial.name = "GrassTuft Runtime";
            _tuftMaterial.enableInstancing = true;
            _tuftMeshA = GroundMeshes.Tuft(0f, 0.5f, "GrassTuftA");
            _tuftMeshB = GroundMeshes.Tuft(0.5f, 1f, "GrassTuftB");
            var tuftArea = new Bounds(area.center, area.size + new Vector3(1f, 0f, 1f));
            _tufts = new GrassTufts(_grid, tuftArea, _tuftMaterial, _tuftMeshA, _tuftMeshB, _tuftSpacing, _tuftMinHeight, _tuftMaxHeight, _seed + 11);
        }

        private void CreateThorns(Bounds area)
        {
            if (!_ironThorns || !SystemInfo.supportsInstancing)
            {
                return;
            }
            var template = Resources.Load<Material>(BlightMaterials.SinewPath);
            bool living = template != null && template.shader != null && template.shader.isSupported;
            if (!living)
            {
                template = Resources.Load<Material>(ThornMaterialPath);
            }
            if (template == null)
            {
                template = Resources.Load<Material>(DemoPaths.IronMaterial);
            }
            if (template == null || template.shader == null || !template.shader.isSupported)
            {
                Debug.LogWarning("RustField: " + BlightMaterials.SinewPath + " is missing, the tendril field is off");
                return;
            }
            _thornMaterial = new Material(template);
            _thornMaterial.name = "Blight Tendrils Runtime";
            _thornMaterial.enableInstancing = true;
            _thornMeshes = new Mesh[ThornVariants];
            var builder = living ? new MeshBuilder() : null;
            for (int i = 0; i < ThornVariants; i++)
            {
                _thornMeshes[i] = living ? GroundMeshes.Tendrils(builder, _seed + 101 * (i + 1), "BlightTendrils" + i) : GroundMeshes.Thorns(_seed + 101 * (i + 1), "RustThorns" + i);
            }
            _thorns = new RustThorns(_grid, area, _thornMaterial, _thornMeshes, _thornSpacing, _thornMinSize, _thornMaxSize, _seed + 23, _thornNearReach, _thornFarDensity);
        }

        private void ApplyObstacles()
        {
            var arena = _context != null ? _context.Arena : null;
            if (arena == null)
            {
                return;
            }
            int count = arena.ObstacleCount;
            for (int i = 0; i < count; i++)
            {
                arena.GetObstacle(i, out Vector3 center, out float radius);
                if (radius <= 0f)
                {
                    continue;
                }
                if (_tufts != null)
                {
                    _tufts.Block(center, radius + 0.3f);
                }
                if (_thorns != null)
                {
                    _thorns.Block(center, radius + 0.4f);
                }
            }
        }

        private void EmitFlakes()
        {
            int count = _grid.FlakeCount;
            if (count > 0 && _emitFlakes && _context != null && _context.Vfx != null)
            {
                for (int i = 0; i < count; i++)
                {
                    _context.Vfx.Play(VfxKind.RustFlakes, _grid.Flake(i), Vector3.up, _flakeScale);
                }
            }
            _grid.ClearFlakes();
        }

        private void PushRings()
        {
            bool any = false;
            for (int i = 0; i < RustGrid.MaxRings; i++)
            {
                float strength = _grid.RingVisual(i, out Vector4 ring, out Vector2 clip);
                _sense.SetFront(i, ring, strength);
                _strengths[i] = strength;
                _ringMinZ[i] = clip.x;
                _ringMaxZ[i] = clip.y;
                if (strength > 0f)
                {
                    any = true;
                    if (_rustShader)
                    {
                        _material.SetVector(RingIds[i], ring);
                    }
                }
            }
            if (!_rustShader)
            {
                return;
            }
            if (any || _ringsShown)
            {
                _material.SetVector(StrengthId, _strengths);
                _material.SetVector(ZMinId, _ringMinZ);
                _material.SetVector(ZMaxId, _ringMaxZ);
            }
            _ringsShown = any;
        }

        private static void Release(Object target)
        {
            if (target != null)
            {
                Destroy(target);
            }
        }
    }
}
