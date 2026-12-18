using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class PropYard
    {
        private const float ReferenceMass = 10f;
        private const float HitPushScale = 0.6f;
        private const float SinkSpeed = 0.4f;
        private const float LostDepth = -6f;
        private const int KindCount = 4;
        private const int LostChecksPerTick = 4;

        private static readonly float[] _crateSizes = { 0.72f, 0.92f, 1.12f };
        private static readonly float[] _crateMasses = { 12f, 18f, 26f };
        private static readonly int[] _poolSizes = { 24, 20, 24, 20 };
        private static readonly float[] _chunkMasses = { 1.4f, 0.8f, 1.2f, 0.3f };
        private static readonly int[] _cratePieces = { 0, 0, 0, 0, 1, 1, 3, 3 };
        private static readonly int[] _barrelPieces = { 2, 2, 2, 2, 2, 2, 1, 3, 3 };

        private readonly ArenaKit _kit;
        private readonly Transform _propRoot;
        private readonly Transform _chunkRoot;
        private readonly List<ArenaProp> _props = new List<ArenaProp>(32);
        private readonly PropChunk[][] _pools = new PropChunk[KindCount][];
        private readonly List<PropChunk> _live = new List<PropChunk>(96);
        private readonly List<ArenaProp> _broken = new List<ArenaProp>(32);
        private readonly int[] _cursors = new int[KindCount];
        private readonly Mesh[] _crateMeshes = new Mesh[3];
        private readonly Mesh _barrelMesh;
        private readonly PhysicsMaterial _woodSurface;
        private readonly PhysicsMaterial _barrelSurface;
        private readonly float _respawnSeconds;
        private readonly float _settleSeconds;
        private readonly float _sinkSeconds;
        private readonly float _crateBreak;
        private readonly float _barrelBreak;
        private readonly float _shatterForce;
        private int _lostCursor;

        public PropYard(ArenaKit kit, float respawnSeconds, float settleSeconds, float sinkSeconds, float crateBreak, float barrelBreak, float shatterForce)
        {
            _kit = kit;
            _respawnSeconds = respawnSeconds;
            _settleSeconds = settleSeconds;
            _sinkSeconds = sinkSeconds;
            _crateBreak = crateBreak;
            _barrelBreak = barrelBreak;
            _shatterForce = shatterForce;
            _propRoot = kit.Group("Props", kit.DynamicRoot);
            _chunkRoot = kit.Group("Debris", kit.DynamicRoot);
            _woodSurface = kit.Own(new PhysicsMaterial("Arena Wood"));
            _woodSurface.dynamicFriction = 0.55f;
            _woodSurface.staticFriction = 0.65f;
            _woodSurface.bounciness = 0.08f;
            _barrelSurface = kit.Own(new PhysicsMaterial("Arena Barrel"));
            _barrelSurface.dynamicFriction = 0.35f;
            _barrelSurface.staticFriction = 0.5f;
            _barrelSurface.bounciness = 0.05f;
            for (var i = 0; i < _crateSizes.Length; i++)
            {
                _crateMeshes[i] = BuildCrateMesh(kit.Mesh, _crateSizes[i]);
            }
            _barrelMesh = BuildBarrelMesh(kit.Mesh);
            BuildPools();
        }

        public int Count => _props.Count;

#if UNITY_INCLUDE_TESTS
        public int LiveChunks => _live.Count;

        public int BrokenCount => _broken.Count;

        public ArenaProp PropAt(int index)
        {
            return _props[index];
        }
#endif

        public ArenaProp AddCrate(Vector3 floor, float yaw, int sizeIndex)
        {
            sizeIndex = Mathf.Clamp(sizeIndex, 0, _crateSizes.Length - 1);
            var size = _crateSizes[sizeIndex];
            var host = new GameObject("Crate");
            host.transform.SetParent(_propRoot, false);
            host.transform.SetPositionAndRotation(floor + Vector3.up * (size * 0.5f + 0.004f), Quaternion.Euler(0f, yaw, 0f));
            AddRenderer(host, _crateMeshes[sizeIndex], ArenaMaterials.Set(_kit.Materials.Wood, _kit.Materials.WoodDark));
            var box = host.AddComponent<BoxCollider>();
            box.size = new Vector3(size, size, size);
            box.sharedMaterial = _woodSurface;
            var body = host.AddComponent<Rigidbody>();
            ConfigureBody(body, _crateMasses[sizeIndex], 0.3f, 14f);
            var prop = new ArenaProp(this, host, body, box, false, size, _crateBreak);
            Hittables.Register(box, prop);
            _props.Add(prop);
            body.Sleep();
            return prop;
        }

        public ArenaProp AddBarrel(Vector3 floor, float yaw, bool lying)
        {
            var host = new GameObject("Barrel");
            host.transform.SetParent(_propRoot, false);
            var rotation = lying ? Quaternion.Euler(0f, yaw, 90f) : Quaternion.Euler(0f, yaw, 0f);
            var lift = lying ? 0.315f : 0.479f;
            host.transform.SetPositionAndRotation(floor + Vector3.up * lift, rotation);
            AddRenderer(host, _barrelMesh, ArenaMaterials.Set(_kit.Materials.Wood, _kit.Materials.Iron));
            var capsule = host.AddComponent<CapsuleCollider>();
            capsule.radius = 0.31f;
            capsule.height = 0.95f;
            capsule.direction = 1;
            capsule.sharedMaterial = _barrelSurface;
            var foot = host.AddComponent<BoxCollider>();
            foot.size = new Vector3(0.4f, 0.04f, 0.4f);
            foot.center = new Vector3(0f, -0.455f, 0f);
            foot.sharedMaterial = _woodSurface;
            var body = host.AddComponent<Rigidbody>();
            ConfigureBody(body, 24f, 0.18f, 14f);
            var prop = new ArenaProp(this, host, body, capsule, true, 1f, _barrelBreak);
            Hittables.Register(capsule, prop);
            Hittables.Register(foot, prop);
            _props.Add(prop);
            body.Sleep();
            return prop;
        }

        public void Hit(ArenaProp prop, in HitInfo hit)
        {
            if (prop.Broken)
            {
                return;
            }
            var body = prop.Body;
            var point = prop.Collider.ClosestPoint(hit.Point);
            var direction = hit.Direction;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f)
            {
                direction = body.worldCenterOfMass - hit.Point;
                direction.y = 0f;
            }
            if (direction.sqrMagnitude < 1e-4f)
            {
                direction = Vector3.forward;
            }
            direction.Normalize();
            var strength = Mathf.Max(0f, hit.Force) * Mathf.Sqrt(body.mass * ReferenceMass) * HitPushScale;
            body.AddForceAtPosition((direction + Vector3.up * 0.35f) * strength, point, ForceMode.Impulse);
            prop.Damage += Mathf.Max(0f, hit.Damage);
            if (prop.Damage >= prop.BreakDamage)
            {
                Shatter(prop, direction, hit.Force);
            }
        }

        public void Shatter(ArenaProp prop, Vector3 direction, float force)
        {
            if (prop.Broken)
            {
                return;
            }
            var body = prop.Body;
            var center = body.worldCenterOfMass;
            var rotation = prop.Transform.rotation;
            var velocity = body.linearVelocity;
            Lose(prop);
            var pieces = prop.IsBarrel ? _barrelPieces : _cratePieces;
            var push = direction * (Mathf.Clamp(force, 0f, 10f) * 0.35f);
            var random = _kit.Random;
            var up = rotation * Vector3.up;
            for (var i = 0; i < pieces.Length; i++)
            {
                var angle = (i + 0.5f) * (Mathf.PI * 2f / pieces.Length) + random.Range(-0.3f, 0.3f);
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var local = radial * (0.28f * prop.Size) + Vector3.up * (random.Range(-0.3f, 0.32f) * prop.Size);
                var position = center + rotation * local;
                var outward = rotation * radial;
                var pieceRotation = Quaternion.LookRotation(outward, up) * Quaternion.Euler(random.Range(-20f, 20f), random.Range(-15f, 15f), prop.IsBarrel ? random.Range(-8f, 8f) : (i & 1) * 90f);
                var launch = velocity + outward * random.Range(1.4f, 3.4f) + Vector3.up * random.Range(1.2f, 3.2f) + push;
                var spin = new Vector3(random.Range(-9f, 9f), random.Range(-9f, 9f), random.Range(-9f, 9f));
                Launch(pieces[i], position, pieceRotation, prop.Size, launch, spin);
            }
            var context = _kit.Context;
            if (context.Vfx != null)
            {
                context.Vfx.Play(VfxKind.Dust, center, direction, prop.Size);
            }
            if (context.Audio != null)
            {
                context.Audio.Play(SfxKind.Break, center, 0.8f);
            }
        }

        public void Shockwave(Vector3 center, float radius, float force)
        {
            var r2 = radius * radius;
            for (var i = 0; i < _props.Count; i++)
            {
                var prop = _props[i];
                if (prop.Broken)
                {
                    continue;
                }
                var body = prop.Body;
                var offset = body.worldCenterOfMass - center;
                var d2 = offset.sqrMagnitude;
                if (d2 > r2)
                {
                    continue;
                }
                if (force >= _shatterForce && d2 < r2 * 0.16f)
                {
                    offset.y = 0f;
                    Shatter(prop, offset.sqrMagnitude > 1e-4f ? offset.normalized : Vector3.forward, force);
                    continue;
                }
                body.AddExplosionForce(force * Mathf.Sqrt(body.mass * ReferenceMass), center, radius, 0.5f, ForceMode.Impulse);
            }
            for (var i = 0; i < _live.Count; i++)
            {
                var chunk = _live[i];
                if (chunk.Sinking)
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
            for (var i = _live.Count - 1; i >= 0; i--)
            {
                var chunk = _live[i];
                chunk.Age += deltaTime;
                if (!chunk.Sinking)
                {
                    if (chunk.Age >= chunk.Life)
                    {
                        BeginSink(chunk);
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
            for (var i = _broken.Count - 1; i >= 0; i--)
            {
                var prop = _broken[i];
                prop.RespawnTimer -= deltaTime;
                if (prop.RespawnTimer <= 0f)
                {
                    Respawn(prop);
                }
            }
            var checks = Mathf.Min(LostChecksPerTick, _props.Count);
            for (var n = 0; n < checks; n++)
            {
                _lostCursor = (_lostCursor + 1) % _props.Count;
                var prop = _props[_lostCursor];
                if (!prop.Broken && prop.Transform.position.y < LostDepth)
                {
                    Lose(prop);
                }
            }
        }

        public void RestoreAll()
        {
            for (var i = _broken.Count - 1; i >= 0; i--)
            {
                Respawn(_broken[i]);
            }
        }

        private void Lose(ArenaProp prop)
        {
            prop.Broken = true;
            prop.RespawnTimer = _respawnSeconds;
            prop.Root.SetActive(false);
            _broken.Add(prop);
        }

        private void Respawn(ArenaProp prop)
        {
            _broken.Remove(prop);
            prop.Broken = false;
            prop.Damage = 0f;
            prop.RespawnTimer = 0f;
            var position = prop.Home + Vector3.up * 0.08f;
            prop.Transform.SetPositionAndRotation(position, prop.HomeRotation);
            prop.Root.SetActive(true);
            var body = prop.Body;
            body.position = position;
            body.rotation = prop.HomeRotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        private void Launch(int kind, Vector3 position, Quaternion rotation, float scale, Vector3 velocity, Vector3 spin)
        {
            var chunk = Take(kind);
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
            _live.Add(chunk);
            chunk.Sinking = false;
            chunk.Age = 0f;
            chunk.Life = _settleSeconds + _kit.Random.Range(0f, 2.5f);
        }

        private PropChunk Take(int kind)
        {
            var pool = _pools[kind];
            var index = PropChunk.FreeSlot(pool, _cursors[kind]);
            _cursors[kind] = (index + 1) % pool.Length;
            var chunk = pool[index];
            if (chunk.Active)
            {
                Retire(chunk);
            }
            return chunk;
        }

        private static void BeginSink(PropChunk chunk)
        {
            chunk.Sinking = true;
            chunk.Collider.enabled = false;
            chunk.Body.isKinematic = true;
            chunk.Body.interpolation = RigidbodyInterpolation.None;
        }

        private void Retire(PropChunk chunk)
        {
            var index = _live.IndexOf(chunk);
            if (index >= 0)
            {
                var last = _live.Count - 1;
                _live[index] = _live[last];
                _live.RemoveAt(last);
            }
            chunk.Active = false;
            chunk.Sinking = false;
            chunk.Root.SetActive(false);
        }

        private void BuildPools()
        {
            var mesh = _kit.Mesh;
            var materials = _kit.Materials;
            for (var kind = 0; kind < KindCount; kind++)
            {
                mesh.Begin(1);
                mesh.Tile(0.9f);
                switch (kind)
                {
                    case 0:
                        mesh.Box(Vector3.zero, new Vector3(0.95f, 0.15f, 0.035f), true);
                        break;
                    case 1:
                        mesh.Box(Vector3.zero, new Vector3(0.48f, 0.13f, 0.035f), true);
                        break;
                    case 2:
                        mesh.Box(Vector3.zero, new Vector3(0.11f, 0.9f, 0.035f), true);
                        break;
                    default:
                        mesh.Spike(new Vector3(-0.22f, 0f, 0f), Vector3.right, 0.45f, 0.035f, 0.004f, 4, 0.4f, true);
                        break;
                }
                var shared = mesh.ToMesh("Debris " + kind);
                var size = shared.bounds.size;
                var material = ArenaMaterials.Set(kind == 3 ? materials.WoodDark : materials.Wood);
                var pool = new PropChunk[_poolSizes[kind]];
                for (var i = 0; i < pool.Length; i++)
                {
                    var host = new GameObject("Debris");
                    host.transform.SetParent(_chunkRoot, false);
                    var renderer = AddRenderer(host, shared, material);
                    renderer.shadowCastingMode = kind == 3 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    var box = host.AddComponent<BoxCollider>();
                    box.center = shared.bounds.center;
                    box.size = new Vector3(Mathf.Max(0.02f, size.x), Mathf.Max(0.02f, size.y), Mathf.Max(0.02f, size.z));
                    box.sharedMaterial = _woodSurface;
                    var body = host.AddComponent<Rigidbody>();
                    ConfigureBody(body, _chunkMasses[kind], 0.45f, 16f);
                    host.SetActive(false);
                    pool[i] = new PropChunk(host, body, box, _chunkMasses[kind]);
                }
                _pools[kind] = pool;
            }
        }

        private static MeshRenderer AddRenderer(GameObject host, Mesh mesh, Material[] materials)
        {
            var filter = host.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = host.AddComponent<MeshRenderer>();
            ArenaMaterials.Assign(renderer, materials);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return renderer;
        }

        private static void ConfigureBody(Rigidbody body, float mass, float angularDamping, float maxSpeed)
        {
            body.mass = mass;
            body.linearDamping = 0.05f;
            body.angularDamping = angularDamping;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.maxLinearVelocity = maxSpeed;
            body.maxDepenetrationVelocity = 2.5f;
        }

        private static Mesh BuildCrateMesh(MeshBuilder mesh, float size)
        {
            mesh.Begin(2);
            mesh.Tile(0.8f);
            mesh.Box(Vector3.zero, Vector3.one * (size * 0.96f), true);
            mesh.Submesh(1);
            var w = 0.085f * size;
            var e = size * 0.5f - w * 0.5f + 0.008f;
            var length = size + 0.016f;
            for (var a = -1; a <= 1; a += 2)
            {
                for (var b = -1; b <= 1; b += 2)
                {
                    mesh.Box(new Vector3(0f, a * e, b * e), new Vector3(length, w, w), true);
                    mesh.Box(new Vector3(a * e, 0f, b * e), new Vector3(w, size, w), true);
                    mesh.Box(new Vector3(a * e, b * e, 0f), new Vector3(w, w, length), true);
                }
            }
            var d = size * 0.5f - w;
            var face = size * 0.48f;
            var brace = w * 0.7f;
            mesh.Beam(new Vector3(-d, -d, -face), new Vector3(d, d, -face), brace, brace);
            mesh.Beam(new Vector3(d, -d, face), new Vector3(-d, d, face), brace, brace);
            mesh.Beam(new Vector3(-face, -d, d), new Vector3(-face, d, -d), brace, brace);
            mesh.Beam(new Vector3(face, -d, -d), new Vector3(face, d, d), brace, brace);
            return mesh.ToMesh("Crate");
        }

        private static Mesh BuildBarrelMesh(MeshBuilder mesh)
        {
            const float half = 0.475f;
            const float end = 0.29f;
            const float belly = 0.335f;
            mesh.Begin(2);
            mesh.Tile(0.7f);
            var profile = new Vector2[11];
            profile[0] = new Vector2(0f, -half);
            profile[1] = new Vector2(end, -half);
            for (var i = 0; i <= 6; i++)
            {
                var y = -half + i * (2f * half / 6f);
                var t = y / half;
                profile[2 + i] = new Vector2(end + (belly - end) * (1f - t * t), y);
            }
            profile[9] = new Vector2(end, half);
            profile[10] = new Vector2(0f, half);
            mesh.Lathe(profile, 16, true, 0f);
            mesh.Submesh(1);
            var hoops = new[] { -0.78f, -0.3f, 0.3f, 0.78f };
            for (var i = 0; i < hoops.Length; i++)
            {
                var y = hoops[i] * half;
                var t = hoops[i];
                var r = end + (belly - end) * (1f - t * t) + 0.009f;
                var band = new[]
                {
                    new Vector2(r - 0.014f, y - 0.034f), new Vector2(r, y - 0.034f), new Vector2(r, y - 0.034f),
                    new Vector2(r, y + 0.034f), new Vector2(r, y + 0.034f), new Vector2(r - 0.014f, y + 0.034f)
                };
                mesh.Lathe(band, 16, true, 0f);
            }
            return mesh.ToMesh("Barrel");
        }
    }
}
