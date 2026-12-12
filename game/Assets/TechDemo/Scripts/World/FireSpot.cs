using UnityEngine;

namespace TechDemo
{
    public sealed class FireSpot
    {
        private static readonly Color _dayLight = new Color(1f, 0.6f, 0.3f);
        private static readonly Color _nightLight = new Color(1f, 0.4f, 0.15f);
        private static readonly Color _dayFlame = new Color(1f, 0.74f, 0.4f);
        private static readonly Color _nightFlame = new Color(1f, 0.5f, 0.2f);

        private readonly Light _light;
        private readonly Transform _lightTransform;
        private readonly Vector3 _lightHome;
        private readonly ParticleSystem _flames;
        private readonly Renderer _glow;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Color _glowColor;
        private readonly float _intensity;
        private readonly float _jitter;
        private readonly float _seed;
        private readonly float _nightBoost;
        private float _lastNight = -1f;

        private FireSpot(Transform root, Light light, ParticleSystem flames, Renderer glow, Color glowColor, float intensity, float jitter, float seed, float nightBoost)
        {
            Root = root;
            _light = light;
            _lightTransform = light.transform;
            _lightHome = _lightTransform.localPosition;
            _flames = flames;
            _glow = glow;
            _glowColor = glowColor;
            _intensity = intensity;
            _jitter = jitter;
            _seed = seed;
            _nightBoost = nightBoost;
        }

        public Transform Root { get; }

        public float Level { get; set; } = 1f;

        public static FireSpot Create(ArenaKit kit, Transform parent, Vector3 position, float scale, float intensity, float range, bool shadows, float lightHeight)
        {
            var host = kit.Group("Fire", parent);
            host.position = position;
            var light = kit.PointLight("Fire Light", host, position + Vector3.up * lightHeight, _dayLight, intensity, range, shadows);
            var materials = kit.Materials;
            var flames = ParticleKit.Flames(host, position, scale, materials.FxFire);
            ParticleKit.Embers(host, position + Vector3.up * (0.2f * scale), scale, 6f * scale, 0.3f * scale, 1f + 0.4f * scale, materials.FxEmber);
            ParticleKit.Smoke(host, position + Vector3.up * (0.9f * scale), scale, 2.2f + scale, new Color(0.14f, 0.12f, 0.11f, 0.42f), materials.FxSmoke);
            var glowColor = new Color(2.2f, 0.85f, 0.25f, 1f);
            var glow = kit.Glow(host, position + Vector3.up * 0.04f, Quaternion.Euler(90f, 0f, 0f), 1.15f * scale, glowColor);
            kit.Glow(host, position + Vector3.up * (0.35f * scale), kit.CardFacing, 1.3f * scale, new Color(1.1f, 0.45f, 0.12f, 1f));
            var seed = kit.Range(0f, 100f);
            return new FireSpot(host, light, flames, glow, glowColor, intensity, shadows ? 0.05f * scale : 0.12f * scale, seed, shadows ? 1.55f : 1.35f);
        }

        public void Tick(float time, float night)
        {
            var slow = Mathf.PerlinNoise(time * 5.7f, _seed);
            var fast = Mathf.PerlinNoise(time * 15.3f, _seed + 11.3f);
            var flicker = 0.7f + 0.4f * slow + 0.18f * fast;
            _light.intensity = _intensity * Level * Mathf.Lerp(1f, _nightBoost, night) * flicker;
            if (Mathf.Abs(night - _lastNight) > 0.01f)
            {
                _lastNight = night;
                _light.color = Color.Lerp(_dayLight, _nightLight, night);
                if (_flames != null)
                {
                    var main = _flames.main;
                    main.startColor = Color.Lerp(_dayFlame, _nightFlame, night);
                }
            }
            if (_jitter > 0f)
            {
                var side = Mathf.PerlinNoise(_seed + 3.1f, time * 4.3f) - 0.5f;
                _lightTransform.localPosition = _lightHome + new Vector3((slow - 0.5f) * _jitter, (fast - 0.5f) * _jitter, side * _jitter);
            }
            if (_glow != null)
            {
                var color = _glowColor * (Level * (0.7f + 0.3f * flicker) * Mathf.Lerp(1f, 1.25f, night));
                _block.SetColor(ArenaMaterials.BaseColorId, color);
                _block.SetColor(ArenaMaterials.ColorId, color);
                _glow.SetPropertyBlock(_block);
            }
        }
    }
}
