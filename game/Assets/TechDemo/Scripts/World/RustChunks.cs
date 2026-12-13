using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class RustChunks
    {
        private const float LostDepth = -6f;
        private const float SinkSpeed = 0.32f;
        private const float ReferenceMass = 10f;
        private const int Shapes = 4;

        private readonly PropChunk[] _pool;
        private readonly SeededRandom _random;
        private readonly float _settleSeconds;
        private readonly float _sinkSeconds;
        private int _cursor;

        public RustChunks(ArenaKit kit, int count, float settleSeconds, float sinkSeconds)
        {
            _random = new SeededRandom(kit.Seed + 4409);
            _settleSeconds = settleSeconds;
            _sinkSeconds = sinkSeconds;
            var surface = kit.Own(new PhysicsMaterial("Rust Chunk"));
            surface.dynamicFriction = 0.6f;
            surface.staticFriction = 0.75f;
            surface.bounciness = 0.12f;
            var meshes = new Mesh[Shapes];
            var builder = kit.Mesh;
            var shapeRandom = new SeededRandom(kit.Seed + 4410);
            for (var i = 0; i < Shapes; i++)
            {
                builder.Begin(2);
                builder.Tile(0.5f);
                BuildShape(builder, shapeRandom, i, kit.Seed + 611 + i * 7);
                meshes[i] = builder.ToMesh("Rust Chunk");
            }
            var cinder = BlightMaterials.Cinder(kit.Materials);
            var materials = ArenaMaterials.Set(cinder != null ? cinder : kit.Materials.ThornRust, cinder != null ? cinder : kit.Materials.IronBlack);
            var root = kit.Group("Rust Chunks", kit.DynamicRoot);
            _pool = new PropChunk[Mathf.Max(4, count)];
            for (var i = 0; i < _pool.Length; i++)
            {
                var shape = meshes[i % Shapes];
                var host = new GameObject("Rust Chunk");
                host.transform.SetParent(root, false);
                var filter = host.AddComponent<MeshFilter>();
                filter.sharedMesh = shape;
                var renderer = host.AddComponent<MeshRenderer>();
                ArenaMaterials.Assign(renderer, ArenaMaterials.Set(materials[0], materials[1]));
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                var box = host.AddComponent<BoxCollider>();
                var bounds = shape.bounds;
                box.center = bounds.center;
                box.size = new Vector3(Mathf.Max(0.05f, bounds.size.x * 0.8f), Mathf.Max(0.05f, bounds.size.y * 0.7f), Mathf.Max(0.05f, bounds.size.z * 0.8f));
                box.sharedMaterial = surface;
                var body = host.AddComponent<Rigidbody>();
                var mass = 2.5f + 1.5f * (i % Shapes);
                body.mass = mass;
                body.linearDamping = 0.08f;
                body.angularDamping = 0.35f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.maxLinearVelocity = 16f;
                body.maxDepenetrationVelocity = 3f;
                host.SetActive(false);
                _pool[i] = new PropChunk(host, body, box, mass);
            }
        }

        public void Burst(Vector3 center, Vector3 halfExtent, int count, float strength)
        {
            for (var i = 0; i < count; i++)
            {
                var local = new Vector3(_random.Range(-halfExtent.x, halfExtent.x), _random.Range(0.25f, Mathf.Max(0.3f, halfExtent.y)), _random.Range(-halfExtent.z, halfExtent.z));
                var outward = new Vector3(local.x, 0f, local.z);
                if (outward.sqrMagnitude < 0.01f)
                {
                    var angle = _random.Range(0f, Mathf.PI * 2f);
                    outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                }
                outward.Normalize();
                var velocity = outward * (_random.Range(1.2f, 3.8f) * strength) + Vector3.up * (_random.Range(1.8f, 5f) * strength);
                var spin = new Vector3(_random.Range(-9f, 9f), _random.Range(-9f, 9f), _random.Range(-9f, 9f));
                var rotation = Quaternion.Euler(_random.Range(0f, 360f), _random.Range(0f, 360f), _random.Range(0f, 360f));
                Launch(center + local, rotation, _random.Range(0.75f, 1.6f), velocity, spin);
            }
        }

        public void Shockwave(Vector3 center, float radius, float force)
        {
            var r2 = radius * radius;
            for (var i = 0; i < _pool.Length; i++)
            {
                var chunk = _pool[i];
                if (!chunk.Active || chunk.Sinking)
                {
                    continue;
                }
                var body = chunk.Body;
                if ((body.position - center).sqrMagnitude > r2)
                {
                    continue;
                }
                body.AddExplosionForce(force * Mathf.Sqrt(body.mass * ReferenceMass) * 0.5f, center, radius, 0.6f, ForceMode.Impulse);
            }
        }

        public void Tick(float deltaTime)
        {
            for (var i = 0; i < _pool.Length; i++)
            {
                var chunk = _pool[i];
                if (!chunk.Active)
                {
                    continue;
                }
                chunk.Age += deltaTime;
                if (!chunk.Sinking)
                {
                    if (chunk.Age >= chunk.Life)
                    {
                        chunk.Sinking = true;
                        chunk.Collider.enabled = false;
                        chunk.Body.isKinematic = true;
                        chunk.Body.interpolation = RigidbodyInterpolation.None;
                    }
                    else if (chunk.Transform.position.y < LostDepth)
                    {
                        Retire(chunk);
                    }
                    continue;
                }
                var position = chunk.Transform.position;
                position.y -= SinkSpeed * deltaTime;
                chunk.Transform.position = position;
                if (chunk.Age >= chunk.Life + _sinkSeconds)
                {
                    Retire(chunk);
                }
            }
        }

        private void Launch(Vector3 position, Quaternion rotation, float scale, Vector3 velocity, Vector3 spin)
        {
            var index = PropChunk.FreeSlot(_pool, _cursor);
            var chunk = _pool[index];
            _cursor = (index + 1) % _pool.Length;
            if (chunk.Active)
            {
                Retire(chunk);
            }
            var transform = chunk.Transform;
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = new Vector3(scale, scale, scale);
            chunk.Root.SetActive(true);
            var body = chunk.Body;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            chunk.Collider.enabled = true;
            body.mass = chunk.BaseMass * scale * scale;
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = velocity;
            body.angularVelocity = spin;
            chunk.Active = true;
            chunk.Sinking = false;
            chunk.Age = 0f;
            chunk.Life = _settleSeconds + _random.Range(0f, 2f);
        }

        private static void BuildShape(MeshBuilder builder, SeededRandom random, int shape, int seed)
        {
            switch (shape)
            {
                case 0:
                    BlightShapes.Nodule(builder, new Vector3(0f, -0.02f, 0f), new Vector3(0.16f, 0.08f, 0.14f), seed, 0.4f, 0.3f, 0);
                    builder.Submesh(1);
                    BlightShapes.Tendril(builder, random, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0f, 0.1f), 0.55f, 0.07f, 200f, 5);
                    break;
                case 1:
                    BlightShapes.Nodule(builder, Vector3.zero, new Vector3(0.32f, 0.08f, 0.26f), seed, 0.45f, 0.2f, 1);
                    BlightShapes.Nodule(builder, new Vector3(0.12f, 0.05f, 0.05f), new Vector3(0.15f, 0.07f, 0.12f), seed + 1, 0.4f, 0.2f, 0);
                    break;
                case 2:
                    BlightShapes.Nodule(builder, Vector3.zero, new Vector3(0.1f, 0.07f, 0.09f), seed, 0.35f, 0.3f, 0);
                    builder.Submesh(1);
                    BlightShapes.Cord(builder, random, new Vector3(-0.38f, -0.02f, -0.06f), new Vector3(0.36f, 0.04f, 0.08f), 0.06f, -0.14f, 5);
                    break;
                default:
                    BlightShapes.Nodule(builder, Vector3.zero, new Vector3(0.2f, 0.14f, 0.18f), seed, 0.4f, 0.25f, 0);
                    builder.Submesh(1);
                    for (var k = 0; k < 3; k++)
                    {
                        var angle = k * 2.1f + 0.4f;
                        var heading = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        BlightShapes.Tendril(builder, random, heading * 0.1f, heading, random.Range(0.2f, 0.32f), 0.035f, random.Range(120f, 260f), 5);
                    }
                    break;
            }
        }

        private static void Retire(PropChunk chunk)
        {
            chunk.Active = false;
            chunk.Sinking = false;
            chunk.Root.SetActive(false);
        }
    }
}
