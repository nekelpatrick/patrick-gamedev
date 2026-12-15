using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class CardPiece : IHittable
    {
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
        private const float FaceSwitchDot = 0.35f;
        private const float FaceTurnDegrees = 540f;

        private readonly GameObject _host;
        private readonly Transform _transform;
        private readonly Rigidbody _body;
        private readonly BoxCollider _box;
        private readonly Transform _meshTransform;
        private readonly MeshFilter _filter;
        private readonly MeshRenderer _renderer;
        private readonly Transform _patch;
        private readonly MeshRenderer _patchRenderer;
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
        private bool _front;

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

        public Vector3 Position => _transform.position;

        public float Age { get; private set; }

        public CardPieceMode Mode { get; private set; }

        public void Spawn(CardPieceMode mode, Mesh mesh, Material material, Vector3 position, Quaternion rotation, float mirror, Vector3 colliderSize, float mass, Vector3 velocity, Vector3 angularVelocity, float settle, float life, float sinkDepth, float kick, float dustScale, bool hittable)
        {
            Mode = mode;
            Age = 0f;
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
            _front = Vector3.Dot(rotation * Vector3.forward, CardView.ToCamera) >= 0f;
            _meshTransform.rotation = CardFrameMath.FaceLimit(rotation, CardView.ToCamera, FaceLimitDegrees, _front);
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
            Age += dt;
            var position = _transform.position;
            if (position.y < FallLimit)
            {
                return false;
            }
            var body = _transform.rotation;
            _front = CardFrameMath.FrontFacing(body, CardView.ToCamera, _front, FaceSwitchDot);
            _meshTransform.rotation = Quaternion.RotateTowards(_meshTransform.rotation, CardFrameMath.FaceLimit(body, CardView.ToCamera, FaceLimitDegrees, _front), FaceTurnDegrees * dt);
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
            if (!Active || _sinking)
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
            if (Age > _settle - 0.8f)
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
