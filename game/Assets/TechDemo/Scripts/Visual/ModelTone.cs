using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public sealed class ModelTone
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public const int KeepQueue = -1;

        private readonly Color _tone;
        private readonly List<Object> _owned;
        private readonly int _queue;
        private readonly List<Material> _sources = new List<Material>(4);
        private readonly List<Material> _toned = new List<Material>(4);

        public ModelTone(Color tone, List<Object> owned)
            : this(tone, owned, KeepQueue)
        {
        }

        public ModelTone(Color tone, List<Object> owned, int queue)
        {
            _tone = new Color(tone.r, tone.g, tone.b, 1f);
            _owned = owned;
            _queue = queue;
        }

        public int Count => _toned.Count;

        public bool Plain => Mathf.Abs(_tone.r - 1f) < 0.002f && Mathf.Abs(_tone.g - 1f) < 0.002f && Mathf.Abs(_tone.b - 1f) < 0.002f;

        public Material Apply(Material source)
        {
            if (source == null)
            {
                return source;
            }
            bool tint = !Plain && source.HasProperty(BaseColorId);
            int queue = _queue == KeepQueue || source.renderQueue > DrawOrder.LastOpaque ? source.renderQueue : _queue;
            if (!tint && queue == source.renderQueue)
            {
                return source;
            }
            for (int i = 0; i < _sources.Count; i++)
            {
                if (ReferenceEquals(_sources[i], source))
                {
                    return _toned[i];
                }
            }
            var material = new Material(source);
            material.name = source.name;
            if (tint)
            {
                var color = source.GetColor(BaseColorId);
                material.SetColor(BaseColorId, new Color(color.r * _tone.r, color.g * _tone.g, color.b * _tone.b, color.a));
            }
            if (queue != source.renderQueue)
            {
                material.renderQueue = queue;
            }
            _sources.Add(source);
            _toned.Add(material);
            if (_owned != null)
            {
                _owned.Add(material);
            }
            return material;
        }

        public void Paint(Renderer[] renderers)
        {
            if (renderers == null || (Plain && _queue == KeepQueue))
            {
                return;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }
                var shared = renderer.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < shared.Length; m++)
                {
                    var toned = Apply(shared[m]);
                    if (!ReferenceEquals(toned, shared[m]))
                    {
                        shared[m] = toned;
                        changed = true;
                    }
                }
                if (changed)
                {
                    renderer.sharedMaterials = shared;
                }
            }
        }
    }
}
