using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class SurvivorCocoon : MonoBehaviour
    {
        private const int Sinew = 0;
        private const int Flesh = 1;
        private const int Bone = 2;
        private const int BandSteps = 14;
        private const float Tau = Mathf.PI * 2f;
        private const float FrontNeck = 0.86f;
        private const float FrontArm = 0.74f;

        private static readonly Vector3[] _band = new Vector3[BandSteps + 1];
        private static MaterialPropertyBlock _ashBlock;

        [SerializeField] private float _openDegrees = 44f;
        [SerializeField] private float _openPush = 0.32f;
        [SerializeField] private float _splitAsh = 0.7f;
        [SerializeField] private float _sinkSeconds = 1.5f;
        [SerializeField] private float _sinkShrink = 0.6f;
        [SerializeField] private float _flinchSeconds = 0.28f;
        [SerializeField] private float _flinchDegrees = 3.5f;
        [SerializeField] private float _woundAsh = 0.35f;
        [SerializeField] private Color _charcoal = new Color(0.075f, 0.068f, 0.064f, 1f);

        private readonly Transform[] _pieces = new Transform[3];
        private readonly Vector3[] _homes = new Vector3[3];
        private readonly MeshRenderer[] _renderers = new MeshRenderer[3];
        private readonly Mesh[] _meshes = new Mesh[3];
        private float _height;
        private float _splitSeconds = 0.8f;
        private float _time = -1f;
        private float _flinch = -1f;
        private float _flinchSide = 1f;
        private float _wound;
        private bool _splitting;

        public float Height => _height;

        public bool Open => _splitting;

        public Color AshTint => _charcoal;

        public bool Done { get; private set; }

        public static SurvivorCocoon Create(Transform parent, Vector3 foot, float manHeight, int seed)
        {
            var host = new GameObject("Survivor Cocoon");
            host.transform.SetParent(parent, false);
            host.transform.SetPositionAndRotation(foot, Quaternion.identity);
            var cocoon = host.AddComponent<SurvivorCocoon>();
            cocoon.Build(Mathf.Max(1f, manHeight), seed);
            return cocoon;
        }

        public void Split(float seconds)
        {
            if (_splitting)
            {
                return;
            }
            _splitting = true;
            _splitSeconds = Mathf.Max(0.1f, seconds);
            _time = 0f;
            _flinch = -1f;
        }

        public void Flinch(Vector3 from, float health01)
        {
            if (_splitting)
            {
                return;
            }
            _flinch = 0f;
            _flinchSide = from.x <= transform.position.x ? -1f : 1f;
            _wound = (1f - Mathf.Clamp01(health01)) * _woundAsh;
            Ash(_wound);
        }

        public void Tick(float deltaTime)
        {
            if (Done || deltaTime <= 0f)
            {
                return;
            }
            if (!_splitting)
            {
                TickFlinch(deltaTime);
                return;
            }
            _time += deltaTime;
            var open = Ease(Mathf.Clamp01(_time / _splitSeconds));
            var sink = Ease(Mathf.Clamp01((_time - _splitSeconds * 0.6f) / _sinkSeconds));
            Ash(Mathf.Lerp(_wound, _splitAsh, open) + (1f - _splitAsh) * sink);
            var shrink = 1f - _sinkShrink * sink;
            var drop = _height * 0.85f * sink;
            Place(0, 0f, 0f, drop, shrink);
            Place(1, -1f, open, drop, shrink);
            Place(2, 1f, open, drop, shrink);
            if (_time >= _splitSeconds * 0.6f + _sinkSeconds)
            {
                Done = true;
                gameObject.SetActive(false);
            }
        }

        private void TickFlinch(float deltaTime)
        {
            if (_flinch < 0f)
            {
                return;
            }
            _flinch += deltaTime;
            var t = Mathf.Clamp01(_flinch / _flinchSeconds);
            var shake = Mathf.Sin(_flinch * 61f) * (1f - t);
            for (var i = 1; i < 3; i++)
            {
                var piece = _pieces[i];
                if (piece == null)
                {
                    continue;
                }
                var side = i == 1 ? -1f : 1f;
                piece.localPosition = _homes[i] + new Vector3(shake * 0.03f * side, 0f, 0f);
                piece.localRotation = Quaternion.Euler(0f, 0f, _flinchDegrees * shake * _flinchSide);
            }
            if (t >= 1f)
            {
                _flinch = -1f;
            }
        }

        private void Place(int index, float side, float open, float drop, float shrink)
        {
            var piece = _pieces[index];
            if (piece == null)
            {
                return;
            }
            var push = new Vector3(side * _openPush * open, -drop, 0.1f * open * Mathf.Abs(side));
            piece.localPosition = _homes[index] + push;
            piece.localRotation = Quaternion.Euler(8f * open * Mathf.Abs(side), -side * 16f * open, -side * _openDegrees * open);
            piece.localScale = new Vector3(shrink, shrink, shrink);
        }

        private void Ash(float amount)
        {
            if (_ashBlock == null)
            {
                _ashBlock = new MaterialPropertyBlock();
            }
            _ashBlock.SetFloat(BlightMaterials.AshId, Mathf.Clamp01(amount));
            _ashBlock.SetColor(BlightMaterials.AshColorId, _charcoal);
            for (var i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].SetPropertyBlock(_ashBlock);
                }
            }
        }

        private void Build(float height, int seed)
        {
            _height = height;
            var materials = Materials();
            var mesh = new MeshBuilder();
            var random = new SeededRandom(seed);
            _homes[0] = Vector3.zero;
            mesh.Begin(3);
            mesh.Tile(1f);
            BuildBase(mesh, random, height, seed);
            _meshes[0] = mesh.ToMesh("Survivor Cocoon Base");
            for (var half = 0; half < 2; half++)
            {
                var side = half == 0 ? -1f : 1f;
                var hinge = new Vector3(side * 0.42f, 0f, 0.18f);
                _homes[half + 1] = hinge;
                mesh.Begin(3);
                mesh.Tile(1f);
                mesh.Place(-hinge);
                BuildHalf(mesh, random, height, side, seed + 101 * (half + 1));
                _meshes[half + 1] = mesh.ToMesh(half == 0 ? "Survivor Cocoon Left" : "Survivor Cocoon Right");
            }
            for (var i = 0; i < 3; i++)
            {
                var piece = new GameObject(_meshes[i].name);
                piece.transform.SetParent(transform, false);
                piece.transform.localPosition = _homes[i];
                piece.AddComponent<MeshFilter>().sharedMesh = _meshes[i];
                _pieces[i] = piece.transform;
                if (materials == null)
                {
                    continue;
                }
                BlightMaterials.PadLiving(_meshes[i], materials);
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
                _renderers[i] = renderer;
            }
        }

        private static Material[] Materials()
        {
            var sinew = BlightMaterials.Sinew(null);
            var flesh = BlightMaterials.Flesh(null);
            var bone = BlightMaterials.Bone(null);
            if (sinew == null || flesh == null || bone == null)
            {
                return null;
            }
            return new[] { sinew, flesh, bone };
        }

        private static void BuildBase(MeshBuilder mesh, SeededRandom random, float height, int seed)
        {
            mesh.Submesh(Sinew);
            BlightShapes.Nodule(mesh, new Vector3(0f, 0.02f, 0.12f), new Vector3(0.86f, 0.24f, 0.72f), seed, 0.3f, 0.7f, 1);
            mesh.Submesh(Flesh);
            BlightShapes.Nodule(mesh, new Vector3(-0.52f, 0.1f, 0.34f), new Vector3(0.2f, 0.15f, 0.18f), seed + 5, 0.22f, 0.4f, 0);
            mesh.Submesh(Bone);
            BlightShapes.Nodule(mesh, new Vector3(0.58f, 0.08f, -0.1f), new Vector3(0.12f, 0.09f, 0.11f), seed + 9, 0.18f, 0.4f, -1);
            mesh.Submesh(Sinew);
            var roots = random.Range(5, 8);
            for (var i = 0; i < roots; i++)
            {
                var angle = i * Tau / roots + random.Range(-0.35f, 0.35f);
                var heading = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                BlightShapes.Strand(mesh, random, heading * 0.62f + Vector3.up * 0.12f, heading, random.Range(1.4f, 2.8f), random.Range(0.06f, 0.1f), 6);
            }
            for (var i = 0; i < 3; i++)
            {
                var angle = Mathf.PI * 0.5f + (i - 1) * 0.9f + random.Range(-0.2f, 0.2f);
                var heading = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                BlightShapes.Tendril(mesh, random, heading * 0.5f + Vector3.up * 0.1f, heading, random.Range(0.7f, 1.1f) * height * 0.6f, random.Range(0.05f, 0.08f), random.Range(120f, 220f), 6);
            }
        }

        private static void BuildHalf(MeshBuilder mesh, SeededRandom random, float height, float side, int seed)
        {
            mesh.Submesh(Sinew);
            var neck = side < 0f ? FrontNeck : FrontArm;
            BlightShapes.Nodule(mesh, new Vector3(side * 0.17f, height * neck * 0.5f, -0.13f), new Vector3(0.28f, height * neck * 0.5f, 0.15f), seed + 17, 0.24f, 1f, 1);
            BlightShapes.Nodule(mesh, new Vector3(side * 0.3f, height * 0.32f, -0.17f), new Vector3(0.21f, height * 0.2f, 0.16f), seed + 19, 0.36f, 1f, 0);
            BlightShapes.Nodule(mesh, new Vector3(side * 0.08f, height * neck * 0.82f, -0.2f), new Vector3(0.17f, height * 0.11f, 0.12f), seed + 23, 0.34f, 1f, 0);
            BlightShapes.Nodule(mesh, new Vector3(side * 0.22f, height * 0.46f, 0.52f), new Vector3(0.34f, height * 0.46f, 0.25f), seed, 0.32f, 0f, 1);
            BlightShapes.Nodule(mesh, new Vector3(side * 0.24f, height * 0.84f, 0.5f), new Vector3(0.24f, height * 0.13f, 0.2f), seed + 3, 0.3f, 0f, 0);
            BlightShapes.Nodule(mesh, new Vector3(side * 0.2f, height * 0.2f, -0.12f), new Vector3(0.3f, height * 0.22f, 0.26f), seed + 7, 0.3f, 0.4f, 1);
            var low = side < 0f ? 0.38f : 0.46f;
            var high = side < 0f ? 0.62f : 0.72f;
            Band(mesh, random, height, side, low, low + 0.12f, 0.12f, 0.3f);
            Band(mesh, random, height, side, high, high + 0.08f, 0.1f, 0.2f);
            Band(mesh, random, height, side, 0.28f, 0.34f, 0.13f, 0.15f);
            Band(mesh, random, height, side, neck - 0.06f, neck - 0.02f, 0.09f, 0.35f);
            BlightShapes.Cord(mesh, random, new Vector3(side * 0.3f, height * 0.9f, 0.46f), new Vector3(side * 0.36f, height * 0.56f, -0.16f), 0.05f, -0.1f, 6);
            mesh.Submesh(Flesh);
            BlightShapes.Nodule(mesh, new Vector3(side * 0.44f, height * (low + 0.04f), 0.08f), new Vector3(0.1f, 0.08f, 0.09f), seed + 11, 0.25f, 0f, 0);
            mesh.Submesh(Bone);
            BlightShapes.Nodule(mesh, new Vector3(side * 0.4f, height * 0.7f, 0.42f), new Vector3(0.07f, 0.06f, 0.07f), seed + 13, 0.2f, 0f, -1);
            mesh.Submesh(Sinew);
        }

        private static void Band(MeshBuilder mesh, SeededRandom random, float height, float side, float from01, float to01, float radius, float reachPast)
        {
            var wobble = random.Range(0f, 10f);
            var swell = BlightShapes.Paint(0.08f, 1f, 0f, 0.85f);
            var start = mesh.VertexCount;
            var sides = 7;
            var stride = sides + 1;
            var along = 0f;
            var right = Vector3.zero;
            var total = Mathf.PI + reachPast;
            for (var i = 0; i <= BandSteps; i++)
            {
                var t = (float)i / BandSteps;
                var angle = side * total * t;
                var ring = 1f + 0.08f * Mathf.Sin(t * 9f + wobble);
                var y = height * Mathf.Lerp(from01, to01, t);
                _band[i] = new Vector3(Mathf.Sin(angle) * 0.44f * ring, y, Mathf.Cos(angle) * 0.36f * ring + 0.12f);
            }
            for (var i = 0; i <= BandSteps; i++)
            {
                var t = (float)i / BandSteps;
                var tangent = _band[Mathf.Min(BandSteps, i + 1)] - _band[Mathf.Max(0, i - 1)];
                tangent = tangent.sqrMagnitude > 1e-10f ? tangent.normalized : Vector3.forward;
                if (i == 0)
                {
                    right = Vector3.up;
                }
                right -= tangent * Vector3.Dot(right, tangent);
                right = right.sqrMagnitude > 1e-8f ? right.normalized : Vector3.up;
                var up = Vector3.Cross(tangent, right);
                if (i > 0)
                {
                    along += (_band[i] - _band[i - 1]).magnitude;
                }
                var taper = t < 0.82f ? 1f : Mathf.Lerp(1f, 0.05f, (t - 0.82f) / 0.18f);
                var r = radius * taper * (0.78f + 0.35f * Mathf.Abs(Mathf.Sin(t * 11f + wobble)));
                mesh.Paint(swell);
                var girth = Tau * Mathf.Max(r, 0.02f);
                for (var k = 0; k <= sides; k++)
                {
                    var a = (k == sides ? 0f : (float)k / sides) * Tau;
                    var radial = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                    mesh.Vertex(_band[i] + radial * r, radial, new Vector2((float)k / sides * girth, along));
                }
            }
            for (var i = 0; i < BandSteps; i++)
            {
                for (var k = 0; k < sides; k++)
                {
                    var a = start + i * stride + k;
                    var c = a + stride;
                    mesh.Indices(a, a + 1, c + 1);
                    mesh.Indices(a, c + 1, c);
                }
            }
        }

        private static float Ease(float t)
        {
            return t * t * (3f - 2f * t);
        }

        private void OnDestroy()
        {
            for (var i = 0; i < _meshes.Length; i++)
            {
                if (_meshes[i] != null)
                {
                    Destroy(_meshes[i]);
                    _meshes[i] = null;
                }
            }
        }
    }
}
