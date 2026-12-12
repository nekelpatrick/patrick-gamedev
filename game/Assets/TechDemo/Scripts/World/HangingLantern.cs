using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class HangingLantern
    {
        private const float LinkPitch = 0.1f;
        private const float LampHalfHeight = 0.23f;

        private static readonly Color _dayColor = new Color(1f, 0.74f, 0.44f);
        private static readonly Color _nightColor = new Color(1f, 0.58f, 0.28f);
        private static readonly Color _glowColor = new Color(1.9f, 1.05f, 0.42f, 1f);

        private readonly Rigidbody[] _bodies;
        private readonly Rigidbody _lamp;
        private readonly Light _light;
        private readonly Renderer _glow;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly float _intensity;
        private readonly float _seed;
        private readonly Vector3 _windAxis;
        private float _lastNight = -1f;

        private HangingLantern(Rigidbody[] bodies, Rigidbody lamp, Light light, Renderer glow, float intensity, float seed, Vector3 windAxis)
        {
            _bodies = bodies;
            _lamp = lamp;
            _light = light;
            _glow = glow;
            _intensity = intensity;
            _seed = seed;
            _windAxis = windAxis;
        }

        public Vector3 LampPosition => _lamp.position;

        public static Mesh BuildLinkMesh(MeshBuilder mesh)
        {
            mesh.Begin(1);
            mesh.Tile(0.2f);
            mesh.Link(0.028f, 0.052f, 0.011f, 12, 6);
            return mesh.ToMesh("Chain Link");
        }

        public static Mesh BuildLampMesh(MeshBuilder mesh)
        {
            mesh.Begin(1);
            mesh.Tile(0.4f);
            mesh.Box(new Vector3(0f, -0.2f, 0f), new Vector3(0.27f, 0.035f, 0.27f), true);
            mesh.Box(new Vector3(0f, 0.15f, 0f), new Vector3(0.27f, 0.035f, 0.27f), true);
            mesh.Spike(new Vector3(0f, 0.165f, 0f), Vector3.up, 0.13f, 0.2f, 0.025f, 4, Mathf.PI * 0.25f, true);
            mesh.Box(new Vector3(0f, 0.31f, 0f), new Vector3(0.07f, 0.04f, 0.02f), true);
            for (var i = 0; i < 4; i++)
            {
                var x = (i & 1) == 0 ? -0.115f : 0.115f;
                var z = (i & 2) == 0 ? -0.115f : 0.115f;
                mesh.Box(new Vector3(x, -0.025f, z), new Vector3(0.024f, 0.36f, 0.024f), false);
            }
            mesh.Box(new Vector3(0f, -0.025f, -0.118f), new Vector3(0.012f, 0.33f, 0.012f), false);
            mesh.Box(new Vector3(0f, -0.025f, 0.118f), new Vector3(0.012f, 0.33f, 0.012f), false);
            mesh.Box(new Vector3(-0.118f, -0.025f, 0f), new Vector3(0.012f, 0.33f, 0.012f), false);
            mesh.Box(new Vector3(0.118f, -0.025f, 0f), new Vector3(0.012f, 0.33f, 0.012f), false);
            return mesh.ToMesh("Lantern");
        }

        public static HangingLantern Create(ArenaKit kit, Transform parent, Vector3 anchor, int links, Mesh linkMesh, Mesh lampMesh, float intensity, float range)
        {
            links = Mathf.Clamp(links, 2, 8);
            var host = kit.Group("Hanging Lantern", parent);
            var bodies = new Rigidbody[links + 1];
            Rigidbody previous = null;
            var iron = ArenaMaterials.Set(kit.Materials.Iron);
            for (var i = 0; i < links; i++)
            {
                var center = anchor - Vector3.up * (LinkPitch * (i + 0.5f));
                var link = new GameObject("Link");
                link.transform.SetParent(host, false);
                link.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, (i & 1) == 0 ? 0f : 90f, 0f));
                var filter = link.AddComponent<MeshFilter>();
                filter.sharedMesh = linkMesh;
                var renderer = link.AddComponent<MeshRenderer>();
                ArenaMaterials.Assign(renderer, iron);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var capsule = link.AddComponent<CapsuleCollider>();
                capsule.radius = 0.018f;
                capsule.height = LinkPitch + 0.02f;
                capsule.direction = 1;
                var body = link.AddComponent<Rigidbody>();
                Configure(body, 0.6f, 0.6f);
                var joint = link.AddComponent<HingeJoint>();
                joint.autoConfigureConnectedAnchor = true;
                joint.anchor = new Vector3(0f, LinkPitch * 0.5f, 0f);
                joint.axis = Vector3.right;
                joint.connectedBody = previous;
                bodies[i] = body;
                previous = body;
            }
            var lampCenter = anchor - Vector3.up * (LinkPitch * links + LampHalfHeight);
            var lamp = new GameObject("Lamp");
            lamp.transform.SetParent(host, false);
            lamp.transform.SetPositionAndRotation(lampCenter, Quaternion.Euler(0f, kit.Range(0f, 90f), 0f));
            var lampFilter = lamp.AddComponent<MeshFilter>();
            lampFilter.sharedMesh = lampMesh;
            var lampRenderer = lamp.AddComponent<MeshRenderer>();
            ArenaMaterials.Assign(lampRenderer, ArenaMaterials.Set(kit.Materials.Iron));
            lampRenderer.shadowCastingMode = ShadowCastingMode.On;
            var box = lamp.AddComponent<BoxCollider>();
            box.size = new Vector3(0.27f, LampHalfHeight * 2f, 0.27f);
            var lampBody = lamp.AddComponent<Rigidbody>();
            Configure(lampBody, 2.4f, 0.35f);
            var lampJoint = lamp.AddComponent<HingeJoint>();
            lampJoint.autoConfigureConnectedAnchor = true;
            lampJoint.anchor = new Vector3(0f, LampHalfHeight, 0f);
            lampJoint.axis = (links & 1) == 0 ? Vector3.right : Vector3.forward;
            lampJoint.connectedBody = previous;
            bodies[links] = lampBody;
            var light = kit.PointLight("Lantern Light", lamp.transform, lampCenter - Vector3.up * 0.02f, _dayColor, intensity, range, false);
            var glow = kit.Glow(lamp.transform, lampCenter, kit.CardFacing, 0.62f, _glowColor);
            kit.Glow(lamp.transform, lampCenter, kit.CardFacing, 0.2f, new Color(3f, 2.2f, 1.2f, 1f));
            var angle = kit.Range(0f, Mathf.PI * 2f);
            var wind = new Vector3(Mathf.Cos(angle) * 0.4f + 0.8f, 0f, Mathf.Sin(angle) * 0.4f);
            return new HangingLantern(bodies, lampBody, light, glow, intensity, kit.Range(0f, 100f), wind);
        }

        public void Tick(float time, float night)
        {
            var flicker = 0.9f + 0.1f * Mathf.PerlinNoise(time * 9.1f, _seed) + 0.05f * Mathf.PerlinNoise(_seed, time * 21f);
            _light.intensity = _intensity * Mathf.Lerp(1f, 1.35f, night) * flicker;
            if (Mathf.Abs(night - _lastNight) > 0.01f)
            {
                _lastNight = night;
                _light.color = Color.Lerp(_dayColor, _nightColor, night);
            }
            if (_glow != null)
            {
                var color = _glowColor * flicker * Mathf.Lerp(1f, 1.3f, night);
                _block.SetColor(ArenaMaterials.BaseColorId, color);
                _block.SetColor(ArenaMaterials.ColorId, color);
                _glow.SetPropertyBlock(_block);
            }
        }

        public void Push(float time, float strength)
        {
            var gust = 0.3f + 0.7f * Mathf.PerlinNoise(time * 0.45f, _seed);
            _lamp.AddForce(_windAxis * (strength * gust), ForceMode.Force);
        }

        public void Shockwave(Vector3 center, float radius, float force)
        {
            if ((_lamp.position - center).sqrMagnitude > radius * radius)
            {
                return;
            }
            _lamp.AddExplosionForce(force * Mathf.Sqrt(_lamp.mass * 10f) * 0.18f, center, radius, 0.2f, ForceMode.Impulse);
            for (var i = 0; i < _bodies.Length; i++)
            {
                _bodies[i].WakeUp();
            }
        }

        private static void Configure(Rigidbody body, float mass, float angularDamping)
        {
            body.mass = mass;
            body.linearDamping = 0.08f;
            body.angularDamping = angularDamping;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.solverIterations = 12;
            body.solverVelocityIterations = 4;
            body.maxLinearVelocity = 12f;
        }
    }
}
