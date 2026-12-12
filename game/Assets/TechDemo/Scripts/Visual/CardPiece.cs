using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class CardPiece : IHittable
    {
        private const float LandHeight = 0.45f;
        private const float FallLimit = -4f;
        private const float StuckGrace = 1.5f;

        private readonly GameObject _host;
        private readonly Transform _transform;
        private readonly Rigidbody _body;
        private readonly BoxCollider _box;
        private readonly Transform _meshTransform;
        private readonly MeshFilter _filter;
        private readonly MeshRenderer _renderer;
        private float _settle;
        private float _life;
        private float _sinkDepth;
        private float _sinkStart;
        private float _sinkAge;
        private float _mirror = 1f;
        private float _kick = 1f;
        private float _dustScale = 0.5f;
        private bool _landed;
        private bool _sinking;
        private bool _registered;

        public CardPiece(Transform parent, PhysicsMaterial material, int layer)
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
        }

        public bool Active { get; private set; }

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
            _landed = false;
            _sinking = false;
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
            Age += dt;
            var position = _transform.position;
            if (position.y < FallLimit)
            {
                return false;
            }
            if (!_sinking)
            {
                if (!_landed && Age > 0.15f && position.y < LandHeight && _body.linearVelocity.y > -1f)
                {
                    _landed = true;
                    if (vfx != null && Mode != CardPieceMode.RustShard)
                    {
                        vfx.Play(VfxKind.Dust, new Vector3(position.x, 0.05f, position.z), Vector3.up, _dustScale);
                    }
                }
                if (Age >= _settle && (_landed || Age >= _settle + StuckGrace))
                {
                    BeginSink(vfx, position);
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
        }

        public void Despawn()
        {
            Forget();
            Active = false;
            _sinking = false;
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
