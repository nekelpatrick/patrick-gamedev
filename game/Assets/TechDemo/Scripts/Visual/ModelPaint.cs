using UnityEngine;

namespace TechDemo
{
    public sealed class ModelPaint
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly Renderer[] _renderers;
        private readonly int[] _first;
        private readonly int[] _count;
        private readonly Color[] _bases;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private Color _shown = Color.white;
        private bool _active;

        public ModelPaint(Renderer[] renderers)
        {
            _renderers = renderers ?? new Renderer[0];
            _first = new int[_renderers.Length];
            _count = new int[_renderers.Length];
            int total = 0;
            for (int i = 0; i < _renderers.Length; i++)
            {
                _first[i] = total;
                _count[i] = _renderers[i] != null ? _renderers[i].sharedMaterials.Length : 0;
                total += _count[i];
            }
            _bases = new Color[total];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_count[i] == 0)
                {
                    continue;
                }
                var shared = _renderers[i].sharedMaterials;
                for (int m = 0; m < shared.Length; m++)
                {
                    var material = shared[m];
                    _bases[_first[i] + m] = material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white;
                }
            }
        }

        public bool Active => _active;

        public Color Shown => _shown;

        public void Show(Color multiply)
        {
            if (Plain(multiply))
            {
                Clear();
                return;
            }
            if (_active && Same(multiply, _shown))
            {
                return;
            }
            _shown = multiply;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var renderer = _renderers[i];
                for (int m = 0; m < _count[i]; m++)
                {
                    var color = _bases[_first[i] + m];
                    _block.Clear();
                    _block.SetColor(BaseColorId, new Color(color.r * multiply.r, color.g * multiply.g, color.b * multiply.b, color.a));
                    renderer.SetPropertyBlock(_block, m);
                }
            }
            _active = true;
        }

        public void Clear()
        {
            _shown = Color.white;
            if (!_active)
            {
                return;
            }
            _active = false;
            for (int i = 0; i < _renderers.Length; i++)
            {
                for (int m = 0; m < _count[i]; m++)
                {
                    _renderers[i].SetPropertyBlock(null, m);
                }
            }
        }

        private static bool Plain(Color color)
        {
            return Mathf.Abs(color.r - 1f) < 0.002f && Mathf.Abs(color.g - 1f) < 0.002f && Mathf.Abs(color.b - 1f) < 0.002f;
        }

        private static bool Same(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f && Mathf.Abs(a.b - b.b) < 0.002f;
        }
    }
}
