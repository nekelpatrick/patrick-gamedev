using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    internal sealed class FxMaterials
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SoftFadeParamsId = Shader.PropertyToID("_SoftParticleFadeParams");

        private readonly Material[] _bases = new Material[FxMaterialSpecs.Count];
        private readonly Texture2D[] _textures = new Texture2D[FxTextures.Count];
        private readonly List<Material> _variants = new List<Material>();
        private readonly List<int> _variantKeys = new List<int>();
        private readonly List<Object> _owned = new List<Object>();

        public static int TintId => BaseColorId;

        public Material Get(FxMaterialKind kind)
        {
            return Get(kind, 1f);
        }

        public Material Get(FxMaterialKind kind, float intensity)
        {
            var baseMaterial = Base(kind);
            if (baseMaterial == null || Mathf.Abs(intensity - 1f) < 0.01f)
            {
                return baseMaterial;
            }

            var key = (int)kind * 1000 + Mathf.RoundToInt(intensity * 20f);
            var found = _variantKeys.IndexOf(key);
            if (found >= 0)
            {
                return _variants[found];
            }

            var material = new Material(baseMaterial);
            material.name = baseMaterial.name + " Hot";
            SetTint(material, new Color(intensity, intensity, intensity, 1f));
            _variants.Add(material);
            _variantKeys.Add(key);
            _owned.Add(material);
            return material;
        }

        public Texture2D Texture(FxTexture id)
        {
            var index = (int)id;
            if (_textures[index] != null)
            {
                return _textures[index];
            }

            var texture = Resources.Load<Texture2D>(DemoPaths.Fx + FxTextures.FileName(id));
            if (texture == null)
            {
                texture = FxTextures.Create(id, false);
                _owned.Add(texture);
            }

            _textures[index] = texture;
            return texture;
        }

        public void Own(Object owned)
        {
            if (owned != null)
            {
                _owned.Add(owned);
            }
        }

        public void Release()
        {
            for (var i = 0; i < _owned.Count; i++)
            {
                if (_owned[i] != null)
                {
                    Object.Destroy(_owned[i]);
                }
            }

            _owned.Clear();
            _variants.Clear();
            _variantKeys.Clear();
            for (var i = 0; i < _bases.Length; i++)
            {
                _bases[i] = null;
            }

            for (var i = 0; i < _textures.Length; i++)
            {
                _textures[i] = null;
            }
        }

        public static void SetTint(Material material, Color linear)
        {
            var value = new Vector4(linear.r, linear.g, linear.b, linear.a);
            if (material.HasProperty(BaseColorId))
            {
                material.SetVector(BaseColorId, value);
            }
            else if (material.HasProperty(ColorId))
            {
                material.SetVector(ColorId, value);
            }
        }

        private Material Base(FxMaterialKind kind)
        {
            var index = (int)kind;
            if (_bases[index] == null)
            {
                _bases[index] = Load(kind);
            }

            return _bases[index];
        }

        private Material Load(FxMaterialKind kind)
        {
            var asset = Resources.Load<Material>(DemoPaths.Materials + FxMaterialSpecs.AssetName(kind));
            if (asset != null)
            {
                return asset;
            }

            var texture = Texture(FxMaterialSpecs.Texture(kind));
            var template = Resources.Load<Material>(FxMaterialSpecs.Additive(kind) ? DemoPaths.FxAdditiveMaterial : DemoPaths.FxAlphaMaterial);
            Material material;
            if (template != null)
            {
                material = new Material(template);
                material.mainTexture = texture;
                var soft = FxMaterialSpecs.SoftFadeDistance(kind);
                if (material.HasProperty(SoftFadeParamsId))
                {
                    material.SetVector(SoftFadeParamsId, soft > 0f ? new Vector4(0f, 1f / soft, 0f, 0f) : Vector4.zero);
                }
            }
            else
            {
                var shader = Shader.Find(FxMaterialSpecs.FallbackShader);
                if (shader == null)
                {
                    return null;
                }

                material = new Material(shader);
                material.mainTexture = texture;
            }

            material.name = FxMaterialSpecs.AssetName(kind);
            _owned.Add(material);
            return material;
        }
    }
}
