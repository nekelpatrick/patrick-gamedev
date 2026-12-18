using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class CommanderMark
    {
        public const int Segments = 48;
        private const float ArmedBoost = 1.5f;

        private static readonly Color DayColor = new Color(0.94f, 0.91f, 0.84f, 1f);
        private static readonly Color NightColor = new Color(0.94f, 0.91f, 0.84f, 1f);
        private static readonly Color ArmedColor = new Color(1f, 0.88f, 0.6f, 1f);

        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Renderer _renderer;
        private Mesh _mesh;
        private float _night = -1f;
        private bool _shown = true;
        private bool _armed;

        public CommanderMark(Transform anchor, Material glow, float radius, float width)
        {
            if (anchor == null || glow == null)
            {
                return;
            }
            var host = new GameObject("Commander Mark");
            host.transform.SetParent(anchor, false);
            host.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            _mesh = Ring(radius, width, Segments);
            host.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = host.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _renderer = renderer;
        }

        public bool Built => _renderer != null;

        public bool Shown => _renderer != null && _renderer.enabled;

        public Mesh Mesh => _mesh;

        public void Dispose()
        {
            if (_mesh == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Object.Destroy(_mesh);
            }
            else
            {
                Object.DestroyImmediate(_mesh);
            }
            _mesh = null;
        }

        public static Color Tint(float night, float strength, bool armed)
        {
            var power = Mathf.Max(0f, strength);
            var color = armed ? ArmedColor * (power * ArmedBoost) : Color.Lerp(DayColor, NightColor, Mathf.Clamp01(night)) * power;
            color.a = 1f;
            return color;
        }

        public static Mesh Ring(float radius, float width, int segments)
        {
            segments = Mathf.Max(3, segments);
            var half = Mathf.Max(0.01f, width) * 0.5f;
            var vertices = new Vector3[segments * 3];
            var uvs = new Vector2[segments * 3];
            var triangles = new int[segments * 12];
            for (var i = 0; i < segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i * 3] = dir * Mathf.Max(0f, radius - half);
                vertices[i * 3 + 1] = dir * radius;
                vertices[i * 3 + 2] = dir * (radius + half);
                uvs[i * 3] = new Vector2(0.5f, 0.02f);
                uvs[i * 3 + 1] = new Vector2(0.5f, 0.5f);
                uvs[i * 3 + 2] = new Vector2(0.5f, 0.98f);
                var next = (i + 1) % segments;
                var t = i * 12;
                for (var band = 0; band < 2; band++)
                {
                    var a = i * 3 + band;
                    var b = next * 3 + band;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                }
            }
            var mesh = new Mesh();
            mesh.name = "Commander Mark";
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Tick(float night, float strength, bool shown, bool armed)
        {
            if (_renderer == null)
            {
                return;
            }
            if (shown != _shown)
            {
                _shown = shown;
                _renderer.enabled = shown;
            }
            if (armed == _armed && Mathf.Abs(night - _night) < 0.02f)
            {
                return;
            }
            _armed = armed;
            _night = night;
            var color = Tint(night, strength, armed);
            _block.SetColor(ArenaMaterials.BaseColorId, color);
            _block.SetColor(ArenaMaterials.ColorId, color);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
