using System;
using UnityEngine;

namespace TechDemo
{
    [Serializable]
    public struct LightLook
    {
        [SerializeField] private Color _sky;
        [SerializeField] private Color _equator;
        [SerializeField] private Color _ground;
        [SerializeField] private Color _fog;
        [SerializeField] private float _fogStart;
        [SerializeField] private float _fogEnd;
        [SerializeField] private float _exposure;
        [SerializeField] private float _contrast;
        [SerializeField] private float _saturation;
        [SerializeField] private Color _filter;
        [SerializeField] private float _vignette;
        [SerializeField] private float _temperature;

        public LightLook(Color sky, Color equator, Color ground, Color fog, float fogStart, float fogEnd, float exposure, float contrast, float saturation, Color filter, float vignette, float temperature)
        {
            _sky = sky;
            _equator = equator;
            _ground = ground;
            _fog = fog;
            _fogStart = fogStart;
            _fogEnd = fogEnd;
            _exposure = exposure;
            _contrast = contrast;
            _saturation = saturation;
            _filter = filter;
            _vignette = vignette;
            _temperature = temperature;
        }

        public Color Sky => _sky;

        public Color Equator => _equator;

        public Color Ground => _ground;

        public Color Fog => _fog;

        public float FogStart => _fogStart;

        public float FogEnd => _fogEnd;

        public float Exposure => _exposure;

        public float Contrast => _contrast;

        public float Saturation => _saturation;

        public Color Filter => _filter;

        public float Vignette => _vignette;

        public float Temperature => _temperature;

        public static LightLook Lerp(in LightLook a, in LightLook b, float t)
        {
            return new LightLook(
                Color.Lerp(a._sky, b._sky, t),
                Color.Lerp(a._equator, b._equator, t),
                Color.Lerp(a._ground, b._ground, t),
                Color.Lerp(a._fog, b._fog, t),
                Mathf.Lerp(a._fogStart, b._fogStart, t),
                Mathf.Lerp(a._fogEnd, b._fogEnd, t),
                Mathf.Lerp(a._exposure, b._exposure, t),
                Mathf.Lerp(a._contrast, b._contrast, t),
                Mathf.Lerp(a._saturation, b._saturation, t),
                Color.Lerp(a._filter, b._filter, t),
                Mathf.Lerp(a._vignette, b._vignette, t),
                Mathf.Lerp(a._temperature, b._temperature, t));
        }
    }
}
