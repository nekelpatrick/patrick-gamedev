using System;
using UnityEngine;

namespace TechDemo
{
    [Serializable]
    public struct RegionMood
    {
        [SerializeField] private LightLook _look;
        [SerializeField] private Color _sun;
        [SerializeField] private float _sunIntensity;
        [SerializeField] private float _shadowStrength;
        [SerializeField] private Color _fill;
        [SerializeField] private float _fillIntensity;
        [SerializeField] private Color _highlights;
        [SerializeField] private float _reach;

        public RegionMood(LightLook look, Color sun, float sunIntensity, float shadowStrength, Color fill, float fillIntensity, Color highlights, float reach)
        {
            _look = look;
            _sun = sun;
            _sunIntensity = sunIntensity;
            _shadowStrength = shadowStrength;
            _fill = fill;
            _fillIntensity = fillIntensity;
            _highlights = highlights;
            _reach = reach;
        }

        public LightLook Look => _look;

        public Color Sun => _sun;

        public float SunIntensity => _sunIntensity;

        public float ShadowStrength => _shadowStrength;

        public Color Fill => _fill;

        public float FillIntensity => _fillIntensity;

        public Color Highlights => _highlights;

        public float Reach => _reach;

        public static RegionMood Lerp(in RegionMood a, in RegionMood b, float t)
        {
            return new RegionMood(
                LightLook.Lerp(a._look, b._look, t),
                Color.Lerp(a._sun, b._sun, t),
                Mathf.Lerp(a._sunIntensity, b._sunIntensity, t),
                Mathf.Lerp(a._shadowStrength, b._shadowStrength, t),
                Color.Lerp(a._fill, b._fill, t),
                Mathf.Lerp(a._fillIntensity, b._fillIntensity, t),
                Color.Lerp(a._highlights, b._highlights, t),
                Mathf.Lerp(a._reach, b._reach, t));
        }
    }
}
