using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class RustField : MonoBehaviour
    {
        public const string TuftMaterialPath = DemoPaths.Materials + "GrassTuft";
        public const string ThornMaterialPath = DemoPaths.Materials + "RustThorn";
        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const int ThornVariants = 3;

        private static readonly int RustMaskId = Shader.PropertyToID("_RustMask");
        private static readonly int RustMaskStId = Shader.PropertyToID("_RustMaskST");
        private static readonly int StrengthId = Shader.PropertyToID("_CleanseStrength");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int[] RingIds =
        {
            Shader.PropertyToID("_CleanseRing"),
            Shader.PropertyToID("_CleanseRing1"),
            Shader.PropertyToID("_CleanseRing2"),
            Shader.PropertyToID("_CleanseRing3")
        };

        [SerializeField] private int _resolution = 256;
        [SerializeField] private float _groundSize = 150f;
        [SerializeField] private int _groundCells = 24;
        [SerializeField] private float _ticksPerSecond = 12f;
        [SerializeField] private int _seed = 1931;
        [SerializeField] private int _patchCount = 5;
        [SerializeField] private Vector3 _safeCenter = new Vector3(0f, 0f, -3f);
        [SerializeField] private float _safeRadius = 12f;
        [SerializeField] private float _initialSpeed = 0.3f;
        [SerializeField] private float _slowdown = 1.2f;
        [SerializeField] private float _burstSeconds = 2.2f;
        [SerializeField] private float _rampSeconds = 1.6f;
        [SerializeField] private float _matureSeconds = 24f;
        [SerializeField] private float _veinBoost = 2.2f;
        [SerializeField] private float _rootSpeed = 3.2f;
        [SerializeField] private float _regrowDelay = 7f;
        [SerializeField] private float _burnSeconds = 22f;
        [SerializeField] private float _rustFloor = 0.22f;
        [SerializeField] private float _rustSpan = 0.28f;
        [SerializeField] private bool _emitFlakes = true;
        [SerializeField] private float _flakeScale = 0.6f;
        [SerializeField] private bool _grassTufts = true;
        [SerializeField] private float _tuftSpacing = 0.85f;
        [SerializeField] private float _tuftMinHeight = 0.4f;
        [SerializeField] private float _tuftMaxHeight = 0.8f;
        [SerializeField] private bool _ironThorns = true;
        [SerializeField] private float _thornSpacing = 1.6f;
        [SerializeField] private float _thornMinSize = 0.55f;
        [SerializeField] private float _thornMaxSize = 1.2f;
        [SerializeField] private float _mouthClearLimit = 4f;
        [SerializeField] private Color _fallbackColor = new Color(0.3f, 0.32f, 0.2f, 1f);

        private DemoContext _context;
        private RustGrid _grid;
        private Texture2D _mask;
        private byte[] _expanded;
        private Material _material;
        private Mesh _groundMesh;
        private GrassTufts _tufts;
        private Material _tuftMaterial;
        private Mesh _tuftMeshA;
        private Mesh _tuftMeshB;
        private RustThorns _thorns;
        private Material _thornMaterial;
        private Mesh[] _thornMeshes;
        private bool _rustShader;
        private bool _ringsShown;
        private bool _obstaclesApplied;
        private float _accumulator;
        private Vector4 _strengths;

        public float Coverage => _grid != null ? _grid.Coverage : 0f;

        public void Build(DemoContext context)
        {
            _context = context;
            Bounds area = context.PlayArea;
            _grid = new RustGrid(area, _resolution, Settings());
            _grid.StampPatches(_patchCount, _seed, new Vector2(_safeCenter.x, _safeCenter.z), _safeRadius);
            CreateMask();
            CreateGround(area);
            CreateTufts(area);
            CreateThorns(area);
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
                }
            }
            if (_rustShader)
            {
                PushRings();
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
        }

        private RustGrowthSettings Settings()
        {
            var settings = RustGrowthSettings.Default;
            settings.Seed = _seed;
            settings.InitialSpeed = Mathf.Max(0.01f, _initialSpeed);
            settings.Slowdown = Mathf.Max(0f, _slowdown);
            settings.BurstSeconds = _burstSeconds;
            settings.RampSeconds = _rampSeconds;
            settings.MatureSeconds = _matureSeconds;
            settings.VeinBoost = _veinBoost;
            settings.RootSpeed = _rootSpeed;
            settings.RegrowDelay = _regrowDelay;
            settings.BurnSeconds = _burnSeconds;
            return settings;
        }

        private void CreateMask()
        {
            bool twoChannel = SystemInfo.SupportsTextureFormat(TextureFormat.RG16);
            _mask = new Texture2D(_grid.Width, _grid.Height, twoChannel ? TextureFormat.RG16 : TextureFormat.RGBA32, false, true);
            _mask.name = "RustMask";
            _mask.wrapMode = TextureWrapMode.Clamp;
            _mask.filterMode = FilterMode.Bilinear;
            _mask.anisoLevel = 0;
            if (!twoChannel)
            {
                _expanded = new byte[_grid.Width * _grid.Height * 4];
            }
            Upload();
        }

        private void Upload()
        {
            byte[] pixels = _grid.Pixels;
            if (_expanded == null)
            {
                _mask.SetPixelData(pixels, 0);
            }
            else
            {
                int cells = _grid.Width * _grid.Height;
                for (int i = 0; i < cells; i++)
                {
                    _expanded[i * 4] = pixels[i * 2];
                    _expanded[i * 4 + 1] = pixels[i * 2 + 1];
                }
                _mask.SetPixelData(_expanded, 0);
            }
            _mask.Apply(false, false);
            _grid.ClearDirty();
        }

        private void CreateGround(Bounds area)
        {
            var ground = new GameObject("Ground");
            ground.transform.SetParent(transform, false);
            ground.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _groundMesh = GroundMeshes.Ground(new Vector3(area.center.x, 0f, area.center.z), _groundSize, _groundCells);
            ground.AddComponent<MeshFilter>().sharedMesh = _groundMesh;
            var meshRenderer = ground.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = true;
            _material = CreateMaterial();
            meshRenderer.sharedMaterial = _material;
            var box = ground.AddComponent<BoxCollider>();
            box.center = new Vector3(area.center.x, -0.5f, area.center.z);
            box.size = new Vector3(_groundSize, 1f, _groundSize);
        }

        private Material CreateMaterial()
        {
            var template = Resources.Load<Material>(DemoPaths.RustGroundMaterial);
            if (template != null && template.shader != null && template.shader.isSupported)
            {
                var material = new Material(template);
                material.name = "RustGround Runtime";
                float width = _grid.Width * _grid.CellSize;
                float depth = _grid.Height * _grid.CellSize;
                material.SetTexture(RustMaskId, _mask);
                material.SetVector(RustMaskStId, new Vector4(1f / width, 1f / depth, -_grid.MinX / width, -_grid.MinZ / depth));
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
            if (fallback != null)
            {
                var material = new Material(fallback);
                material.name = "RustGround Fallback";
                if (material.HasProperty(BaseMapId))
                {
                    material.SetTextureScale(BaseMapId, new Vector2(0.25f, 0.25f));
                    if (material.GetTexture(BaseMapId) == null && material.HasProperty(BaseColorId))
                    {
                        material.SetColor(BaseColorId, _fallbackColor);
                    }
                }
                return material;
            }
            var shader = Shader.Find(LitShaderName);
            if (shader == null)
            {
                return null;
            }
            var plain = new Material(shader);
            plain.name = "RustGround Plain";
            plain.SetColor(BaseColorId, _fallbackColor);
            return plain;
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
            var template = Resources.Load<Material>(ThornMaterialPath);
            if (template == null)
            {
                template = Resources.Load<Material>(DemoPaths.IronMaterial);
            }
            if (template == null || template.shader == null || !template.shader.isSupported)
            {
                Debug.LogWarning("RustField: " + ThornMaterialPath + " is missing, iron thorns are off");
                return;
            }
            _thornMaterial = new Material(template);
            _thornMaterial.name = "RustThorn Runtime";
            _thornMaterial.enableInstancing = true;
            _thornMeshes = new Mesh[ThornVariants];
            for (int i = 0; i < ThornVariants; i++)
            {
                _thornMeshes[i] = GroundMeshes.Thorns(_seed + 101 * (i + 1), "RustThorns" + i);
            }
            _thorns = new RustThorns(_grid, area, _thornMaterial, _thornMeshes, _thornSpacing, _thornMinSize, _thornMaxSize, _seed + 23);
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
                float strength = _grid.RingVisual(i, out Vector4 ring);
                _strengths[i] = strength;
                if (strength > 0f)
                {
                    any = true;
                    _material.SetVector(RingIds[i], ring);
                }
            }
            if (any || _ringsShown)
            {
                _material.SetVector(StrengthId, _strengths);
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

        public float CleansedFraction => 1f - Coverage;

        public UnityEngine.Texture MapTexture => null;

        public float RegionCoverage(int region)
        {
            return Coverage;
        }

        public void CleanseRegion(int region, UnityEngine.Vector3 origin, float seconds)
        {
            Cleanse(origin, WorldLayout.RegionDepth, seconds);
        }

        public void BurnPatch(UnityEngine.Vector3 center, float radius)
        {
            Cleanse(center, radius, 0.4f);
        }
    }
}
