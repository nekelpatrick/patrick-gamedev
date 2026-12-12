using System;
using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TechDemo
{
    [DefaultExecutionOrder(50)]
    public sealed class CardSystem : MonoBehaviour
    {
        private const int KindCount = (int)UnitKind.Fundidor + 1;
        private const int ProbeCount = 5;
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

        [SerializeField] private int _piecePool = 240;
        [SerializeField] private int _tintVariantsPerKind = 24;
        [SerializeField] private float _normalWrap = 0.65f;
        [SerializeField] private float _normalUpBottom = 0.12f;
        [SerializeField] private float _normalUpTop = 0.45f;
        [SerializeField] private Color _blobColor = new Color(0.03f, 0.022f, 0.016f, 0.62f);
        [SerializeField] private int _blobQueue = 2950;
        [SerializeField] private float _blobFeetScale = 1.05f;
        [SerializeField] private float _blobPadding = 0.22f;
        [SerializeField] private float _blobDepthRatio = 0.55f;
        [SerializeField] private Vector3 _fallbackLightDirection = new Vector3(0.62f, -0.32f, 0.72f);
        [SerializeField] private float _maxLaunchSpeed = 13f;
        [SerializeField] private float _minLaunchSpeed = 1.2f;
        [SerializeField] private float _launchUp = 2.8f;
        [SerializeField] private float _tumble = 5.5f;
        [SerializeField] private float _shardBurst = 3.4f;
        [SerializeField] private float _corpseSettleSeconds = 3f;
        [SerializeField] private float _corpseLifeSeconds = 4.2f;
        [SerializeField] private float _corpseSinkDepth = 0.35f;
        [SerializeField] private float _corpseThickness = 0.09f;
        [SerializeField] private float _shardSettleSeconds = 1.5f;
        [SerializeField] private float _shardThickness = 0.06f;
        [SerializeField] private float _rustCrumbleSeconds = 0.75f;
        [SerializeField] private Color _emberColor = new Color(1f, 0.3f, 0.05f, 1f);
        [SerializeField] private float _emberIntensity = 1.15f;
        [SerializeField] private float _albedoLift = 1.12f;
        [SerializeField] private float _kickScale = 1f;
        [SerializeField] private bool _piecesTakeHits = true;
        [SerializeField] private int _pieceLayer = 0;
        [SerializeField] private int _seed = 1337;

        private readonly List<Object> _owned = new List<Object>(96);
        private readonly CardKindAssets[] _assets = new CardKindAssets[KindCount];
        private CardActor[] _actors = new CardActor[256];
        private int _actorCount;
        private CardPiece[] _active = Array.Empty<CardPiece>();
        private int _activeCount;
        private Stack<CardPiece> _free;
        private Light[] _lights = Array.Empty<Light>();
        private DemoContext _context;
        private Camera _camera;
        private Transform _cameraTransform;
        private SeededRandom _random;
        private Material _cardTemplate;
        private Material _blobMaterial;
        private Mesh _blobMesh;
        private PhysicsMaterial _physicsMaterial;
        private bool _alphaClip;
        private bool _emission;
        private bool _built;

        public static CardSystem Current { get; private set; }

        public Mesh BlobMesh => _blobMesh;

        public Material BlobMaterial => _blobMaterial;

        public int ActiveCards => _actorCount;

        public int ActivePieces => _activeCount;

        public int PieceLayer => _pieceLayer;

        public static CardSystem Ensure(DemoContext context)
        {
            if (Current != null)
            {
                return Current;
            }
            var host = new GameObject("Cards");
            if (context != null && context.Root != null)
            {
                host.transform.SetParent(context.Root, false);
            }
            var system = host.AddComponent<CardSystem>();
            Current = system;
            system.Build(context);
            return system;
        }

        public CardKindAssets Assets(UnitKind kind)
        {
            int index = (int)kind;
            if (index < 0 || index >= KindCount)
            {
                index = 0;
            }
            return _assets[index];
        }

        public float NextRandom()
        {
            return _random != null ? _random.Value() : 0.5f;
        }

        public void Register(CardActor actor)
        {
            if (actor == null || actor.SystemIndex >= 0)
            {
                return;
            }
            if (_actorCount == _actors.Length)
            {
                Array.Resize(ref _actors, _actors.Length * 2);
            }
            actor.SystemIndex = _actorCount;
            _actors[_actorCount] = actor;
            _actorCount++;
        }

        public void Unregister(CardActor actor)
        {
            int index = actor.SystemIndex;
            actor.SystemIndex = -1;
            if (index < 0 || index >= _actorCount || !ReferenceEquals(_actors[index], actor))
            {
                return;
            }
            _actorCount--;
            var last = _actors[_actorCount];
            _actors[_actorCount] = null;
            if (index < _actorCount)
            {
                _actors[index] = last;
                last.SystemIndex = index;
            }
        }

        public void SpawnDeath(CardKindAssets assets, Material material, Vector3 position, Quaternion rotation, float mirror, Vector3 impulse, bool shatter, float facing)
        {
            if (!_built || assets == null || material == null)
            {
                return;
            }
            var launch = Vector3.ClampMagnitude(impulse, _maxLaunchSpeed);
            float heft = Mathf.Sqrt(Mathf.Max(0.25f, assets.Style.Mass));
            launch.x /= heft;
            launch.z /= heft;
            var flat = new Vector3(launch.x, 0f, launch.z);
            float speed = flat.magnitude;
            var direction = speed > 0.05f ? flat / speed : CardView.Right * (facing >= 0f ? -1f : 1f);
            if (speed < _minLaunchSpeed)
            {
                launch.x = direction.x * _minLaunchSpeed;
                launch.z = direction.z * _minLaunchSpeed;
                speed = _minLaunchSpeed;
            }
            launch.y = Mathf.Max(launch.y, _launchUp) + speed * 0.08f;
            var body = assets.BodyCenter;
            var bodyCenter = position + rotation * new Vector3(body.x * mirror, body.y, 0f);
            if (shatter && assets.Layouts != null && assets.Layouts.Length > 0)
            {
                var layout = assets.Layouts[_random.Range(0, assets.Layouts.Length)];
                if (layout.Count > 0)
                {
                    SpawnShards(assets, layout, material, position, rotation, mirror, launch, direction, bodyCenter);
                    return;
                }
            }
            var piece = TakePiece();
            if (piece == null)
            {
                return;
            }
            var spin = Vector3.Cross(Vector3.up, direction) * (_tumble * _random.Range(0.75f, 1.25f)) + RandomVector(1.2f);
            var size = new Vector3(assets.BodySize.x * 0.72f, assets.BodySize.y * 0.9f, _corpseThickness);
            float mass = (6f + 4f * assets.Height) * assets.Style.Mass;
            piece.Spawn(CardPieceMode.Corpse, assets.PieceMesh, assets.PieceMaterial(material), bodyCenter, rotation, mirror, size, mass, launch, spin, _corpseSettleSeconds, _corpseLifeSeconds, _corpseSinkDepth, _kickScale, 0.45f + 0.2f * assets.Height, _piecesTakeHits);
        }

        private void SpawnShards(CardKindAssets assets, CardShardLayout layout, Material material, Vector3 position, Quaternion rotation, float mirror, Vector3 launch, Vector3 direction, Vector3 bodyCenter)
        {
            bool rust = assets.Style.Rust;
            var shardMaterial = rust && layout.Material != null ? layout.Material : assets.PieceMaterial(material);
            var mode = rust ? CardPieceMode.RustShard : CardPieceMode.Shard;
            for (int i = 0; i < layout.Count; i++)
            {
                var piece = TakePiece();
                if (piece == null)
                {
                    break;
                }
                var local = layout.Centers[i];
                float depth = (i & 1) == 0 ? -0.035f : 0.035f;
                var world = position + rotation * new Vector3(local.x * mirror, local.y, depth);
                var outward = world - bodyCenter;
                outward.y *= 0.4f;
                if (outward.sqrMagnitude < 0.0001f)
                {
                    outward = direction;
                }
                outward.Normalize();
                var velocity = launch * 0.75f + outward * (_shardBurst * _random.Range(0.7f, 1.3f)) + Vector3.up * _random.Range(0.6f, 2.2f);
                var spin = RandomVector(_random.Range(5f, 12f));
                var size = layout.Sizes[i];
                float mass = (1f + size.x * size.y * 6f) * assets.Style.Mass;
                float settle;
                float life;
                if (rust)
                {
                    settle = _shardSettleSeconds + _random.Range(-0.25f, 0.35f);
                    life = settle + _rustCrumbleSeconds;
                }
                else
                {
                    settle = _corpseSettleSeconds * 0.8f + _random.Range(-0.2f, 0.2f);
                    life = settle + (_corpseLifeSeconds - _corpseSettleSeconds);
                }
                piece.Spawn(mode, layout.Meshes[i], shardMaterial, world, rotation, mirror, size, mass, velocity, spin, settle, life, 0.35f, _kickScale, 0.3f, _piecesTakeHits);
            }
            if (rust && _context != null && _context.Vfx != null)
            {
                _context.Vfx.Play(VfxKind.Embers, bodyCenter, Vector3.up, 0.6f + 0.2f * assets.Height);
            }
        }

        private void LateUpdate()
        {
            if (!_built)
            {
                return;
            }
            if (_camera == null || !_camera.isActiveAndEnabled)
            {
                var rigCamera = RigCamera();
                if (rigCamera != null)
                {
                    _camera = rigCamera;
                    _cameraTransform = rigCamera.transform;
                }
            }
            var light = MainLight();
            CardView.Refresh(_camera != null ? _cameraTransform : null, light != null ? light.transform : null, _fallbackLightDirection);
            float dt = Time.deltaTime;
            float time = Time.time;
            for (int i = 0; i < _actorCount; i++)
            {
                _actors[i].Tick(dt, time);
            }
            var vfx = _context != null ? _context.Vfx : null;
            for (int i = _activeCount - 1; i >= 0; i--)
            {
                var piece = _active[i];
                if (piece.Tick(dt, vfx))
                {
                    continue;
                }
                piece.Despawn();
                _activeCount--;
                _active[i] = _active[_activeCount];
                _active[_activeCount] = null;
                _free.Push(piece);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _activeCount; i++)
            {
                _active[i].Forget();
            }
            _activeCount = 0;
            for (int i = 0; i < _owned.Count; i++)
            {
                CardArt.Release(_owned[i]);
            }
            _owned.Clear();
            if (ReferenceEquals(Current, this))
            {
                Current = null;
                CardView.Reset();
                CardFactory.ClearPools();
            }
        }

        private void Build(DemoContext context)
        {
            _context = context;
            _random = new SeededRandom(_seed);
            _camera = RigCamera();
            if (_camera == null)
            {
                _camera = Camera.main;
            }
            _cameraTransform = _camera != null ? _camera.transform : null;
            CacheLights();
            LoadTemplate();
            _blobMesh = Own(CardMeshes.Blob());
            _blobMaterial = BuildBlobMaterial();
            _physicsMaterial = Own(new PhysicsMaterial("Card Piece"));
            _physicsMaterial.dynamicFriction = 0.65f;
            _physicsMaterial.staticFriction = 0.75f;
            _physicsMaterial.bounciness = 0.08f;
            _physicsMaterial.frictionCombine = PhysicsMaterialCombine.Average;
            _physicsMaterial.bounceCombine = PhysicsMaterialCombine.Minimum;
            for (int i = 0; i < KindCount; i++)
            {
                _assets[i] = BuildKind((UnitKind)i);
            }
            BuildPieces();
            EnsureGround(context);
            var light = MainLight();
            CardView.Refresh(_cameraTransform, light != null ? light.transform : null, _fallbackLightDirection);
            _built = true;
        }

        private Camera RigCamera()
        {
            if (_context == null || _context.CameraRig == null)
            {
                return null;
            }
            return _context.CameraRig.Camera;
        }

        private void CacheLights()
        {
            var found = FindObjectsByType<Light>();
            int count = 0;
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i].type == LightType.Directional)
                {
                    count++;
                }
            }
            _lights = new Light[count];
            count = 0;
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i].type == LightType.Directional)
                {
                    _lights[count] = found[i];
                    count++;
                }
            }
        }

        private Light MainLight()
        {
            var sun = RenderSettings.sun;
            if (sun != null && sun.isActiveAndEnabled && sun.intensity > 0.001f)
            {
                return sun;
            }
            Light best = null;
            float brightest = 0f;
            for (int i = 0; i < _lights.Length; i++)
            {
                var light = _lights[i];
                if (light == null || !light.isActiveAndEnabled || light.intensity <= brightest)
                {
                    continue;
                }
                best = light;
                brightest = light.intensity;
            }
            return best;
        }

        private void LoadTemplate()
        {
            _cardTemplate = Resources.Load<Material>(DemoPaths.CardMaterial);
            if (_cardTemplate == null)
            {
                _cardTemplate = Resources.Load<Material>(DemoPaths.StoneMaterial);
            }
            if (_cardTemplate == null)
            {
                _cardTemplate = Resources.Load<Material>(DemoPaths.WoodMaterial);
            }
            if (_cardTemplate == null)
            {
                _cardTemplate = Resources.Load<Material>(DemoPaths.IronMaterial);
            }
            if (_cardTemplate == null)
            {
                var pipeline = GraphicsSettings.currentRenderPipeline;
                if (pipeline != null)
                {
                    _cardTemplate = pipeline.defaultMaterial;
                }
            }
            if (_cardTemplate == null)
            {
                Debug.LogWarning("CardSystem: no Card material found, cards are hidden.");
                return;
            }
            _alphaClip = _cardTemplate.IsKeywordEnabled("_ALPHATEST_ON");
            _emission = _cardTemplate.IsKeywordEnabled("_EMISSION") && _cardTemplate.HasProperty(EmissionColorId);
            if (!_alphaClip)
            {
                Debug.LogWarning("CardSystem: the Card material has no alpha clipping, cards fall back to plain colors.");
            }
        }

        private Material BuildBlobMaterial()
        {
            var template = Resources.Load<Material>(DemoPaths.FxAlphaMaterial);
            if (template == null)
            {
                return null;
            }
            var material = Own(new Material(template));
            material.name = "Card Blob";
            var texture = Own(CardArt.BlobTexture());
            if (material.HasProperty(BaseMapId))
            {
                material.SetTexture(BaseMapId, texture);
            }
            if (material.HasProperty(MainTexId))
            {
                material.SetTexture(MainTexId, texture);
            }
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, _blobColor);
            }
            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, _blobColor);
            }
            if (template.renderQueue > 2500)
            {
                material.renderQueue = Mathf.Max(2501, _blobQueue);
            }
            return material;
        }

        private CardKindAssets BuildKind(UnitKind kind)
        {
            var style = CardKindStyle.For(kind);
            var assets = new CardKindAssets(kind, style, Mathf.Max(1, _tintVariantsPerKind), _owned);
            var texture = Resources.Load<Texture2D>(DemoPaths.CharacterTexture(kind));
            float aspect = texture != null && texture.height > 0 ? (float)texture.width / texture.height : 0.62f;
            assets.Texture = texture;
            assets.Aspect = aspect;
            assets.Height = style.Height;
            assets.Width = style.Height * aspect;
            bool analyzed = false;
            if (texture != null)
            {
                try
                {
                    analyzed = CardArt.Analyze(texture, assets);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("CardSystem: could not read " + kind + " art, using default proportions. " + exception.Message);
                    assets.Analyzed = false;
                }
            }
            bool textured = texture != null && _alphaClip;
            if (!textured)
            {
                float half = 0.2f / aspect;
                assets.MinU = Mathf.Clamp01(assets.PivotU - half);
                assets.MaxU = Mathf.Clamp01(assets.PivotU + half);
            }
            Texture2D mask = null;
            if (_emission && textured && analyzed && assets.EmberCoverage >= 0.002f && assets.Ember != null)
            {
                mask = Own(CardArt.MaskTexture("Card Glow " + kind, assets.Ember, assets.EmberWidth, assets.EmberHeight, style.GlowFloor));
            }
            var material = BuildCardMaterial(kind, style, textured ? texture : null, mask);
            assets.BaseMaterial = material;
            assets.BaseColor = material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white;
            assets.Emission = _emission && material != null;
            assets.HasMask = mask != null;
            float minX = (assets.MinU - assets.PivotU) * assets.Width;
            float maxX = (assets.MaxU - assets.PivotU) * assets.Width;
            assets.CardMesh = Own(CardMeshes.Card(minX, maxX, assets.Height, assets.MinU, assets.MaxU, _normalWrap, _normalUpBottom, _normalUpTop));
            var center = new Vector2((minX + maxX) * 0.5f, assets.Height * 0.5f);
            assets.BodyCenter = center;
            assets.BodySize = new Vector2(maxX - minX, assets.Height);
            assets.PieceMesh = Own(CardMeshes.Quad(minX - center.x, maxX - center.x, -center.y, center.y, assets.MinU, assets.MaxU, true));
            float feet = Mathf.Max(0.1f, (assets.FeetMaxU - assets.FeetMinU) * assets.Width);
            assets.BlobWidth = feet * _blobFeetScale + _blobPadding * (assets.Height / 1.8f);
            assets.BlobDepth = assets.BlobWidth * _blobDepthRatio + 0.1f;
            var layouts = new CardShardLayout[3];
            for (int i = 0; i < layouts.Length; i++)
            {
                var layout = CardShardLayout.Build(assets, 3 + i, _random, true, _shardThickness);
                for (int m = 0; m < layout.Count; m++)
                {
                    Own(layout.Meshes[m]);
                }
                if (style.Rust && assets.Emission && textured)
                {
                    int crackHeight = Mathf.Clamp(Mathf.RoundToInt(128f / aspect), 16, 256);
                    var cracks = Own(CardArt.CrackTexture("Card Cracks " + kind, layout.Seeds, aspect, assets.Ember, assets.EmberWidth, assets.EmberHeight, 128, crackHeight, 0.05f));
                    var shardMaterial = CardKindAssets.SingleSided(material, _owned);
                    shardMaterial.name = "Card Shard " + kind;
                    shardMaterial.SetTexture(EmissionMapId, cracks);
                    shardMaterial.SetColor(EmissionColorId, _emberColor * _emberIntensity);
                    layout.Material = shardMaterial;
                }
                layouts[i] = layout;
            }
            assets.Layouts = layouts;
            assets.ReleaseAnalysis();
            return assets;
        }

        private Material BuildCardMaterial(UnitKind kind, CardKindStyle style, Texture2D texture, Texture2D mask)
        {
            if (_cardTemplate == null)
            {
                return null;
            }
            var material = Own(new Material(_cardTemplate));
            material.name = "Card " + kind;
            if (texture != null)
            {
                if (material.HasProperty(BaseMapId))
                {
                    material.SetTexture(BaseMapId, texture);
                }
                else
                {
                    material.mainTexture = texture;
                }
                if (material.HasProperty(BaseColorId))
                {
                    var color = material.GetColor(BaseColorId);
                    material.SetColor(BaseColorId, new Color(color.r * _albedoLift, color.g * _albedoLift, color.b * _albedoLift, color.a));
                }
            }
            else
            {
                if (material.HasProperty(BaseMapId))
                {
                    material.SetTexture(BaseMapId, null);
                }
                if (material.HasProperty(BumpMapId))
                {
                    material.SetTexture(BumpMapId, null);
                }
                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, style.Fallback);
                }
            }
            if (_emission)
            {
                material.SetColor(EmissionColorId, Color.black);
                material.SetTexture(EmissionMapId, mask);
            }
            return material;
        }

        private void BuildPieces()
        {
            var root = new GameObject("Card Pieces").transform;
            root.SetParent(transform, false);
            int count = Mathf.Max(8, _piecePool);
            int layer = Mathf.Clamp(_pieceLayer, 0, 31);
            _active = new CardPiece[count];
            _free = new Stack<CardPiece>(count);
            for (int i = 0; i < count; i++)
            {
                _free.Push(new CardPiece(root, _physicsMaterial, layer));
            }
        }

        private CardPiece TakePiece()
        {
            if (_free == null)
            {
                return null;
            }
            if (_free.Count > 0)
            {
                var piece = _free.Pop();
                _active[_activeCount] = piece;
                _activeCount++;
                return piece;
            }
            int oldest = -1;
            float age = -1f;
            for (int i = 0; i < _activeCount; i++)
            {
                if (_active[i].Age > age)
                {
                    age = _active[i].Age;
                    oldest = i;
                }
            }
            if (oldest < 0)
            {
                return null;
            }
            var reused = _active[oldest];
            reused.Despawn();
            return reused;
        }

        private void EnsureGround(DemoContext context)
        {
            var area = context != null ? context.PlayArea : new Bounds(Vector3.zero, new Vector3(64f, 12f, 64f));
            Physics.SyncTransforms();
            var hits = new RaycastHit[8];
            for (int i = 0; i < ProbeCount; i++)
            {
                float x = i == 0 ? 0f : (i % 2 == 0 ? 0.3f : -0.3f);
                float z = i == 0 ? 0f : (i < 3 ? 0.3f : -0.3f);
                var origin = new Vector3(area.center.x + area.extents.x * x, area.center.y + area.extents.y + 20f, area.center.z + area.extents.z * z);
                int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, area.size.y + 60f, ~0, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < count; h++)
                {
                    if (Mathf.Abs(hits[h].point.y) < 0.35f)
                    {
                        return;
                    }
                }
            }
            var ground = new GameObject("Card Ground");
            ground.transform.SetParent(transform, false);
            ground.transform.position = new Vector3(area.center.x, -0.5f, area.center.z);
            var box = ground.AddComponent<BoxCollider>();
            box.size = new Vector3(area.size.x + 40f, 1f, area.size.z + 40f);
        }

        private Vector3 RandomVector(float magnitude)
        {
            var value = new Vector3(_random.Range(-1f, 1f), _random.Range(-1f, 1f), _random.Range(-1f, 1f));
            if (value.sqrMagnitude < 0.0001f)
            {
                value = Vector3.up;
            }
            return value.normalized * magnitude;
        }

        private T Own<T>(T asset) where T : Object
        {
            if (asset != null)
            {
                _owned.Add(asset);
            }
            return asset;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            Current = null;
        }
    }
}
