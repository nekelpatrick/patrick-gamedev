using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class FxCleanseWave
    {
        private const int Slots = WorldLayout.RegionCount;
        private const int LightCount = 3;
        private const float TailSeconds = 0.6f;
        private const float FireDensity = 3f;
        private const float FireIntensity = 0.55f;
        private const float EmberShare = 0.55f;
        private const float SmokeShare = 0.13f;
        private const float FlakeShare = 0.62f;
        private const float AshShare = 0.3f;
        private const float FireScreenCap = 0.04f;
        private const float EmberScreenCap = 0.025f;
        private const float FlakeScreenCap = 0.035f;
        private const float NearRange = 22f;
        private const float FarRange = 42f;
        private const float FarKeep = 0.3f;
        private const int MaxAttempts = 150;
        private const float MaxRide = 12f;
        private const float RustFloor = 0.35f;
        private const float CampBurn = 0.1f;
        private const float LightIntensity = 1.3f;
        private const float LightRange = 7f;
        private const float LightSpacing = 6.5f;
        private const float LightHeight = 1.3f;
        private const float Tau = Mathf.PI * 2f;

        private readonly ParticleSystem _fire;
        private readonly ParticleSystem _embers;
        private readonly ParticleSystem _smoke;
        private readonly ParticleSystem _flakes;
        private readonly ParticleSystem _ash;
        private readonly Light[] _lights = new Light[LightCount];
        private readonly Vector3[] _origin = new Vector3[Slots];
        private readonly float[] _maxRadius = new float[Slots];
        private readonly float[] _seconds = new float[Slots];
        private readonly float[] _elapsed = new float[Slots];
        private readonly float[] _budget = new float[Slots];
        private readonly bool[] _active = new bool[Slots];
        private readonly bool[] _done = new bool[Slots];
        private readonly Color32[] _flakeColors;
        private readonly Color32 _fireColor;
        private readonly Color32 _emberColor;
        private readonly Color32 _smokeColor;
        private readonly Color32 _ashColor;
        private readonly SeededRandom _random;
        private int _latest = -1;
        private float _lightLevel;
        private float _time;

        public FxCleanseWave(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            _random = random;
            var root = FxParticles.Root(parent, "Cleanse Wave");

            _fire = FxParticles.Layer(root, "Fire", m.Get(FxMaterialKind.Fire, FireIntensity), 900, 5f);
            FxParticles.Loop(_fire, 0f);
            FxParticles.Grow(_fire, 0.8f, 1.1f);
            FxParticles.Noise(_fire, 0.5f, 1.2f);
            FxParticles.Stretch(_fire, 0.06f, 1.5f);
            FxParticles.Colors(_fire, FxParticles.Fire(FxPalette.CleanseFire, FxPalette.CleanseFireCool, FxPalette.EmberDeep, 0.06f));
            FxParticles.Sort(_fire, -10f);
            FxParticles.Cap(_fire, FireScreenCap);

            _embers = FxParticles.Layer(root, "Embers", m.Get(FxMaterialKind.Ember, 1.8f), 900, 5f);
            FxParticles.Loop(_embers, 0f);
            FxParticles.Gravity(_embers, 0.04f);
            FxParticles.Noise(_embers, 0.6f, 0.9f);
            FxParticles.Colors(_embers, FxParticles.Cool(Color.white, FxPalette.GoldPale, FxPalette.Gold, 0.55f));
            FxParticles.Sort(_embers, -20f);
            FxParticles.Cap(_embers, EmberScreenCap);

            _smoke = FxParticles.Layer(root, "Smoke", m.Get(FxMaterialKind.Smoke), 320, 5f);
            FxParticles.Loop(_smoke, 0f);
            FxParticles.Grow(_smoke, 0.8f, 2.2f);
            FxParticles.Spin(_smoke, 0.4f);
            FxParticles.Noise(_smoke, 0.3f, 0.5f);
            FxParticles.Colors(_smoke, FxParticles.Fade(Color.white, 0.12f, 0.45f));
            FxParticles.Sort(_smoke, 30f);

            _flakes = FxParticles.Layer(root, "Flakes", m.Get(FxMaterialKind.Flake), 700, 5f);
            FxParticles.Loop(_flakes, 0f);
            FxParticles.Gravity(_flakes, 1.4f);
            FxParticles.Spin(_flakes, 7f);
            FxParticles.Collide(_flakes, ground, 0.2f, 0.6f, 0f);
            FxParticles.Colors(_flakes, FxParticles.Fade(Color.white, 0f, 0.75f));
            FxParticles.Cap(_flakes, FlakeScreenCap);

            _ash = FxParticles.Layer(root, "Ash", m.Get(FxMaterialKind.Dust), 500, 5f);
            FxParticles.Loop(_ash, 0f);
            FxParticles.Noise(_ash, 0.5f, 1f);
            FxParticles.Gravity(_ash, -0.04f);
            FxParticles.Grow(_ash, 0.6f, 1.5f);
            FxParticles.Colors(_ash, FxParticles.Fade(Color.white, 0.1f, 0.5f));
            FxParticles.Sort(_ash, 25f);

            for (var i = 0; i < LightCount; i++)
            {
                var host = new GameObject("Cleanse Light");
                host.transform.SetParent(root, false);
                var light = host.AddComponent<Light>();
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
                light.color = FxPalette.LightEmber;
                light.range = LightRange;
                light.intensity = 0f;
                light.enabled = false;
                _lights[i] = light;
            }

            _fireColor = FxParticles.Rgba(Color.white, 1f);
            _emberColor = FxParticles.Rgba(new Color(1f, 0.8f, 0.44f), 1f);
            _smokeColor = FxParticles.Rgba(FxPalette.Soot, 0.5f);
            _ashColor = FxParticles.Rgba(FxPalette.Char, 0.75f);
            _flakeColors = new[]
            {
                FxParticles.Rgba(FxPalette.Rot, 1f),
                FxParticles.Rgba(FxPalette.Char, 1f),
                FxParticles.Rgba(FxPalette.Soot, 1f),
                FxParticles.Rgba(new Color(0.62f, 0.6f, 0.57f), 1f)
            };

            root.gameObject.SetActive(true);
            _fire.Play(false);
            _embers.Play(false);
            _smoke.Play(false);
            _flakes.Play(false);
            _ash.Play(false);
        }

        public void Launch(Vector3 origin, float maxRadius, float seconds)
        {
            var region = WorldLayout.RegionAt(origin);
            var reach = RustField.CleanseReach(region, origin);
            _origin[region] = new Vector3(origin.x, 0f, origin.z);
            _maxRadius[region] = Mathf.Clamp(reach > 0f ? reach : maxRadius, 1f, 160f);
            _seconds[region] = Mathf.Max(0.5f, seconds);
            _elapsed[region] = 0f;
            _budget[region] = 0f;
            _active[region] = true;
            _done[region] = false;
            _latest = region;
        }

        public bool Burning
        {
            get
            {
                for (var r = 0; r < Slots; r++)
                {
                    if (_active[r])
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public void Forget(int region)
        {
            if (region < 0 || region >= Slots)
            {
                return;
            }

            _active[region] = false;
            _done[region] = false;
        }

        public bool Front(int region, out Vector3 origin, out float radius, out bool done)
        {
            origin = Vector3.zero;
            radius = 0f;
            done = false;
            if (region < 0 || region >= Slots || (!_active[region] && !_done[region]))
            {
                return false;
            }

            origin = _origin[region];
            radius = Radius(region);
            done = _done[region];
            return true;
        }

        public void Tick(float deltaTime, Vector3 focus, RustField rust)
        {
            _time += deltaTime;
            for (var r = 0; r < Slots; r++)
            {
                if (!_active[r])
                {
                    continue;
                }

                _elapsed[r] += deltaTime;
                var overrun = _elapsed[r] - _seconds[r];
                if (overrun >= TailSeconds)
                {
                    _active[r] = false;
                    _done[r] = true;
                    continue;
                }

                var fade = overrun <= 0f ? 1f : 1f - overrun / TailSeconds;
                EmitFront(r, fade, deltaTime, focus, rust);
            }

            TickLights(focus, deltaTime);
        }

        private float Radius(int region)
        {
            return RustField.CleanseFront(_maxRadius[region], _seconds[region], _elapsed[region]);
        }

        private float Speed(int region)
        {
            var t = Mathf.Clamp01(_elapsed[region] / _seconds[region]);
            return _maxRadius[region] * 2f * (1f - t) / _seconds[region];
        }

        private void EmitFront(int region, float fade, float deltaTime, Vector3 focus, RustField rust)
        {
            var radius = Mathf.Max(0.4f, Radius(region));
            var ride = Mathf.Min(Speed(region), MaxRide);
            _budget[region] += Tau * radius * FireDensity * fade * deltaTime;
            var attempts = (int)_budget[region];
            _budget[region] -= attempts;
            if (attempts > MaxAttempts)
            {
                attempts = MaxAttempts;
            }

            var origin = _origin[region];
            for (var i = 0; i < attempts; i++)
            {
                var angle = _random.Range(0f, Tau);
                var cos = Mathf.Cos(angle);
                var sin = Mathf.Sin(angle);
                var reach = radius + _random.Range(-0.7f, 0.25f);
                var point = new Vector3(origin.x + cos * reach, 0.05f, origin.z + sin * reach);
                if (!Inside(point, region))
                {
                    continue;
                }

                var fx = point.x - focus.x;
                var fz = point.z - focus.z;
                var far = FxParticles.Smooth(NearRange, FarRange, Mathf.Sqrt(fx * fx + fz * fz));
                if (far > 0f && _random.Value() < far * (1f - FarKeep))
                {
                    continue;
                }

                var outward = new Vector3(cos, 0f, sin);
                Fire(point, outward, ride);
                if (_random.Value() < EmberShare)
                {
                    Ember(point, outward, ride);
                }

                var burn = BurnLevel(point, outward, rust);
                if (_random.Value() < FlakeShare * burn)
                {
                    Flake(point, outward, ride);
                }

                if (_random.Value() < AshShare * burn)
                {
                    Ash(point, outward, ride);
                }

                if (_random.Value() < SmokeShare * (0.4f + 0.6f * burn))
                {
                    Smoke(point, outward, ride);
                }
            }
        }

        private static bool Inside(Vector3 point, int region)
        {
            var half = WorldLayout.Width * 0.5f;
            return point.x >= -half && point.x <= half && point.z >= WorldLayout.RegionMinZ(region) && point.z <= WorldLayout.RegionMaxZ(region);
        }

        private static float BurnLevel(Vector3 point, Vector3 outward, RustField rust)
        {
            if (WorldLayout.InCamp(point))
            {
                return CampBurn;
            }

            if (rust == null)
            {
                return 1f;
            }

            return Mathf.Max(RustFloor, rust.RustAt(point + outward * 0.9f));
        }

        private void Fire(Vector3 point, Vector3 outward, float ride)
        {
            var velocity = outward * (ride * _random.Range(0.45f, 0.7f) + _random.Range(0.2f, 0.8f)) + Vector3.up * _random.Range(1.6f, 3.2f);
            var position = point + Vector3.up * _random.Range(0.05f, 0.45f);
            FxParticles.Emit(_fire, position, velocity, _random.Range(0.4f, 0.8f), _random.Range(0.3f, 0.55f), _fireColor);
        }

        private void Ember(Vector3 point, Vector3 outward, float ride)
        {
            var side = new Vector3(-outward.z, 0f, outward.x) * _random.Range(-0.8f, 0.8f);
            var velocity = outward * (ride * _random.Range(0.2f, 0.5f)) + side + Vector3.up * _random.Range(0.5f, 1.4f);
            FxParticles.Emit(_embers, point + Vector3.up * _random.Range(0.1f, 0.8f), velocity, _random.Range(0.035f, 0.07f), _random.Range(0.8f, 1.6f), _emberColor);
        }

        private void Smoke(Vector3 point, Vector3 outward, float ride)
        {
            var position = point - outward * _random.Range(0.5f, 1.6f) + Vector3.up * _random.Range(0.3f, 0.9f);
            var velocity = outward * (ride * 0.15f) + Vector3.up * _random.Range(0.7f, 1.5f);
            FxParticles.Emit(_smoke, position, velocity, _random.Range(1.4f, 2.6f), _random.Range(1.8f, 3f), _smokeColor);
        }

        private void Flake(Vector3 point, Vector3 outward, float ride)
        {
            var side = new Vector3(-outward.z, 0f, outward.x) * _random.Range(-1.2f, 1.2f);
            var velocity = outward * (_random.Range(0.6f, 1.8f) + ride * 0.2f) + side + Vector3.up * _random.Range(2f, 4.5f);
            var color = _flakeColors[_random.Range(0, _flakeColors.Length)];
            FxParticles.Emit(_flakes, point + Vector3.up * 0.1f, velocity, _random.Range(0.06f, 0.15f), _random.Range(0.8f, 1.6f), color);
        }

        private void Ash(Vector3 point, Vector3 outward, float ride)
        {
            var velocity = outward * (ride * 0.1f) + Vector3.up * _random.Range(0.8f, 2f);
            FxParticles.Emit(_ash, point + Vector3.up * _random.Range(0.2f, 0.6f), velocity, _random.Range(0.07f, 0.16f), _random.Range(2.2f, 3.6f), _ashColor);
        }

        private void TickLights(Vector3 focus, float deltaTime)
        {
            var region = _latest;
            var target = 0f;
            if (region >= 0 && _active[region])
            {
                var overrun = _elapsed[region] - _seconds[region];
                target = overrun <= 0f ? 1f : Mathf.Clamp01(1f - overrun / TailSeconds);
            }

            _lightLevel = Mathf.MoveTowards(_lightLevel, target, deltaTime * 4f);
            if (region < 0 || _lightLevel <= 0.001f)
            {
                for (var i = 0; i < LightCount; i++)
                {
                    if (_lights[i].enabled)
                    {
                        _lights[i].enabled = false;
                    }
                }

                return;
            }

            var origin = _origin[region];
            var radius = Mathf.Max(0.5f, Radius(region));
            var toFocus = Mathf.Atan2(focus.z - origin.z, focus.x - origin.x);
            var step = LightSpacing / Mathf.Max(radius, LightSpacing);
            for (var i = 0; i < LightCount; i++)
            {
                var angle = toFocus + (i - 1) * step;
                var position = new Vector3(origin.x + Mathf.Cos(angle) * radius, LightHeight, origin.z + Mathf.Sin(angle) * radius);
                var light = _lights[i];
                if (!Inside(position, region))
                {
                    if (light.enabled)
                    {
                        light.enabled = false;
                    }

                    continue;
                }

                light.transform.position = position;
                light.intensity = LightIntensity * _lightLevel * (0.78f + 0.22f * Mathf.PerlinNoise(i * 7.3f, _time * 8f));
                if (!light.enabled)
                {
                    light.enabled = true;
                }
            }
        }
    }
}
