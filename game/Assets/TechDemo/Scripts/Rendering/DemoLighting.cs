using PatrickGamedev.Core;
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
        private const float SettledTintStep = 0.002f;

        [Header("Taken land, one mood per region blended across the walls by the camera focus")]
        [SerializeField] private RegionMood[] _taken = LightingPalette.TakenMoods();

        [Header("Sun, plain daylight over clean land")]
        [SerializeField] private Color _daySunColor = LightingPalette.DaySunColor;
        [SerializeField] private float _daySunIntensity = 1.7f;
        [SerializeField] private float _dayShadowStrength = 0.85f;
        [SerializeField] private float _sunElevation = 28f;
        [SerializeField] private float _sunHeading = 145f;
        [SerializeField] private float _sunDepthBias = 0.6f;
        [SerializeField] private float _sunNormalBias = 0.35f;
        [SerializeField] private float _sunFadeEnd = 0.6f;
        [SerializeField] private float _sunShadowFadeStart = 0.3f;

        [Header("Moon")]
        [SerializeField] private Color _moonColor = LightingPalette.MoonColor;
        [SerializeField] private float _moonIntensity = 2.6f;
        [SerializeField] private float _moonElevation = 42f;
        [SerializeField] private float _moonHeading = 22f;
        [SerializeField] private float _moonShadowStrength = 0.7f;
        [SerializeField] private float _moonDepthBias = 0.6f;
        [SerializeField] private float _moonNormalBias = 0.35f;
        [SerializeField] private float _moonRiseStart = 0.4f;
        [SerializeField] private float _moonShadowFadeEnd = 0.7f;

        [Header("Card fill, lights only renderers on the card rendering layer")]
        [SerializeField] private bool _cardFill = true;
        [SerializeField] private Color _dayFillColor = LightingPalette.DayFillColor;
        [SerializeField] private Color _nightFillColor = LightingPalette.NightFillColor;
        [SerializeField] private float _dayFillIntensity = 0.28f;
        [SerializeField] private float _nightFillIntensity = 1.4f;
        [SerializeField] private float _fillElevation = 30f;
        [SerializeField] private float _fillHeading = 14f;

        [Header("Looks, fog distances are multiples of the focus distance")]
        [SerializeField] private LightLook _day = LightingPalette.Day;
        [SerializeField] private LightLook _nightTaken = LightingPalette.NightTaken;
        [SerializeField] private LightLook _nightClean = LightingPalette.Night;
        [SerializeField] private float _globalShare = 0.5f;
        [SerializeField] private float _localFloor = 0.5f;
        [SerializeField] private float _localBorder = 10f;

        [Header("Daylight and regions")]
        [SerializeField] private float _daylightSeconds = 3f;
        [SerializeField] private float _revealSeconds = 3f;
        [SerializeField] private float _revealFeather = 0.3f;
        [SerializeField] private float _revealLead = 3f;
        [SerializeField] private float _punchExposure = 0.1f;
        [SerializeField] private float _punchRise = 1.3f;
        [SerializeField] private float _punchFall = 3.2f;
        [SerializeField] private float _debugRevealDelay = 6f;

        [Header("Cookie, the sun reaches only clean land, taken land keeps the weak overcast")]
        [SerializeField] private int _cookieResolution = 256;
        [SerializeField] private float _cookieMargin = 18f;
        [SerializeField] private float _sunTaken = 0.3f;
        [SerializeField] private float _moonTaken = 0.8f;
        [SerializeField] private float _takenVariation = 0.22f;
        [SerializeField] private float _cookieEdge = 4.5f;
        [SerializeField] private float _cookieRagged = 3f;
        [SerializeField] private float _cloudScale = 11f;
        [SerializeField] private float _gapScale = 6f;
        [SerializeField] private float _gapReach = 10f;
        [SerializeField] private float _revealJitter = 0.05f;
        [SerializeField] private float _cookieRate = 15f;
        [SerializeField] private float _tintStep = 0.012f;
        [SerializeField] private int _seed = 4127;

        [Header("Grade")]
        [SerializeField] private float _exposure = 1f;
        [SerializeField] private Color _splitShadows = LightingPalette.SplitShadows;
        [SerializeField] private Color _splitHighlights = LightingPalette.SplitHighlights;
        [SerializeField] private float _splitBalance = 0f;

        [Header("Highlights keep their color through the grey grade")]
        [SerializeField] private float _highlightStart = 0.18f;
        [SerializeField] private float _highlightFull = 0.62f;
        [SerializeField] private float _highlightSaturation = 1.28f;

        [Header("Purple guard, hue degrees desaturated after tonemapping")]
        [SerializeField] private bool _purpleGuard = true;
        [SerializeField] private float _purpleGuardStart = 252f;
        [SerializeField] private float _purpleGuardEnd = 333f;
        [SerializeField] private float _purpleGuardFeather = 12f;

        [Header("Bloom, warm and clamped so gold stays gold")]
        [SerializeField] private float _bloomThreshold = 1f;
        [SerializeField] private float _bloomIntensity = 0.7f;
        [SerializeField] private float _bloomScatter = 0.62f;
        [SerializeField] private float _bloomClamp = 5f;
        [SerializeField] private Color _bloomTint = LightingPalette.BloomTint;

        [Header("Lens")]
        [SerializeField] private float _vignetteSmoothness = 0.45f;
        [SerializeField] private FilmGrainLookup _grainType = FilmGrainLookup.Thin1;
        [SerializeField] private float _grainIntensity = 0.16f;
        [SerializeField] private float _grainResponse = 0.8f;
        [SerializeField] private float _chromaticAberration = 0f;

        [Header("Depth of field")]
        [SerializeField] private float _defaultFocusDistance = LightingPalette.DefaultFocusDistance;
        [SerializeField] private float _focalLength = 300f;
        [SerializeField] private float _blurStrength = 0.6f;
        [SerializeField] private float _filmBlurStrength = 2f;
        [SerializeField] private float _calmApertureScale = 3.5f;
        [SerializeField] private int _bladeCount = 6;
        [SerializeField] private float _bladeCurvature = 0.85f;
        [SerializeField] private float _bladeRotation = 15f;

        [Header("Flash, soft caps keep the frame from clipping")]
        [SerializeField] private float _flashExposure = 0.25f;
        [SerializeField] private float _flashExposureRate = 0.8f;
        [SerializeField] private float _flashBloom = 0.35f;
        [SerializeField] private float _flashBloomRate = 0.7f;
        [SerializeField] private float _flashTint = 0.35f;
        [SerializeField] private float _flashMinSeconds = 0.05f;
        [SerializeField] private float _maxExposureBoost = 0.5f;
        [SerializeField] private float _reflectionIntensity = 0.3f;

        private readonly float[] _regionProgress = new float[WorldLayout.RegionCount];
        private readonly bool[] _regionLit = new bool[WorldLayout.RegionCount];
        private DemoContext _context;
        private Light _sun;
        private Light _moon;
        private Light _fill;
        private LightCookie _sunCookie;
        private LightCookie _moonCookie;
        private LightShafts _shafts;
        private Camera _camera;
        private Volume _volume;
        private VolumeProfile _profile;
        private TextureCurve _purpleCurve;
        private TextureCurve _highlightCurve;
        private Tonemapping _tonemapping;
        private Bloom _bloom;
        private ColorAdjustments _colorAdjustments;
        private WhiteBalance _whiteBalance;
        private SplitToning _splitToning;
        private ColorCurves _colorCurves;
        private Vignette _vignette;
        private FilmGrain _filmGrain;
        private ChromaticAberration _chromatic;
        private DepthOfField _depthOfField;
        private LightLook _look;
        private RegionMood _mood;
        private Color _highlights = LightingPalette.SplitHighlights;
        private bool _built;
        private bool _fillAllowed;
        private bool _depthOfFieldOn = true;
        private bool _filmLens;
        private float _night;
        private float _lensCalm;
        private float _focus;
        private float _clock;
        private float _daylight;
        private float _daylightFrom;
        private float _daylightTo;
        private float _daylightStart;
        private float _punchStart = -100f;
        private bool _sunRevealDirty;
        private bool _moonRevealDirty;
        private bool _sunPaintDirty;
        private Color _sunTint = Color.white;
        private Color _paintedSunTint = new Color(-1f, -1f, -1f, 1f);
        private Color _moonTint = Color.white;
        private float _lastCookieWrite = -100f;
        private int _pendingReveal = -1;
        private Color _flashColor = Color.white;
        private float _flashIntensity;
        private float _flashDuration = 1f;
        private float _flashElapsed;
        private bool _flashActive;

        public float Daylight => _daylight;

        public float Night => _night;

        public LightLook Look => _look;

        public RegionMood Mood => _mood;

        public bool DepthOfField => _depthOfField != null && _depthOfField.active;

        public void Build(DemoContext context)
        {
            if (_built)
            {
                return;
            }

            _context = context;
            _focus = Mathf.Max(0.5f, _focus > 0f ? _focus : _defaultFocusDistance);
            _camera = context != null && context.CameraRig != null ? context.CameraRig.Camera : null;
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            for (var r = 0; r < _regionProgress.Length; r++)
            {
                _regionProgress[r] = -_revealFeather;
            }

            if (_taken == null || _taken.Length == 0)
            {
                _taken = LightingPalette.TakenMoods();
            }

            _mood = _taken[0];
            _depthOfFieldOn = !FilmFlags.Current.NoDepthOfField;
            _filmLens = FilmFlags.Current.Still;
            var sunRotation = Quaternion.Euler(_sunElevation, _sunHeading, 0f);
            var moonRotation = Quaternion.Euler(_moonElevation, _moonHeading, 0f);
            _sun = CreateDirectional("Sun", sunRotation, _mood.Sun, _mood.SunIntensity, _mood.ShadowStrength, _sunDepthBias, _sunNormalBias);
            _moon = CreateDirectional("Moon", moonRotation, _moonColor, 0f, 0f, _moonDepthBias, _moonNormalBias);
            _sunCookie = new LightCookie("Sun Cookie", sunRotation, true, _cookieResolution, _cookieMargin, _takenVariation, _cookieEdge, _cookieRagged, _cloudScale, _gapScale, _gapReach, _revealJitter, _seed);
            AttachCookie(_sun, _sunCookie);
            _moonCookie = new LightCookie("Moon Cookie", moonRotation, false, _cookieResolution, _cookieMargin, _takenVariation, _cookieEdge, _cookieRagged, _cloudScale, _gapScale, _gapReach, _revealJitter, _seed + 17);
            AttachCookie(_moon, _moonCookie);
            _moonTint = new Color(_moonTaken, _moonTaken, _moonTaken, 1f);
            BuildFill();
            BuildShafts(sunRotation * Vector3.forward);
            BuildVolume();
            PrepareCamera();
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = _reflectionIntensity;
            RenderSettings.fog = true;
            RenderSettings.fogMode = LightingPalette.Fog;
            _built = true;
            ReadDebugFlags();
            _sunRevealDirty = true;
            _moonRevealDirty = true;
            ApplyAll();
            WriteCookies(true, false);
        }

        public void SetNight(float t)
        {
            _night = Mathf.Clamp01(t);
            if (_built)
            {
                ApplyAll();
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

        public static float CalmAperture(float aperture, float calm, float scale)
        {
            return Mathf.Clamp(aperture * Mathf.Lerp(1f, Mathf.Max(1f, scale), Mathf.Clamp01(calm)), 1f, 32f);
        }

        public void SetLensCalm(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Abs(amount - _lensCalm) < 0.005f)
            {
                return;
            }
            _lensCalm = amount;
            if (_built)
            {
                ApplyFocus();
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

        public void SetDaylight(float t)
        {
            var target = Mathf.Clamp01(t);
            if (Mathf.Approximately(target, _daylightTo))
            {
                return;
            }

            _daylightFrom = _daylight;
            _daylightTo = target;
            _daylightStart = Time.unscaledTime;
        }

        public void LightRegion(int region)
        {
            if (region < 0 || region >= _regionLit.Length || _regionLit[region])
            {
                return;
            }

            _regionLit[region] = true;
            _regionProgress[region] = -_revealFeather;
            _punchStart = _clock;
            _sunRevealDirty = true;
            _moonRevealDirty = true;
            if (_shafts != null)
            {
                _shafts.Show(region, false, _clock);
            }
        }

        public void Settle()
        {
            if (!_built)
            {
                return;
            }

            _daylight = _daylightTo;
            _daylightFrom = _daylightTo;
            _punchStart = -100f;
            for (var r = 0; r < _regionLit.Length; r++)
            {
                if (_regionLit[r])
                {
                    _regionProgress[r] = 1f + _revealFeather;
                    if (_shafts != null)
                    {
                        _shafts.Show(r, true, _clock);
                    }
                }
            }

            _sunRevealDirty = true;
            _moonRevealDirty = true;
            ApplyAll();
            WriteCookies(true, false);
            TickShafts();
        }

        private void Update()
        {
            if (!_built)
            {
                return;
            }

            var deltaTime = Time.deltaTime;
            _clock += deltaTime;
            if (_pendingReveal >= 0 && _clock >= _debugRevealDelay)
            {
                var region = _pendingReveal;
                _pendingReveal = -1;
                LightRegion(region);
                SetDaylight(LitCount() / (float)WorldLayout.RegionCount);
            }

            var revealing = AdvanceReveals(deltaTime);
            var easing = AdvanceDaylight();
            if (_flashActive)
            {
                _flashElapsed += Time.unscaledDeltaTime;
                if (_flashElapsed >= _flashDuration)
                {
                    _flashActive = false;
                }
            }

            ApplyAll();
            WriteCookies(false, revealing || easing);
        }

        private void LateUpdate()
        {
            if (_built)
            {
                TickShafts();
            }
        }

        private void OnDestroy()
        {
            if (_sunCookie != null)
            {
                _sunCookie.Release();
                _sunCookie = null;
            }

            if (_moonCookie != null)
            {
                _moonCookie.Release();
                _moonCookie = null;
            }

            if (_purpleCurve != null)
            {
                _purpleCurve.Release();
                _purpleCurve = null;
            }

            if (_highlightCurve != null)
            {
                _highlightCurve.Release();
                _highlightCurve = null;
            }

            if (_profile == null)
            {
                return;
            }

            var components = _profile.components;
            for (var i = 0; i < components.Count; i++)
            {
                Release(components[i]);
            }

            Release(_profile);
            _profile = null;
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

        private bool AdvanceReveals(float deltaTime)
        {
            var revealing = false;
            var end = 1f + _revealFeather;
            var step = deltaTime * (1f + 2f * _revealFeather) / Mathf.Max(0.05f, _revealSeconds);
            for (var r = 0; r < _regionProgress.Length; r++)
            {
                if (!_regionLit[r] || _regionProgress[r] >= end)
                {
                    continue;
                }

                _regionProgress[r] = Mathf.Min(end, _regionProgress[r] + step);
                _sunRevealDirty = true;
                _moonRevealDirty = true;
                revealing |= _regionProgress[r] < end;
            }

            return revealing;
        }

        private bool AdvanceDaylight()
        {
            if (Mathf.Approximately(_daylight, _daylightTo))
            {
                _daylight = _daylightTo;
                return false;
            }

            var t = Mathf.Clamp01((Time.unscaledTime - _daylightStart) / Mathf.Max(0.05f, _daylightSeconds));
            _daylight = Mathf.Lerp(_daylightFrom, _daylightTo, t * t * (3f - 2f * t));
            return true;
        }

        private void WriteCookies(bool force, bool animating)
        {
            var step = animating ? _tintStep : SettledTintStep;
            var tintMoved = Moved(_sunTint, _paintedSunTint, step);
            var sunDue = _sunRevealDirty || _sunPaintDirty || tintMoved;
            var moonDue = _moonRevealDirty;
            if (!force)
            {
                sunDue &= _sun.enabled;
                moonDue &= _moon.enabled;
                if (!sunDue && !moonDue)
                {
                    return;
                }

                if (Time.unscaledTime - _lastCookieWrite < 1f / Mathf.Max(1f, _cookieRate))
                {
                    return;
                }
            }

            _lastCookieWrite = Time.unscaledTime;
            if (sunDue || force)
            {
                if (_sunRevealDirty || force)
                {
                    _sunCookie.Reveal(_regionProgress, _revealFeather);
                    _sunRevealDirty = false;
                }

                _sunCookie.Paint(_sunTint);
                _paintedSunTint = _sunTint;
                _sunPaintDirty = false;
            }

            if (moonDue || force)
            {
                _moonCookie.Reveal(_regionProgress, _revealFeather);
                _moonCookie.Paint(_moonTint);
                _moonRevealDirty = false;
            }
        }

        private static bool Moved(Color a, Color b, float step)
        {
            return Mathf.Abs(a.r - b.r) > step || Mathf.Abs(a.g - b.g) > step || Mathf.Abs(a.b - b.b) > step;
        }

        private void ReadDebugFlags()
        {
            var lit = Mathf.Clamp(CommandLine.Int("-litregions", 0), 0, WorldLayout.RegionCount);
            for (var r = 0; r < lit; r++)
            {
                _regionLit[r] = true;
                _regionProgress[r] = 1f + _revealFeather;
                if (_shafts != null)
                {
                    _shafts.Show(r, true, _clock);
                }
            }

            var daylight = CommandLine.Float("-daylight", lit / (float)WorldLayout.RegionCount);
            _daylight = Mathf.Clamp01(daylight);
            _daylightFrom = _daylight;
            _daylightTo = _daylight;
            var reveal = CommandLine.Int("-revealregion", -1);
            if (reveal >= 0 && reveal < WorldLayout.RegionCount)
            {
                _pendingReveal = reveal;
                _debugRevealDelay = CommandLine.Float("-revealat", _debugRevealDelay);
            }
        }

        private int LitCount()
        {
            var count = 0;
            for (var r = 0; r < _regionLit.Length; r++)
            {
                if (_regionLit[r])
                {
                    count++;
                }
            }

            return count;
        }

        private Light CreateDirectional(string objectName, Quaternion rotation, Color color, float intensity, float shadowStrength, float depthBias, float normalBias)
        {
            var host = new GameObject(objectName);
            host.transform.SetParent(transform, false);
            host.transform.SetPositionAndRotation(Vector3.zero, rotation);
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

        private static void AttachCookie(Light light, LightCookie cookie)
        {
            light.cookie = cookie.Texture;
            var data = light.GetUniversalAdditionalLightData();
            data.lightCookieSize = cookie.Size;
            data.lightCookieOffset = cookie.Offset;
        }

        private void BuildFill()
        {
            var asset = UniversalRenderPipeline.asset;
            var layerBit = 1u << LightingPalette.CardRenderingLayer;
            _fillAllowed = _cardFill
                && asset != null
                && asset.useRenderingLayers
                && (RenderingLayerMask.GetDefinedRenderingLayersCombinedMaskValue() & layerBit) != 0u;
            if (!_fillAllowed)
            {
                return;
            }

            var host = new GameObject("Card Fill");
            host.transform.SetParent(transform, false);
            host.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(_fillElevation, _fillHeading, 0f));
            _fill = host.AddComponent<Light>();
            _fill.type = LightType.Directional;
            _fill.shadows = LightShadows.None;
            _fill.color = _mood.Fill;
            _fill.intensity = _mood.FillIntensity;
            var data = _fill.GetUniversalAdditionalLightData();
            data.renderingLayers = layerBit;
        }

        private void BuildShafts(Vector3 sunForward)
        {
            var template = Resources.Load<Material>(LightingPalette.ShaftMaterial);
            if (template == null)
            {
                return;
            }

            var host = new GameObject("Light Shafts");
            host.transform.SetParent(transform, false);
            _shafts = host.AddComponent<LightShafts>();
            _shafts.Build(template, sunForward, _seed + 3);
        }

        private void TickShafts()
        {
            if (_shafts == null || _camera == null)
            {
                return;
            }

            _shafts.Tick(_clock, _camera.transform.position, FocusPoint());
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
            _bloom.clamp.value = _bloomClamp;
            _bloom.highQualityFiltering.value = true;
            _bloom.filter.value = BloomFilterMode.Gaussian;
            _bloom.tint.value = _bloomTint;

            _colorAdjustments = _profile.Add<ColorAdjustments>(true);
            _colorAdjustments.contrast.value = _mood.Look.Contrast;
            _colorAdjustments.saturation.value = _mood.Look.Saturation;
            _colorAdjustments.postExposure.value = _exposure;
            _colorAdjustments.colorFilter.value = Color.white;
            _colorAdjustments.hueShift.value = 0f;

            _whiteBalance = _profile.Add<WhiteBalance>(true);
            _whiteBalance.temperature.value = 0f;
            _whiteBalance.tint.value = 0f;

            _splitToning = _profile.Add<SplitToning>(true);
            _splitToning.shadows.value = _splitShadows;
            _splitToning.highlights.value = _splitHighlights;
            _splitToning.balance.value = _splitBalance;

            _colorCurves = _profile.Add<ColorCurves>(true);
            _highlightCurve = HighlightCurve();
            _colorCurves.lumVsSat.value = _highlightCurve;
            if (_purpleGuard)
            {
                _purpleCurve = PurpleGuardCurve();
                _colorCurves.hueVsSat.value = _purpleCurve;
            }

            _vignette = _profile.Add<Vignette>(true);
            _vignette.color.value = Color.black;
            _vignette.center.value = new Vector2(0.5f, 0.5f);
            _vignette.intensity.value = _mood.Look.Vignette;
            _vignette.smoothness.value = _vignetteSmoothness;
            _vignette.rounded.value = false;

            _filmGrain = _profile.Add<FilmGrain>(true);
            _filmGrain.type.value = _grainType;
            _filmGrain.intensity.value = _grainIntensity;
            _filmGrain.response.value = _grainResponse;

            _chromatic = _profile.Add<ChromaticAberration>(true);
            _chromatic.intensity.value = _chromaticAberration;

            _depthOfField = _profile.Add<DepthOfField>(true);
            _depthOfField.active = _depthOfFieldOn;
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

        private TextureCurve HighlightCurve()
        {
            var start = Mathf.Clamp(_highlightStart, 0.01f, 0.9f);
            var full = Mathf.Clamp(_highlightFull, start + 0.05f, 0.99f);
            var top = Mathf.Clamp01(0.5f * Mathf.Max(1f, _highlightSaturation));
            var keys = new[]
            {
                new Keyframe(0f, 0.5f, 0f, 0f),
                new Keyframe(start, 0.5f, 0f, 0f),
                new Keyframe(full, top, 0f, 0f),
                new Keyframe(1f, top, 0f, 0f)
            };
            return new TextureCurve(keys, 0.5f, false, new Vector2(0f, 1f));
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

        private void ApplyAll()
        {
            var z = FocusZ();
            var local = LocalLight(z);
            _mood = RegionTone.Blend(_taken, z, _localBorder);
            var day = RegionTone.DayAmount(_daylight, _globalShare, _mood.Reach, _localFloor, local);
            var dark = Ramp(0f, 1f, _night);
            _look = RegionTone.Look(_mood, _day, _nightTaken, _nightClean, day, dark);
            ApplyLights(day, dark, local);
            if (_shafts != null)
            {
                _shafts.SetSky(_night, _daylight);
            }

            RenderSettings.ambientSkyColor = _look.Sky;
            RenderSettings.ambientEquatorColor = _look.Equator;
            RenderSettings.ambientGroundColor = _look.Ground;
            RenderSettings.fogColor = _look.Fog;
            if (_camera != null)
            {
                _camera.backgroundColor = _look.Fog;
            }

            _highlights = Color.Lerp(Color.Lerp(_mood.Highlights, _splitHighlights, day), _splitHighlights, dark);
            ApplyFocus();
            ApplyGrade();
        }

        private float FocusZ()
        {
            return FocusPoint().z;
        }

        private Vector3 FocusPoint()
        {
            if (_context != null && _context.CameraRig != null)
            {
                return _context.CameraRig.FocusPoint;
            }

            if (_camera != null)
            {
                var view = _camera.transform;
                return view.position + view.forward * _focus;
            }

            return WorldLayout.Camp;
        }

        private float LocalLight(float z)
        {
            var lit = RegionLight(0);
            for (var wall = 0; wall < WorldLayout.WallCount; wall++)
            {
                lit = Mathf.Lerp(lit, RegionLight(wall + 1), RegionTone.Border(z, wall, _localBorder));
            }

            return lit;
        }

        private float RegionLight(int region)
        {
            if (!_regionLit[region])
            {
                return 0f;
            }

            return RegionTone.RevealLight(_regionProgress[region] + _revealFeather, _revealLead);
        }

        private void ApplyLights(float day, float dark, float local)
        {
            var global = RegionTone.SunReach(_daylight, _mood.Reach, local);
            var sunFade = Ramp(0f, _sunFadeEnd, _night);
            var sunShadow = 1f - Ramp(_sunShadowFadeStart, MainLightSwitch, _night);
            var moonRise = Ramp(_moonRiseStart, 1f, _night);
            var moonShadow = Ramp(MainLightSwitch, _moonShadowFadeEnd, _night);

            var takenSun = _mood.Sun;
            var takenStrength = _mood.SunIntensity;
            var sunColor = Color.Lerp(takenSun, _daySunColor, global);
            var sunStrength = Mathf.Lerp(takenStrength, _daySunIntensity, global);
            var overcast = Mathf.Lerp(takenStrength, _sunTaken * _daySunIntensity, global);
            _sunTint = new Color(
                Share(takenSun.r * overcast, sunColor.r * sunStrength),
                Share(takenSun.g * overcast, sunColor.g * sunStrength),
                Share(takenSun.b * overcast, sunColor.b * sunStrength),
                1f);

            var sunIntensity = sunStrength * (1f - sunFade);
            _sun.intensity = sunIntensity;
            _sun.enabled = sunIntensity > LightOffThreshold;
            _sun.shadowStrength = Mathf.Lerp(_mood.ShadowStrength, _dayShadowStrength, global) * sunShadow;
            _sun.color = sunColor;

            var moonIntensity = _moonIntensity * moonRise;
            _moon.intensity = moonIntensity;
            _moon.enabled = moonIntensity > LightOffThreshold;
            _moon.shadowStrength = _moonShadowStrength * moonShadow;
            _moon.color = _moonColor;
            RenderSettings.sun = _night < MainLightSwitch ? _sun : _moon;

            if (_fill != null)
            {
                _fill.color = Color.Lerp(Color.Lerp(_mood.Fill, _dayFillColor, day), _nightFillColor, dark);
                _fill.intensity = Mathf.Lerp(Mathf.Lerp(_mood.FillIntensity, _dayFillIntensity, day), _nightFillIntensity, dark);
            }
        }

        private static float Share(float part, float whole)
        {
            return whole > 0.0001f ? Mathf.Clamp01(part / whole) : 1f;
        }

        public static float Aperture(float focalLength, float blurStrength, float focus)
        {
            var filmDistance = focalLength * 0.001f;
            return focalLength * filmDistance / (Mathf.Max(0.01f, blurStrength) * Mathf.Max(0.1f, focus - filmDistance));
        }

        private void ApplyFocus()
        {
            var fogStart = Mathf.Max(LightingPalette.MinFogStart, _look.FogStart);
            RenderSettings.fogStartDistance = _focus * fogStart;
            RenderSettings.fogEndDistance = _focus * Mathf.Max(fogStart + 0.05f, _look.FogEnd);

            var aperture = Aperture(_focalLength, _filmLens ? _filmBlurStrength : _blurStrength, _focus);
            _depthOfField.focusDistance.value = _focus;
            _depthOfField.focalLength.value = _focalLength;
            _depthOfField.aperture.value = CalmAperture(aperture, _lensCalm, _calmApertureScale);
        }

        private void ApplyGrade()
        {
            var flash = CurrentFlash();
            var flashShare = Mathf.Clamp01(flash);
            var flashExposure = _flashExposure * (1f - Mathf.Exp(-flash * _flashExposureRate));
            var flashBloom = _flashBloom * (1f - Mathf.Exp(-flash * _flashBloomRate));
            var boost = Mathf.Min(_maxExposureBoost, flashExposure + Punch());
            var tint = Normalized(_flashColor);

            _colorAdjustments.postExposure.value = _exposure + _look.Exposure + boost;
            _colorAdjustments.saturation.value = _look.Saturation;
            _colorAdjustments.contrast.value = _look.Contrast;
            _colorAdjustments.colorFilter.value = Color.Lerp(_look.Filter, tint, flashShare * _flashTint);
            _whiteBalance.temperature.value = _look.Temperature;
            _splitToning.highlights.value = _highlights;

            _bloom.intensity.value = _bloomIntensity + flashBloom;
            _bloom.tint.value = Color.Lerp(_bloomTint, tint, flashShare * 0.6f);

            _vignette.intensity.value = _look.Vignette;
        }

        private float Punch()
        {
            var age = _clock - _punchStart;
            if (age <= 0f || age >= _punchRise + _punchFall)
            {
                return 0f;
            }

            if (age < _punchRise)
            {
                return _punchExposure * Mathf.SmoothStep(0f, 1f, age / Mathf.Max(0.01f, _punchRise));
            }

            return _punchExposure * (1f - Mathf.SmoothStep(0f, 1f, (age - _punchRise) / Mathf.Max(0.01f, _punchFall)));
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
    }
}
