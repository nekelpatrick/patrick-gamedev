using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class LightShafts : MonoBehaviour
    {
        private const int Rows = 6;
        private const int VerticesPerShaft = Rows * 2;
        private const int IndicesPerShaft = (Rows - 1) * 6;
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly float[] Profile = { 0f, 0.8f, 1f, 0.78f, 0.38f, 0f };

        [SerializeField] private int _shaftsPerRegion = 5;
        [SerializeField] private float _minLength = 21f;
        [SerializeField] private float _maxLength = 30f;
        [SerializeField] private float _minWidth = 1f;
        [SerializeField] private float _maxWidth = 2.5f;
        [SerializeField] private float _bottomSpread = 1.35f;
        [SerializeField] private float _edgeInset = 5f;
        [SerializeField] private float _southInset = 3f;
        [SerializeField] private float _northInset = 15f;
        [SerializeField] private Color _color = LightingPalette.ShaftColor;
        [SerializeField] private float _brightness = 1.4f;
        [SerializeField] private float _peak = 0.2f;
        [SerializeField] private float _rest = 0.03f;
        [SerializeField] private float _clearRadius = 6f;
        [SerializeField] private float _clearFeather = 3f;
        [SerializeField] private float _clearFade = 0.6f;
        [SerializeField] private float _lowerSeconds = 2f;
        [SerializeField] private float _holdSeconds = 1.6f;
        [SerializeField] private float _settleSeconds = 4.5f;
        [SerializeField] private float _flicker = 0.3f;
        [SerializeField] private float _driftSpeed = 0.09f;
        [SerializeField] private float _sway = 0.45f;
        [SerializeField] private float _scrollSpeed = 0.018f;
        [SerializeField] private float _streakRepeat = 1.6f;
        [SerializeField] private int _textureWidth = 64;
        [SerializeField] private int _textureHeight = 128;

        private Material _material;
        private Texture2D _texture;
        private Mesh[] _meshes;
        private MeshRenderer[] _renderers;
        private Vector3[][] _vertices;
        private Color32[][] _colors;
        private Vector2[][] _uvs;
        private Vector3[] _ground;
        private float[] _length;
        private float[] _width;
        private float[] _phase;
        private bool[] _shown;
        private float[] _shownAt;
        private Vector3 _axis = Vector3.up;
        private float _night;
        private float _daylight;
        private int _count;
        private bool _built;

        public float Presence { get; private set; }

        public void Build(Material template, Vector3 sunForward, int seed)
        {
            if (_built || template == null)
            {
                return;
            }

            _count = Mathf.Clamp(_shaftsPerRegion, 1, 8);
            _axis = -sunForward.normalized;
            if (_axis.y < 0.1f)
            {
                _axis.y = 0.1f;
                _axis.Normalize();
            }

            _texture = MakeTexture();
            _material = new Material(template);
            _material.name = template.name + " (shafts)";
            _material.SetTexture(BaseMapId, _texture);
            _material.SetColor(BaseColorId, new Color(_color.r * _brightness, _color.g * _brightness, _color.b * _brightness, 1f));

            var regions = WorldLayout.RegionCount;
            _meshes = new Mesh[regions];
            _renderers = new MeshRenderer[regions];
            _vertices = new Vector3[regions][];
            _colors = new Color32[regions][];
            _uvs = new Vector2[regions][];
            _shown = new bool[regions];
            _shownAt = new float[regions];
            _ground = new Vector3[regions * _count];
            _length = new float[regions * _count];
            _width = new float[regions * _count];
            _phase = new float[regions * _count];
            var random = new SeededRandom(seed);
            for (var r = 0; r < regions; r++)
            {
                PlaceShafts(r, random);
                BuildRegion(r);
            }

            _built = true;
        }

        public void Show(int region, bool instant, float clock)
        {
            if (!_built || region < 0 || region >= _shown.Length || (_shown[region] && !instant))
            {
                return;
            }

            _shown[region] = true;
            _shownAt[region] = instant ? clock - (_lowerSeconds + _holdSeconds + _settleSeconds + 1f) : clock;
        }

        public void SetSky(float night, float daylight)
        {
            _night = Mathf.Clamp01(night);
            _daylight = Mathf.Clamp01(daylight);
        }

        public static float Clearance(Vector3 ground, Vector3 focus, float radius, float feather)
        {
            var dx = ground.x - focus.x;
            var dz = ground.z - focus.z;
            var distance = Mathf.Sqrt(dx * dx + dz * dz);
            var inner = Mathf.Max(0f, radius - Mathf.Max(0.01f, feather));
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, Mathf.Max(inner + 0.01f, radius), distance));
        }

        public void Tick(float clock, Vector3 cameraPosition, Vector3 focus)
        {
            if (!_built)
            {
                return;
            }

            var dusk = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.6f, _night))) * (1f - _clearFade * _daylight * _daylight);
            var presence = 0f;
            for (var r = 0; r < _meshes.Length; r++)
            {
                var strength = _shown[r] ? Envelope(clock - _shownAt[r]) * dusk : 0f;
                var visible = strength > 0.002f;
                if (_renderers[r].enabled != visible)
                {
                    _renderers[r].enabled = visible;
                }

                if (!visible)
                {
                    continue;
                }

                presence = Mathf.Max(presence, strength);
                var lowered = Lowered(clock - _shownAt[r]);
                WriteRegion(r, clock, strength, lowered, cameraPosition, focus);
            }

            Presence = presence;
        }

        private void OnDestroy()
        {
            if (_meshes != null)
            {
                for (var i = 0; i < _meshes.Length; i++)
                {
                    Release(_meshes[i]);
                }
            }

            Release(_material);
            Release(_texture);
        }

        private void PlaceShafts(int region, SeededRandom random)
        {
            var half = WorldLayout.Width * 0.5f - _edgeInset;
            var south = WorldLayout.RegionMinZ(region) + _southInset;
            var north = Mathf.Max(south + 1f, WorldLayout.RegionMaxZ(region) - _northInset);
            var span = 2f * half / _count;
            for (var s = 0; s < _count; s++)
            {
                var index = region * _count + s;
                var x = -half + span * (s + random.Range(0.15f, 0.85f));
                var z = random.Range(south, north);
                _ground[index] = new Vector3(x, 0f, z);
                _length[index] = random.Range(_minLength, _maxLength);
                _width[index] = random.Range(_minWidth, _maxWidth);
                _phase[index] = random.Range(0f, 100f);
            }
        }

        private void BuildRegion(int region)
        {
            var vertexCount = _count * VerticesPerShaft;
            _vertices[region] = new Vector3[vertexCount];
            _colors[region] = new Color32[vertexCount];
            _uvs[region] = new Vector2[vertexCount];
            var triangles = new int[_count * IndicesPerShaft];
            for (var s = 0; s < _count; s++)
            {
                var v = s * VerticesPerShaft;
                var t = s * IndicesPerShaft;
                for (var k = 0; k < Rows - 1; k++)
                {
                    var a = v + k * 2;
                    triangles[t++] = a;
                    triangles[t++] = a + 2;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 2;
                    triangles[t++] = a + 3;
                }
            }

            var mesh = new Mesh();
            mesh.name = "Light Shafts " + region;
            mesh.MarkDynamic();
            mesh.vertices = _vertices[region];
            mesh.colors32 = _colors[region];
            mesh.uv = _uvs[region];
            mesh.triangles = triangles;
            var center = WorldLayout.RegionCenter(region);
            mesh.bounds = new Bounds(new Vector3(0f, _maxLength * 0.5f, center.z + _maxLength * 0.5f), new Vector3(WorldLayout.Width + _maxLength * 2f, _maxLength * 1.5f, WorldLayout.RegionDepth + _maxLength * 2f));
            _meshes[region] = mesh;

            var host = new GameObject("Shafts " + WorldLayout.RegionName(region));
            host.transform.SetParent(transform, false);
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.allowOcclusionWhenDynamic = false;
            renderer.enabled = false;
            _renderers[region] = renderer;
        }

        private void WriteRegion(int region, float clock, float strength, float lowered, Vector3 cameraPosition, Vector3 focus)
        {
            var vertices = _vertices[region];
            var colors = _colors[region];
            var uvs = _uvs[region];
            for (var s = 0; s < _count; s++)
            {
                var index = region * _count + s;
                var phase = _phase[index];
                var drift = clock * _driftSpeed;
                var flicker = 1f - _flicker + _flicker * Mathf.PerlinNoise(phase, drift);
                var swayAmount = (Mathf.PerlinNoise(drift * 0.7f, phase + 31f) - 0.5f) * 2f * _sway;
                var length = _length[index];
                var top = _ground[index] + _axis * length;
                var bottom = top + (_ground[index] - top) * lowered;
                var middle = (top + bottom) * 0.5f;
                var side = Vector3.Cross(_axis, cameraPosition - middle);
                if (side.sqrMagnitude < 0.0001f)
                {
                    side = Vector3.right;
                }

                side.Normalize();
                var halfTop = _width[index] * 0.5f;
                var halfBottom = halfTop * _bottomSpread;
                var scroll = clock * _scrollSpeed + phase;
                var alphaScale = strength * flicker * Clearance(_ground[index], focus, _clearRadius, _clearFeather) * 255f;
                var v = s * VerticesPerShaft;
                for (var k = 0; k < Rows; k++)
                {
                    var along = k / (float)(Rows - 1);
                    var point = bottom + (top - bottom) * along + side * swayAmount * along;
                    var half = halfBottom + (halfTop - halfBottom) * along;
                    vertices[v] = point - side * half;
                    vertices[v + 1] = point + side * half;
                    var alpha = (byte)Mathf.Clamp(Profile[k] * alphaScale, 0f, 255f);
                    colors[v] = new Color32(255, 255, 255, alpha);
                    colors[v + 1] = colors[v];
                    var texV = along * _streakRepeat * lowered + scroll;
                    uvs[v] = new Vector2(0f, texV);
                    uvs[v + 1] = new Vector2(1f, texV);
                    v += 2;
                }
            }

            var mesh = _meshes[region];
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
        }

        private float Envelope(float age)
        {
            if (age <= 0f)
            {
                return 0f;
            }

            if (age < _lowerSeconds)
            {
                return _peak * Mathf.SmoothStep(0f, 1f, age / _lowerSeconds);
            }

            age -= _lowerSeconds;
            if (age < _holdSeconds)
            {
                return _peak;
            }

            age -= _holdSeconds;
            return Mathf.Lerp(_peak, _rest, Mathf.SmoothStep(0f, 1f, age / Mathf.Max(0.01f, _settleSeconds)));
        }

        private float Lowered(float age)
        {
            var t = Mathf.Clamp01(age / Mathf.Max(0.01f, _lowerSeconds * 1.2f));
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        private Texture2D MakeTexture()
        {
            var width = Mathf.Max(8, _textureWidth);
            var height = Mathf.Max(8, _textureHeight);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false);
            texture.name = "Light Shaft";
            texture.wrapModeU = TextureWrapMode.Clamp;
            texture.wrapModeV = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                var v = y / (float)height;
                for (var x = 0; x < width; x++)
                {
                    var u = (x + 0.5f) / width;
                    var across = (u - 0.5f) / 0.27f;
                    var edge = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 10f);
                    var profile = Mathf.Exp(-across * across) * edge * edge;
                    var streak = 0.5f
                        + 0.22f * Mathf.Sin(2f * Mathf.PI * (3f * u + v + 0.25f * Mathf.Sin(2f * Mathf.PI * v)))
                        + 0.16f * Mathf.Sin(2f * Mathf.PI * (7f * u - 2f * v + 0.4f))
                        + 0.12f * Mathf.Sin(2f * Mathf.PI * (13f * u + 3f * v + 0.7f));
                    var alpha = profile * (0.55f + 0.45f * Mathf.Clamp01(streak));
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f + 0.5f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static void Release(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}
