using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PatrickGamedev.Core.Rendering
{
    public sealed class OccluderFadeSwap
    {
        public const string NameSuffix = " (fade)";
        public const string AlphaTestKeyword = "_ALPHATEST_ON";

        private static readonly int CutoffId = Shader.PropertyToID("_Cutoff");

        private readonly Dictionary<Material, Material> _copies = new Dictionary<Material, Material>();
        private readonly List<Material> _made = new List<Material>();
        private readonly Shader _fade;
        private readonly string _sourceShaderName;

        public OccluderFadeSwap(Shader fade, string sourceShaderName)
        {
            _fade = fade;
            _sourceShaderName = sourceShaderName;
        }

        public bool Usable => OccluderFade.IsReady(_fade);

        public int Count => _made.Count;

        public bool CanFade(Material material)
        {
            if (!Usable || material == null || material.shader == null || material.shader == _fade)
            {
                return false;
            }
            if (!string.IsNullOrEmpty(_sourceShaderName) && material.shader.name != _sourceShaderName)
            {
                return false;
            }
            return material.renderQueue <= (int)RenderQueue.GeometryLast;
        }

        public Material FadeOf(Material material)
        {
            if (material == null)
            {
                return null;
            }
            if (_copies.TryGetValue(material, out var made) && made != null)
            {
                return made;
            }
            if (!CanFade(material))
            {
                return material;
            }
            var copy = new Material(material);
            copy.name = material.name + NameSuffix;
            copy.shader = _fade;
            if (!material.IsKeywordEnabled(AlphaTestKeyword) && copy.HasProperty(CutoffId))
            {
                copy.SetFloat(CutoffId, 0f);
            }
            _copies[material] = copy;
            _made.Add(copy);
            return copy;
        }

        public int Swap(Renderer renderer)
        {
            if (renderer == null || !Usable)
            {
                return 0;
            }
            var materials = renderer.sharedMaterials;
            var swapped = 0;
            for (var i = 0; i < materials.Length; i++)
            {
                var faded = FadeOf(materials[i]);
                if (faded != materials[i])
                {
                    materials[i] = faded;
                    swapped++;
                }
            }
            if (swapped > 0)
            {
                renderer.sharedMaterials = materials;
            }
            return swapped;
        }

        public int Swap(IReadOnlyList<Renderer> renderers)
        {
            if (renderers == null)
            {
                return 0;
            }
            var swapped = 0;
            for (var i = 0; i < renderers.Count; i++)
            {
                swapped += Swap(renderers[i]);
            }
            return swapped;
        }

        public void Release()
        {
            for (var i = 0; i < _made.Count; i++)
            {
                if (_made[i] == null)
                {
                    continue;
                }
                if (Application.isPlaying)
                {
                    Object.Destroy(_made[i]);
                }
                else
                {
                    Object.DestroyImmediate(_made[i]);
                }
            }
            _made.Clear();
            _copies.Clear();
        }
    }
}
