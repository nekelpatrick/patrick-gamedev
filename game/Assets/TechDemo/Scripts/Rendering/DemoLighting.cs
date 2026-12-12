using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TechDemo
{
    public sealed class DemoLighting : MonoBehaviour
    {
        private const float LightOffThreshold = 0.0005f;
        private const float MainLightSwitch = 0.5f;
        private const float DegreesPerTurn = 360f;

        [Header("Sun")]
        [SerializeField] private Color _sunColor = LightingPalette.SunColor;
        [SerializeField] private Color _sunsetColor = LightingPalette.SunsetColor;
        [SerializeField] private float _sunIntensity = 3.2f;
        [SerializeField] private float _sunElevation = 24f;
        [SerializeField] private float _sunsetElevation = 14f;
        [SerializeField] private float _sunHeading = 145f;
        [SerializeField] private float _sunShadowStrength = 0.85f;
        [SerializeField] private float _sunDepthBias = 0.6f;
        [SerializeField] private float _sunNormalBias = 0.35f;
        [SerializeField] private float _sunFadeEnd = 0.6f;
        [SerializeField] private float _sunShadowFadeStart = 0.3f;

        [Header("Moon")]
        [SerializeField] private Color _moonColor = LightingPalette.MoonColor;
        [SerializeField] private float _moonIntensity = 1.05f;
        [SerializeField] private float _moonElevation = 42f;
        [SerializeField] private float _moonHeading = 22f;
        [SerializeField] private float _moonShadowStrength = 0.7f;
        [SerializeField] private float _moonDepthBias = 0.6f;
        [SerializeField] private float _moonNormalBias = 0.35f;
        [SerializeField] private float _moonRiseStart = 0.4f;
        [SerializeField] private float _moonShadowFadeEnd = 0.7f;

        [Header("Ambient")]
        [SerializeField] private Color _duskSky = LightingPalette.DuskSky;
        [SerializeField] private Color _duskEquator = LightingPalette.DuskEquator;
        [SerializeField] private Color _duskGround = LightingPalette.DuskGround;
        [SerializeField] private Color _nightSky = LightingPalette.NightSky;
        [SerializeField] private Color _nightEquator = LightingPalette.NightEquator;
        [SerializeField] private Color _nightGround = LightingPalette.NightGround;

        [Header("Fog, distances are multiples of the focus distance")]
        [SerializeField] private Color _duskFog = LightingPalette.DuskFog;
        [SerializeField] private Color _nightFog = LightingPalette.NightFog;
        [SerializeField] private float _duskFogStart = LightingPalette.DuskFogStart;
        [SerializeField] private float _duskFogEnd = LightingPalette.DuskFogEnd;
        [SerializeField] private float _nightFogStart = LightingPalette.NightFogStart;
        [SerializeField] private float _nightFogEnd = LightingPalette.NightFogEnd;

        [Header("Grade")]
        [SerializeField] private float _exposure = 1f;
        [SerializeField] private float _nightExposure = -0.4f;
        [SerializeField] private float _contrast = 12f;
        [SerializeField] private float _duskSaturation = -8f;
        [SerializeField] private float _nightSaturation = -30f;
        [SerializeField] private Color _splitShadows = LightingPalette.SplitShadows;
        [SerializeField] private Color _splitHighlights = LightingPalette.SplitHighlights;
        [SerializeField] private float _splitBalance = 0f;

        [Header("Purple guard, hue degrees desaturated after tonemapping")]
        [SerializeField] private bool _purpleGuard = true;
        [SerializeField] private float _purpleGuardStart = 252f;
        [SerializeField] private float _purpleGuardEnd = 333f;
        [SerializeField] private float _purpleGuardFeather = 12f;

        [Header("Bloom")]
        [SerializeField] private float _bloomThreshold = 1f;
        [SerializeField] private float _bloomIntensity = 0.8f;
        [SerializeField] private float _bloomScatter = 0.7f;

        [Header("Lens")]
        [SerializeField] private float _duskVignette = 0.32f;
        [SerializeField] private float _nightVignette = 0.42f;
        [SerializeField] private float _vignetteSmoothness = 0.45f;
        [SerializeField] private FilmGrainLookup _grainType = FilmGrainLookup.Thin1;
        [SerializeField] private float _grainIntensity = 0.16f;
        [SerializeField] private float _grainResponse = 0.8f;
        [SerializeField] private float _chromaticAberration = 0.05f;

        [Header("Depth of field")]
        [SerializeField] private float _defaultFocusDistance = LightingPalette.DefaultFocusDistance;
        [SerializeField] private float _focalLength = 300f;
        [SerializeField] private float _blurStrength = 2f;
        [SerializeField] private int _bladeCount = 6;
        [SerializeField] private float _bladeCurvature = 0.85f;
        [SerializeField] private float _bladeRotation = 15f;

        [Header("Flash")]
        [SerializeField] private float _flashExposure = 0.7f;
        [SerializeField] private float _flashMaxExposure = 2.5f;
        [SerializeField] private float _flashBloom = 2.5f;
        [SerializeField] private float _flashTint = 0.35f;
        [SerializeField] private float _flashMinSeconds = 0.05f;

        private Light _sun;
        private Light _moon;
        private Camera _camera;
        private Volume _volume;
        private VolumeProfile _profile;
        private TextureCurve _purpleCurve;
        private Tonemapping _tonemapping;
        private Bloom _bloom;
        private ColorAdjustments _colorAdjustments;
        private SplitToning _splitToning;
        private ColorCurves _colorCurves;
        private Vignette _vignette;
        private FilmGrain _filmGrain;
        private ChromaticAberration _chromatic;
        private DepthOfField _depthOfField;
        private bool _built;
        private float _night;
        private float _focus;
        private Color _flashColor = Color.white;
        private float _flashIntensity;
        private float _flashDuration = 1f;
        private float _flashElapsed;
        private bool _flashActive;

        public void Build(DemoContext context)
        {
            if (_built)
            {
                return;
            }

            _focus = Mathf.Max(0.5f, _focus > 0f ? _focus : _defaultFocusDistance);
            _camera = context != null && context.CameraRig != null ? context.CameraRig.Camera : null;
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            _sun = CreateDirectional("Sun", _sunColor, _sunIntensity, _sunShadowStrength, _sunDepthBias, _sunNormalBias);
            _moon = CreateDirectional("Moon", _moonColor, 0f, 0f, _moonDepthBias, _moonNormalBias);
            _moon.transform.rotation = Quaternion.Euler(_moonElevation, _moonHeading, 0f);
            BuildVolume();
            PrepareCamera();
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = LightingPalette.Fog;
            _built = true;
            ApplyNight();
        }

        public void SetNight(float t)
        {
            _night = Mathf.Clamp01(t);
            if (_built)
            {
                ApplyNight();
            }
        }

        public void Flash(Color color, float intensity, float seconds)
        {
            if (intensity <= 0f)
            {
                return;
            }

            if (!_flashActive || intensity >= CurrentFlash())
            {
                _flashColor = color;
                _flashIntensity = intensity;
                _flashDuration = Mathf.Max(_flashMinSeconds, seconds);
                _flashElapsed = 0f;
                _flashActive = true;
            }

            if (_built)
            {
                ApplyGrade();
            }
        }

        public void SetFocusDistance(float meters)
        {
            _focus = Mathf.Max(0.5f, meters);
            if (_built)
            {
                ApplyFocus();
            }
        }

        private void Update()
        {
            if (!_built || !_flashActive)
            {
                return;
            }

            _flashElapsed += Time.unscaledDeltaTime;
            if (_flashElapsed >= _flashDuration)
            {
                _flashActive = false;
            }

            ApplyGrade();
        }

        private void OnDestroy()
        {
            if (_purpleCurve != null)
            {
                _purpleCurve.Release();
                _purpleCurve = null;
            }

            if (_profile == null)
            {
                return;
            }

            var components = _profile.components;
            for (var i = 0; i < components.Count; i++)
            {
                if (components[i] != null)
                {
                    Destroy(components[i]);
                }
            }

            Destroy(_profile);
            _profile = null;
        }

        private Light CreateDirectional(string objectName, Color color, float intensity, float shadowStrength, float depthBias, float normalBias)
        {
            var host = new GameObject(objectName);
            host.transform.SetParent(transform, false);
            var directional = host.AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.color = color;
            directional.intensity = intensity;
            directional.shadows = LightShadows.Soft;
            directional.shadowStrength = shadowStrength;
            directional.shadowBias = depthBias;
            directional.shadowNormalBias = normalBias;
            directional.shadowNearPlane = 0.2f;
            var data = directional.GetUniversalAdditionalLightData();
            data.usePipelineSettings = false;
            data.softShadowQuality = SoftShadowQuality.High;
            return directional;
        }

        private void BuildVolume()
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "TechDemo Post";
            _tonemapping = _profile.Add<Tonemapping>(true);
            _tonemapping.mode.value = TonemappingMode.ACES;

            _bloom = _profile.Add<Bloom>(true);
            _bloom.threshold.value = _bloomThreshold;
            _bloom.intensity.value = _bloomIntensity;
            _bloom.scatter.value = _bloomScatter;
            _bloom.highQualityFiltering.value = true;
            _bloom.filter.value = BloomFilterMode.Gaussian;
            _bloom.tint.value = Color.white;

            _colorAdjustments = _profile.Add<ColorAdjustments>(true);
            _colorAdjustments.contrast.value = _contrast;
            _colorAdjustments.saturation.value = _duskSaturation;
            _colorAdjustments.postExposure.value = _exposure;
            _colorAdjustments.colorFilter.value = Color.white;
            _colorAdjustments.hueShift.value = 0f;

            _splitToning = _profile.Add<SplitToning>(true);
            _splitToning.shadows.value = _splitShadows;
            _splitToning.highlights.value = _splitHighlights;
            _splitToning.balance.value = _splitBalance;

            if (_purpleGuard)
            {
                _colorCurves = _profile.Add<ColorCurves>(true);
                _purpleCurve = PurpleGuardCurve();
                _colorCurves.hueVsSat.value = _purpleCurve;
            }

            _vignette = _profile.Add<Vignette>(true);
            _vignette.color.value = Color.black;
            _vignette.center.value = new Vector2(0.5f, 0.5f);
            _vignette.intensity.value = _duskVignette;
            _vignette.smoothness.value = _vignetteSmoothness;
            _vignette.rounded.value = false;

            _filmGrain = _profile.Add<FilmGrain>(true);
            _filmGrain.type.value = _grainType;
            _filmGrain.intensity.value = _grainIntensity;
            _filmGrain.response.value = _grainResponse;

            _chromatic = _profile.Add<ChromaticAberration>(true);
            _chromatic.intensity.value = _chromaticAberration;

            _depthOfField = _profile.Add<DepthOfField>(true);
            _depthOfField.mode.value = DepthOfFieldMode.Bokeh;
            _depthOfField.focalLength.value = _focalLength;
            _depthOfField.bladeCount.value = _bladeCount;
            _depthOfField.bladeCurvature.value = _bladeCurvature;
            _depthOfField.bladeRotation.value = _bladeRotation;

            var host = new GameObject("Post Volume");
            host.transform.SetParent(transform, false);
            _volume = host.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;
            _volume.weight = 1f;
            _volume.sharedProfile = _profile;
        }

        private TextureCurve PurpleGuardCurve()
        {
            var start = Mathf.Clamp01(_purpleGuardStart / DegreesPerTurn);
            var end = Mathf.Clamp01(_purpleGuardEnd / DegreesPerTurn);
            var feather = Mathf.Max(0.001f, _purpleGuardFeather / DegreesPerTurn);
            var keys = new[]
            {
                new Keyframe(Mathf.Max(0f, start - feather), 0.5f, 0f, 0f),
                new Keyframe(start, 0f, 0f, 0f),
                new Keyframe(Mathf.Max(start, end), 0f, 0f, 0f),
                new Keyframe(Mathf.Min(1f, Mathf.Max(start, end) + feather), 0.5f, 0f, 0f)
            };
            return new TextureCurve(keys, 0.5f, true, new Vector2(0f, 1f));
        }

        private void PrepareCamera()
        {
            if (_camera == null)
            {
                return;
            }

            _camera.clearFlags = CameraClearFlags.SolidColor;
            var data = _camera.GetUniversalAdditionalCameraData();
            if (data == null)
            {
                return;
            }

            data.renderPostProcessing = true;
            data.SetRenderer(DemoPaths.Renderer3DIndex);
        }

        private void ApplyNight()
        {
            var sunFade = Ramp(0f, _sunFadeEnd, _night);
            var sunShadow = 1f - Ramp(_sunShadowFadeStart, MainLightSwitch, _night);
            var moonRise = Ramp(_moonRiseStart, 1f, _night);
            var moonShadow = Ramp(MainLightSwitch, _moonShadowFadeEnd, _night);
            var dark = Ramp(0f, 1f, _night);

            var sunIntensity = _sunIntensity * (1f - sunFade);
            _sun.intensity = sunIntensity;
            _sun.enabled = sunIntensity > LightOffThreshold;
            _sun.shadowStrength = _sunShadowStrength * sunShadow;
            _sun.color = Color.Lerp(_sunColor, _sunsetColor, sunFade);
            _sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(_sunElevation, _sunsetElevation, sunFade), _sunHeading, 0f);

            var moonIntensity = _moonIntensity * moonRise;
            _moon.intensity = moonIntensity;
            _moon.enabled = moonIntensity > LightOffThreshold;
            _moon.shadowStrength = _moonShadowStrength * moonShadow;
            _moon.color = _moonColor;
            RenderSettings.sun = _night < MainLightSwitch ? _sun : _moon;

            RenderSettings.ambientSkyColor = Color.Lerp(_duskSky, _nightSky, dark);
            RenderSettings.ambientEquatorColor = Color.Lerp(_duskEquator, _nightEquator, dark);
            RenderSettings.ambientGroundColor = Color.Lerp(_duskGround, _nightGround, dark);

            var fogColor = Color.Lerp(_duskFog, _nightFog, dark);
            RenderSettings.fogColor = fogColor;
            if (_camera != null)
            {
                _camera.backgroundColor = fogColor;
            }

            ApplyFocus();
            ApplyGrade();
        }

        private void ApplyFocus()
        {
            var dark = Ramp(0f, 1f, _night);
            RenderSettings.fogStartDistance = _focus * Mathf.Lerp(_duskFogStart, _nightFogStart, dark);
            RenderSettings.fogEndDistance = _focus * Mathf.Lerp(_duskFogEnd, _nightFogEnd, dark);

            var filmDistance = _focalLength * 0.001f;
            var aperture = _focalLength * filmDistance / (Mathf.Max(0.01f, _blurStrength) * Mathf.Max(0.1f, _focus - filmDistance));
            _depthOfField.focusDistance.value = _focus;
            _depthOfField.focalLength.value = _focalLength;
            _depthOfField.aperture.value = Mathf.Clamp(aperture, 1f, 32f);
        }

        private void ApplyGrade()
        {
            var dark = Ramp(0f, 1f, _night);
            var flash = CurrentFlash();
            var flashShare = Mathf.Clamp01(flash);

            _colorAdjustments.postExposure.value = _exposure + _nightExposure * dark + Mathf.Min(flash * _flashExposure, _flashMaxExposure);
            _colorAdjustments.saturation.value = Mathf.Lerp(_duskSaturation, _nightSaturation, dark);
            _colorAdjustments.contrast.value = _contrast;
            _colorAdjustments.colorFilter.value = Color.Lerp(Color.white, Normalized(_flashColor), flashShare * _flashTint);

            _bloom.intensity.value = _bloomIntensity + flash * _flashBloom;
            _bloom.tint.value = Color.Lerp(Color.white, Normalized(_flashColor), flashShare);

            _vignette.intensity.value = Mathf.Lerp(_duskVignette, _nightVignette, dark);
        }

        private float CurrentFlash()
        {
            if (!_flashActive)
            {
                return 0f;
            }

            var remaining = 1f - Mathf.Clamp01(_flashElapsed / _flashDuration);
            return _flashIntensity * remaining * remaining;
        }

        private static Color Normalized(Color color)
        {
            var peak = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            if (peak <= 0.0001f)
            {
                return Color.white;
            }

            return new Color(color.r / peak, color.g / peak, color.b / peak, 1f);
        }

        private static float Ramp(float from, float to, float t)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
        }

        public void SetDaylight(float t)
        {
        }

        public void LightRegion(int region)
        {
        }
    }
}
