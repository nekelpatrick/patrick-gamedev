using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class CardPiece : IHittable
    {
        private const float RimOffset = 0.012f;
        private const float RimCutoffFloor = 0.02f;
        private const float SmearGrowSeconds = 0.5f;
        private const float SmearWidth = 0.95f;
        private const float SmearLength = 1.35f;
        private const float AshFall = 12f;
        private const int ShedLimit = 24;
        private static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private const float LandHeight = 0.45f;
        private const float LandDelay = 0.15f;
        private const float LandRiseLimit = 0.5f;
        private const float LandFallLimit = -1f;
        private const float FallLimit = -4f;
        private const float StuckGrace = 1.5f;
        private const float PatchHeight = 0.02f;
        private const float PatchGrowRate = 2.5f;
        private const float PatchWidth = 1.2f;
        private const float PatchLength = 1.1f;
        private const float FaceLimitDegrees = 60f;

        private readonly GameObject _host;
        private readonly Transform _transform;
        private readonly Rigidbody _body;
        private readonly BoxCollider _box;
        private readonly Transform _meshTransform;
        private readonly MeshFilter _filter;
        private readonly MeshRenderer _renderer;
        private readonly Transform _patch;
        private readonly MeshRenderer _patchRenderer;
        private readonly Transform _rimTransform;
        private readonly MeshFilter _rimFilter;
        private readonly MeshRenderer _rimRenderer;
        private readonly MaterialPropertyBlock _block;
        private readonly PhysicsMaterial _defaultPhysics;
        private readonly Material _defaultPatch;
        private CardCharStyle _char;
        private CardBurnMap _burn;
        private SeededRandom _random;
        private Color _charBase = Color.white;
        private Vector4 _uvToLocal;
        private Vector3 _smearAt;
        private Quaternion _smearRotation = Quaternion.identity;
        private float _smearDelay;
        private float _burnProgress;
        private float _consumedAt = -1f;
        private float _flickerPhase;
        private bool _blockSet;
        private float _settle;
        private float _life;
        private float _sinkDepth;
        private float _sinkStart;
        private float _sinkAge;
        private float _mirror = 1f;
        private float _kick = 1f;
        private float _dustScale = 0.5f;
        private Vector2 _patchSize = Vector2.one;
        private float _patchGrow;
        private float _flightStart;
        private bool _patchShown;
        private bool _landed;
        private bool _sinking;
        private bool _registered;

        public CardPiece(Transform parent, PhysicsMaterial material, int layer) : this(parent, material, layer, null, null)
        {
        }

        public CardPiece(Transform parent, PhysicsMaterial material, int layer, Mesh patchMesh, Material patchMaterial)
        {
            _host = new GameObject("Card Piece");
            _host.SetActive(false);
            _host.layer = layer;
            _transform = _host.transform;
            _transform.SetParent(parent, false);
            _body = _host.AddComponent<Rigidbody>();
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _body.linearDamping = 0.05f;
            _body.angularDamping = 0.3f;
            _body.maxAngularVelocity = 30f;
            _box = _host.AddComponent<BoxCollider>();
            _box.sharedMaterial = material;
            var meshHost = new GameObject("Mesh");
            meshHost.layer = layer;
            _meshTransform = meshHost.transform;
            _meshTransform.SetParent(_transform, false);
            _filter = meshHost.AddComponent<MeshFilter>();
            _renderer = meshHost.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.On;
            _renderer.receiveShadows = true;
            _renderer.renderingLayerMask = CardSystem.CardRenderingLayers;
            var rimHost = new GameObject("Char Rim");
            rimHost.layer = layer;
            _rimTransform = rimHost.transform;
            _rimTransform.SetParent(_meshTransform, false);
            _rimFilter = rimHost.AddComponent<MeshFilter>();
            _rimRenderer = rimHost.AddComponent<MeshRenderer>();
            _rimRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _rimRenderer.receiveShadows = false;
            _rimRenderer.lightProbeUsage = LightProbeUsage.Off;
            _rimRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _rimRenderer.renderingLayerMask = CardSystem.CardRenderingLayers;
            _rimRenderer.enabled = false;
            _block = new MaterialPropertyBlock();
            _defaultPhysics = material;
            _defaultPatch = patchMaterial;
            if (patchMesh == null || patchMaterial == null)
            {
                return;
            }
            var patchHost = new GameObject("Card Patch");
            patchHost.layer = layer;
            _patch = patchHost.transform;
            _patch.SetParent(parent, false);
            var patchFilter = patchHost.AddComponent<MeshFilter>();
            patchFilter.sharedMesh = patchMesh;
            _patchRenderer = patchHost.AddComponent<MeshRenderer>();
            _patchRenderer.sharedMaterial = patchMaterial;
            _patchRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _patchRenderer.receiveShadows = false;
            _patchRenderer.lightProbeUsage = LightProbeUsage.Off;
            _patchRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _patchRenderer.enabled = false;
        }

        public bool Active { get; private set; }

        public float Age { get; private set; }

        public CardPieceMode Mode { get; private set; }

        public bool ShowsCard => Active && _renderer.enabled;

        public void SpawnChar(CardKindAssets assets, in CardCharStyle style, PhysicsMaterial physics, Material ash, SeededRandom random, Vector3 position, Quaternion rotation, float mirror, Vector3 colliderSize, float mass, Vector3 velocity, Vector3 angularVelocity, float kick, float dustScale, bool hittable)
        {
            float crumble = style.CrumbleSeconds;
            Spawn(CardPieceMode.Char, assets.PieceMesh, assets.CharMaterial, position, rotation, mirror, colliderSize, mass, velocity, angularVelocity, crumble, crumble + style.SmearSeconds, 0f, kick, dustScale, hittable);
            _char = style;
            _burn = assets.Burn;
            _random = random;
            _burnProgress = 0f;
            _flickerPhase = random != null ? random.Range(0f, 6.28f) : 0f;
            if (physics != null)
            {
                _box.sharedMaterial = physics;
            }
            _body.angularDamping = 0.6f;
            if (_patchRenderer != null && ash != null)
            {
                _patchRenderer.sharedMaterial = ash;
            }
            var source = assets.CharMaterial;
            _charBase = source.HasProperty(BaseColorId) ? source.GetColor(BaseColorId) : Color.white;
            _uvToLocal = new Vector4(assets.Width, -assets.PivotU * assets.Width - assets.BodyCenter.x, assets.Height, -assets.BodyCenter.y);
            if (assets.CharRimMaterial != null)
            {
                _rimFilter.sharedMesh = assets.PieceMesh;
                _rimRenderer.sharedMaterial = assets.CharRimMaterial;
                _rimRenderer.enabled = true;
            }
            ShadeChar(0f);
        }

        public void Spawn(CardPieceMode mode, Mesh mesh, Material material, Vector3 position, Quaternion rotation, float mirror, Vector3 colliderSize, float mass, Vector3 velocity, Vector3 angularVelocity, float settle, float life, float sinkDepth, float kick, float dustScale, bool hittable)
        {
            Mode = mode;
            Age = 0f;
            _consumedAt = -1f;
            _burn = null;
            _rimRenderer.enabled = false;
            _renderer.enabled = true;
            if (_blockSet)
            {
                _renderer.SetPropertyBlock(null);
                _rimRenderer.SetPropertyBlock(null);
                if (_patchRenderer != null)
                {
                    _patchRenderer.SetPropertyBlock(null);
                }
                _blockSet = false;
            }
            _box.sharedMaterial = _defaultPhysics;
            _body.angularDamping = 0.3f;
            if (_patchRenderer != null)
            {
                _patchRenderer.sharedMaterial = _defaultPatch;
            }
            _settle = settle;
            _life = Mathf.Max(settle + 0.1f, life);
            _sinkDepth = sinkDepth;
            _mirror = mirror >= 0f ? 1f : -1f;
            _kick = kick;
            _dustScale = dustScale;
            _flightStart = 0f;
            _landed = false;
            _sinking = false;
            _patchSize = new Vector2(colliderSize.x, colliderSize.y);
            _patchGrow = 0f;
            _patchShown = false;
            if (_patchRenderer != null)
            {
                _patchRenderer.enabled = false;
            }
            _filter.sharedMesh = mesh;
            _renderer.sharedMaterial = material;
            _meshTransform.localPosition = Vector3.zero;
            _meshTransform.localRotation = Quaternion.identity;
            _meshTransform.localScale = new Vector3(_mirror, 1f, 1f);
            _box.size = colliderSize;
            _box.center = Vector3.zero;
            _box.enabled = true;
            _body.isKinematic = false;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.mass = Mathf.Max(0.1f, mass);
            _transform.SetPositionAndRotation(position, rotation);
            _host.SetActive(true);
            _body.linearVelocity = velocity;
            _body.angularVelocity = angularVelocity;
            _body.WakeUp();
            if (hittable)
            {
                Hittables.Register(_box, this);
                _registered = true;
            }
            Active = true;
        }

        public bool Tick(float dt, VfxLibrary vfx)
        {
            if (Mode == CardPieceMode.Char)
            {
                return TickChar(dt, vfx);
            }
            Age += dt;
            var position = _transform.position;
            if (position.y < FallLimit)
            {
                return false;
            }
            _meshTransform.rotation = CardFrameMath.FaceLimit(_transform.rotation, CardView.ToCamera, FaceLimitDegrees);
            if (!_sinking)
            {
                if (!_landed && Lands(Age - _flightStart, position.y, _body.linearVelocity.y))
                {
                    _landed = true;
                    if (Mode == CardPieceMode.Corpse)
                    {
                        _patchShown = true;
                    }
                    if (vfx != null && Mode != CardPieceMode.RustShard)
                    {
                        vfx.Play(VfxKind.Dust, new Vector3(position.x, 0.05f, position.z), Vector3.up, _dustScale);
                    }
                }
                if (Age >= _settle && (_landed || Age >= _settle + StuckGrace))
                {
                    BeginSink(vfx, position);
                }
                if (_patchShown)
                {
                    PlacePatch(dt, position, 1f);
                }
                return true;
            }
            float span = Mathf.Max(0.05f, _life - _settle);
            float k = (Age - _sinkAge) / span;
            if (k >= 1f)
            {
                return false;
            }
            if (Mode == CardPieceMode.RustShard)
            {
                float scale = Mathf.Max(0.02f, 1f - k * k);
                _meshTransform.localScale = new Vector3(_mirror * scale, scale, scale);
                position.y = _sinkStart - 0.25f * k;
            }
            else
            {
                position.y = _sinkStart - _sinkDepth * k * k;
            }
            _transform.position = position;
            if (_patchShown)
            {
                PlacePatch(dt, position, 1f - k);
            }
            return true;
        }

        public void TakeHit(in HitInfo hit)
        {
            if (!Active || _sinking || _consumedAt >= 0f)
            {
                return;
            }
            var direction = hit.Direction;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = _transform.position - hit.Point;
                direction.y = 0f;
            }
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector3.forward;
            }
            direction.Normalize();
            float force = Mathf.Clamp(hit.Force, 2f, 12f) * _kick;
            var change = direction * force + Vector3.up * (1.5f + force * 0.25f);
            var point = _box.ClosestPoint(hit.Point);
            _body.AddForceAtPosition(change * _body.mass, point, ForceMode.Impulse);
            _landed = false;
            if (Mode != CardPieceMode.Char && Age > _settle - 0.8f)
            {
                Age = Mathf.Max(0f, _settle - 0.8f);
            }
            _flightStart = Age;
            _patchShown = false;
            _patchGrow = 0f;
            if (_patchRenderer != null)
            {
                _patchRenderer.enabled = false;
            }
        }

        public static bool Lands(float flightSeconds, float height, float verticalSpeed)
        {
            return flightSeconds > LandDelay && height < LandHeight && verticalSpeed > LandFallLimit && verticalSpeed < LandRiseLimit;
        }

        public void Despawn()
        {
            Forget();
            Active = false;
            _sinking = false;
            _patchShown = false;
            _rimRenderer.enabled = false;
            if (_patchRenderer != null)
            {
                _patchRenderer.enabled = false;
            }
            _host.SetActive(false);
        }

        public void Forget()
        {
            if (_registered)
            {
                Hittables.Unregister(_box);
                _registered = false;
            }
        }

        private bool TickChar(float dt, VfxLibrary vfx)
        {
            Age += dt;
            if (_consumedAt >= 0f)
            {
                float since = Age - _consumedAt;
                if (since >= _char.SmearSeconds)
                {
                    return false;
                }
                ShowSmear(since);
                return true;
            }
            var position = _transform.position;
            if (position.y < FallLimit)
            {
                return false;
            }
            _meshTransform.rotation = CardFrameMath.FaceLimit(_transform.rotation, CardView.ToCamera, FaceLimitDegrees);
            float toward = Vector3.Dot(_meshTransform.forward, CardView.ToCamera);
            _rimTransform.localPosition = new Vector3(0f, 0f, toward >= 0f ? -RimOffset : RimOffset);
            if (!_landed && Lands(Age - _flightStart, position.y, _body.linearVelocity.y))
            {
                _landed = true;
                if (vfx != null)
                {
                    vfx.Play(VfxKind.Dust, new Vector3(position.x, 0.05f, position.z), Vector3.up, _dustScale);
                }
            }
            float progress = CardBurn.Progress(Age, _char.Delay, _char.Seconds);
            if (progress > _burnProgress)
            {
                Shed(vfx, _burnProgress, progress, position);
                _burnProgress = progress;
            }
            ShadeChar(progress);
            if (progress >= 1f)
            {
                Consume(vfx, position);
            }
            return true;
        }

        private void ShadeChar(float progress)
        {
            float cutoff = CardBurn.Cutoff(progress);
            var color = Color.Lerp(_charBase, _char.CharColor, CardBurn.Scorch(progress, _char.ScorchShare));
            color.a = _charBase.a;
            var heat = _char.Heat * CardBurn.Heat(progress);
            heat.a = 1f;
            _block.Clear();
            _block.SetFloat(CutoffId, cutoff);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(EmissionColorId, heat);
            _renderer.SetPropertyBlock(_block);
            _blockSet = true;
            if (!_rimRenderer.enabled)
            {
                return;
            }
            float flicker = 0.8f + 0.2f * Mathf.Sin(Age * 31f + _flickerPhase);
            var rim = _char.Rim * (flicker * Mathf.Clamp01(progress * 10f));
            rim.a = 1f;
            _block.SetFloat(CutoffId, Mathf.Max(RimCutoffFloor, cutoff - _char.RimBand));
            _block.SetColor(BaseColorId, _char.CharColor);
            _block.SetColor(EmissionColorId, rim);
            _rimRenderer.SetPropertyBlock(_block);
        }

        private void Shed(VfxLibrary vfx, float from, float to, Vector3 center)
        {
            if (vfx == null || _burn == null || _random == null)
            {
                return;
            }
            float low = CardBurn.BurnedKey(from);
            float high = CardBurn.BurnedKey(to);
            float share = _burn.Share(low, high);
            if (share <= 0f)
            {
                return;
            }
            var velocity = _body.isKinematic ? Vector3.zero : _body.linearVelocity;
            int flakes = Mathf.Min(ShedLimit, Count(share * _char.Flakes));
            for (int i = 0; i < flakes; i++)
            {
                if (Front(low, high, out var point))
                {
                    vfx.CharFlake(point, velocity * 0.35f + (point - center) * 0.8f);
                }
            }
            int ash = Mathf.Min(ShedLimit, Count(share * _char.AshPuffs));
            for (int i = 0; i < ash; i++)
            {
                if (Front(low, high, out var point))
                {
                    vfx.CharAsh(point, velocity);
                }
            }
            int embers = Mathf.Min(ShedLimit, Count(share * _char.Embers));
            for (int i = 0; i < embers; i++)
            {
                if (Front(low, high, out var point))
                {
                    vfx.CharEmber(point, velocity);
                }
            }
        }

        private bool Front(float low, float high, out Vector3 point)
        {
            if (!_burn.Sample(low, high, _random.Value(), out var uv))
            {
                point = _transform.position;
                return false;
            }
            var local = new Vector3(uv.x * _uvToLocal.x + _uvToLocal.y, uv.y * _uvToLocal.z + _uvToLocal.w, 0f);
            point = _meshTransform.TransformPoint(local);
            return true;
        }

        private int Count(float expected)
        {
            int whole = (int)expected;
            return _random.Value() < expected - whole ? whole + 1 : whole;
        }

        private void Consume(VfxLibrary vfx, Vector3 position)
        {
            _consumedAt = Age;
            _renderer.enabled = false;
            _rimRenderer.enabled = false;
            Forget();
            _box.enabled = false;
            _body.interpolation = RigidbodyInterpolation.None;
            _body.isKinematic = true;
            if (vfx != null && _random != null)
            {
                int puffs = Mathf.Max(2, Mathf.RoundToInt(_char.AshPuffs * 0.2f));
                for (int i = 0; i < puffs; i++)
                {
                    var offset = new Vector3(_random.Range(-0.2f, 0.2f), _random.Range(-0.15f, 0.25f), _random.Range(-0.1f, 0.1f));
                    vfx.CharAsh(position + offset, Vector3.zero);
                    vfx.CharFlake(position + offset, Vector3.zero);
                }
            }
            float height = Mathf.Max(0f, position.y);
            _smearDelay = Mathf.Min(0.6f, Mathf.Sqrt(2f * height / AshFall));
            _smearAt = new Vector3(position.x, PatchHeight, position.z);
            var across = CardView.Right;
            across.y = 0f;
            _smearRotation = across.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(across.normalized, Vector3.up) : Quaternion.identity;
            ShowSmear(0f);
        }

        private void ShowSmear(float since)
        {
            if (_patchRenderer == null)
            {
                return;
            }
            float grow = Mathf.Clamp01((since - _smearDelay) / SmearGrowSeconds);
            if (grow <= 0f)
            {
                if (_patchRenderer.enabled)
                {
                    _patchRenderer.enabled = false;
                }
                return;
            }
            float span = Mathf.Max(0.1f, _char.SmearSeconds);
            float fade = 1f - Mathf.Clamp01((since - span * 0.55f) / (span * 0.45f));
            float size = Mathf.Sqrt(grow);
            _patch.SetPositionAndRotation(_smearAt, _smearRotation);
            _patch.localScale = new Vector3(_patchSize.x * SmearWidth * size, 1f, _patchSize.x * SmearLength * size);
            var color = _char.Ash;
            color.a *= fade;
            _block.Clear();
            _block.SetColor(BaseColorId, color);
            _patchRenderer.SetPropertyBlock(_block);
            _blockSet = true;
            if (!_patchRenderer.enabled)
            {
                _patchRenderer.enabled = true;
            }
        }

        private void PlacePatch(float dt, Vector3 position, float fade)
        {
            if (_patch == null)
            {
                return;
            }
            _patchGrow = Mathf.Min(1f, _patchGrow + dt * PatchGrowRate);
            float size = _patchGrow * Mathf.Clamp01(fade);
            var up = _transform.up;
            float along = Mathf.Sqrt(up.x * up.x + up.z * up.z);
            var rotation = along > 0.05f ? Quaternion.LookRotation(new Vector3(up.x / along, 0f, up.z / along), Vector3.up) : Quaternion.identity;
            float length = Mathf.Max(_patchSize.x, _patchSize.y * along);
            _patch.SetPositionAndRotation(new Vector3(position.x, PatchHeight, position.z), rotation);
            _patch.localScale = new Vector3(_patchSize.x * PatchWidth * size, 1f, length * PatchLength * size);
            if (!_patchRenderer.enabled)
            {
                _patchRenderer.enabled = true;
            }
        }

        private void BeginSink(VfxLibrary vfx, Vector3 position)
        {
            _sinking = true;
            if (_registered)
            {
                Hittables.Unregister(_box);
                _registered = false;
            }
            _box.enabled = false;
            _body.interpolation = RigidbodyInterpolation.None;
            _body.isKinematic = true;
            _sinkStart = position.y;
            _sinkAge = Age;
            if (vfx != null && Mode == CardPieceMode.RustShard)
            {
                vfx.Play(VfxKind.RustFlakes, position, Vector3.up, 0.45f);
            }
        }
    }
}
