using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class FxAmbient
    {
        private const int AshKind = 0;
        private const int CinderKind = 1;
        private const int MoteKind = 2;
        private const int SeedKind = 3;
        private const int FireflyKind = 4;
        private const int MistKind = 5;
        private const int KindCount = 6;
        private const float HalfWidth = 20f;
        private const float Behind = 12f;
        private const float Ahead = 24f;
        private const float ValleyHalf = 36f;
        private const float AshRate = 30f;
        private const float CinderRate = 1f;
        private const float SporeShare = 0.42f;
        private const float MoteRate = 18f;
        private const float SeedRate = 5f;
        private const float FireflyRate = 2.6f;
        private const float MistRate = 0.9f;
        private const float NightMoteShare = 0.4f;
        private const float NightAshDim = 0.45f;
        private const float DayMistAlpha = 0.09f;
        private const float NightMistAlpha = 0.16f;
        private const int MaxPerFrame = 6;
        private const int BufferSize = 420;
        private const int CinderMax = 60;
        private const int FireflyMax = 40;
        private const float HushFloor = 0.02f;
        private const byte HushGone = 4;

        private static readonly float[] Rates = { AshRate, CinderRate, MoteRate, SeedRate, FireflyRate, MistRate };
        private static readonly float[] Lives = { 13f, 4.5f, 8f, 9f, 7.5f, 19f };

        private readonly ParticleSystem[] _systems = new ParticleSystem[KindCount];
        private readonly float[] _budgets = new float[KindCount];
        private readonly ParticleSystem.Particle[] _hushBuffer = new ParticleSystem.Particle[CinderMax];
        private readonly SeededRandom _random;
        private Vector3 _hushCenter;
        private float _hushRadius;
        private float _hushLeft;
        private float _hushFade = 0.6f;

        public FxAmbient(Transform parent, FxMaterials materials, SeededRandom random, FxMurk murk)
        {
            _random = random;
            var root = FxParticles.Root(parent, "Ambient");

            var ash = FxParticles.Layer(root, "Ash", materials.Get(FxMaterialKind.Flake), BufferSize, 5f);
            FxParticles.Loop(ash, 0f);
            FxParticles.Noise(ash, 0.35f, 0.5f);
            FxParticles.Spin(ash, 1.5f);
            FxParticles.Colors(ash, FxParticles.Fade(Color.white, 0.1f, 0.8f));
            FxParticles.Sort(ash, 50f);
            _systems[AshKind] = ash;

            var cinders = FxParticles.Layer(root, "Cinders", materials.Get(FxMaterialKind.Ember, 1.8f), CinderMax, 5f);
            FxParticles.Loop(cinders, 0f);
            FxParticles.Noise(cinders, 0.5f, 0.8f);
            FxParticles.Colors(cinders, FxParticles.Cool(Color.white, FxPalette.Ember, FxPalette.EmberDeep, 0.5f));
            FxParticles.Sort(cinders, 40f);
            _systems[CinderKind] = cinders;

            var motes = FxParticles.Layer(root, "Dust Motes", materials.Get(FxMaterialKind.Additive, 2.2f), 260, 5f);
            FxParticles.Loop(motes, 0f);
            FxParticles.Noise(motes, 0.25f, 0.35f);
            FxParticles.Colors(motes, FxParticles.Fade(Color.white, 0.2f, 0.75f));
            FxParticles.Sort(motes, 60f);
            _systems[MoteKind] = motes;

            var seeds = FxParticles.Layer(root, "Seeds", materials.Get(FxMaterialKind.Additive, 1.4f), 90, 5f);
            FxParticles.Loop(seeds, 0f);
            FxParticles.Noise(seeds, 0.45f, 0.3f);
            FxParticles.Spin(seeds, 0.6f);
            FxParticles.Colors(seeds, FxParticles.Fade(Color.white, 0.15f, 0.8f));
            FxParticles.Sort(seeds, 55f);
            _systems[SeedKind] = seeds;

            var fireflies = FxParticles.Layer(root, "Fireflies", materials.Get(FxMaterialKind.Ember, 5f), FireflyMax, 5f);
            FxParticles.Loop(fireflies, 0f);
            FxParticles.Noise(fireflies, 0.7f, 0.45f);
            FxParticles.Colors(fireflies, FxParticles.Blink(FxPalette.Firefly));
            FxParticles.Sort(fireflies, 40f);
            _systems[FireflyKind] = fireflies;

            var mist = FxParticles.Layer(root, "Mist", materials.Get(FxMaterialKind.Smoke), 48, 5f);
            FxParticles.Loop(mist, 0f);
            FxParticles.Spin(mist, 0.05f);
            FxParticles.Flat(mist);
            FxParticles.Colors(mist, FxParticles.Fade(Color.white, 0.25f, 0.7f));
            FxParticles.Sort(mist, 200f);
            _systems[MistKind] = mist;

            root.gameObject.SetActive(true);
            for (var k = 0; k < KindCount; k++)
            {
                _systems[k].Play(false);
            }

            Prime(WorldLayout.PlayerSpawn, murk);
        }

        public void Hush(Vector3 center, float radius, float seconds, float fadeSeconds)
        {
            _hushCenter = center;
            _hushRadius = Mathf.Max(0f, radius);
            _hushLeft = Mathf.Max(_hushLeft, seconds);
            _hushFade = Mathf.Max(0.05f, fadeSeconds);
        }

        internal float HushLeft => _hushLeft;

        internal int Embers(Vector3 center, float radius, byte minAlpha)
        {
            return Embers(CinderKind, center, radius, minAlpha) + Embers(FireflyKind, center, radius, minAlpha);
        }

        private int Embers(int kind, Vector3 center, float radius, byte minAlpha)
        {
            var system = _systems[kind];
            if (system == null)
            {
                return 0;
            }
            var count = system.GetParticles(_hushBuffer);
            var lit = 0;
            for (var i = 0; i < count; i++)
            {
                if (_hushBuffer[i].startColor.a >= minAlpha && InHush(_hushBuffer[i].position, center, radius))
                {
                    lit++;
                }
            }
            return lit;
        }

        public static bool InHush(Vector3 point, Vector3 center, float radius)
        {
            var dx = point.x - center.x;
            var dz = point.z - center.z;
            return dx * dx + dz * dz <= radius * radius;
        }

        public static float HushKeep(float deltaTime, float fadeSeconds)
        {
            return Mathf.Pow(HushFloor, Mathf.Max(0f, deltaTime) / Mathf.Max(0.05f, fadeSeconds));
        }

        public void Tick(Vector3 focus, float night, float deltaTime, FxMurk murk)
        {
            if (_hushLeft > 0f)
            {
                _hushLeft = Mathf.Max(0f, _hushLeft - deltaTime);
                var keep = HushKeep(deltaTime, _hushFade);
                Quell(_systems[CinderKind], keep);
                Quell(_systems[FireflyKind], keep);
            }

            for (var k = 0; k < KindCount; k++)
            {
                var rate = Rates[k];
                if (k == MoteKind)
                {
                    rate *= Mathf.Lerp(1f, NightMoteShare, night);
                }

                _budgets[k] += rate * deltaTime;
                var emitted = 0;
                while (_budgets[k] >= 1f && emitted < MaxPerFrame)
                {
                    _budgets[k] -= 1f;
                    emitted++;
                    Spawn(k, focus, night, murk);
                }

                if (_budgets[k] > MaxPerFrame)
                {
                    _budgets[k] = 0f;
                }
            }
        }

        private void Prime(Vector3 focus, FxMurk murk)
        {
            var buffer = new ParticleSystem.Particle[BufferSize];
            for (var k = 0; k < KindCount; k++)
            {
                var count = Mathf.RoundToInt(Rates[k] * Lives[k]);
                for (var i = 0; i < count; i++)
                {
                    Spawn(k, focus, 0f, murk);
                }

                FxParticles.Age(_systems[k], buffer, 0.1f, 1f, _random);
            }
        }

        private void Quell(ParticleSystem system, float keep)
        {
            var count = system.GetParticles(_hushBuffer);
            var changed = false;
            for (var i = 0; i < count; i++)
            {
                if (!InHush(_hushBuffer[i].position, _hushCenter, _hushRadius))
                {
                    continue;
                }
                var color = _hushBuffer[i].startColor;
                color.a = (byte)(color.a * keep);
                _hushBuffer[i].startColor = color;
                if (color.a < HushGone)
                {
                    _hushBuffer[i].remainingLifetime = 0f;
                }
                changed = true;
            }
            if (changed)
            {
                system.SetParticles(_hushBuffer, count);
            }
        }

        private void Spawn(int kind, Vector3 focus, float night, FxMurk murk)
        {
            var x = Mathf.Clamp(focus.x + _random.Range(-HalfWidth, HalfWidth), -ValleyHalf, ValleyHalf);
            var z = focus.z + _random.Range(-Behind, Ahead);
            if (_hushLeft > 0f && (kind == CinderKind || kind == FireflyKind) && InHush(new Vector3(x, 0f, z), _hushCenter, _hushRadius))
            {
                return;
            }
            var taken = murk != null ? murk.AmountAt(z) : 1f;
            var roll = _random.Value();
            var system = _systems[kind];
            switch (kind)
            {
                case AshKind:
                    if (roll < taken)
                    {
                        var dim = Mathf.Lerp(1f, NightAshDim, night);
                        if (_random.Value() < SporeShare)
                        {
                            var spore = FxParticles.Rgba(new Color(FxPalette.Spore.r * dim, FxPalette.Spore.g * dim, FxPalette.Spore.b * dim), 0.85f);
                            var drift = new Vector3(_random.Range(-0.12f, 0.2f), _random.Range(-0.1f, 0.12f), _random.Range(-0.08f, 0.08f));
                            FxParticles.Emit(system, new Vector3(x, _random.Range(0.3f, 3.4f), z), drift, _random.Range(0.025f, 0.05f), _random.Range(9f, 13f), spore);
                            return;
                        }

                        var shade = Color.Lerp(FxPalette.AshFallDark, FxPalette.AshFall, _random.Value());
                        var color = FxParticles.Rgba(new Color(shade.r * dim, shade.g * dim, shade.b * dim), 0.9f);
                        var velocity = new Vector3(_random.Range(0.1f, 0.35f), _random.Range(-0.5f, -0.28f), _random.Range(-0.05f, 0.05f));
                        FxParticles.Emit(system, new Vector3(x, _random.Range(4f, 9f), z), velocity, _random.Range(0.035f, 0.085f), _random.Range(11f, 15f), color);
                    }

                    return;
                case CinderKind:
                    if (roll < taken)
                    {
                        var velocity = new Vector3(_random.Range(0.05f, 0.3f), _random.Range(0.25f, 0.7f), _random.Range(-0.1f, 0.1f));
                        FxParticles.Emit(system, new Vector3(x, _random.Range(0.15f, 1.2f), z), velocity, _random.Range(0.03f, 0.055f), _random.Range(3f, 6f), FxParticles.Rgba(FxPalette.Cinder, 1f));
                    }

                    return;
                case MoteKind:
                    if (roll < 1f - taken)
                    {
                        var velocity = new Vector3(_random.Range(0.05f, 0.2f), _random.Range(-0.02f, 0.04f), _random.Range(-0.03f, 0.03f));
                        var color = FxParticles.Rgba(Color.Lerp(FxPalette.MoteDay, FxPalette.MoteNight, night), 1f);
                        FxParticles.Emit(system, new Vector3(x, _random.Range(0.4f, 5f), z), velocity, _random.Range(0.03f, 0.07f), _random.Range(6f, 10f), color);
                    }

                    return;
                case SeedKind:
                    if (roll < (1f - taken) * (1f - night))
                    {
                        var velocity = new Vector3(_random.Range(0.15f, 0.45f), _random.Range(-0.05f, 0.12f), _random.Range(-0.08f, 0.08f));
                        FxParticles.Emit(system, new Vector3(x, _random.Range(0.6f, 4f), z), velocity, _random.Range(0.05f, 0.1f), _random.Range(7f, 11f), FxParticles.Rgba(FxPalette.Seed, 1f));
                    }

                    return;
                case FireflyKind:
                    if (roll < (1f - taken) * night)
                    {
                        var velocity = new Vector3(_random.Range(-0.1f, 0.1f), _random.Range(-0.05f, 0.08f), _random.Range(-0.1f, 0.1f));
                        FxParticles.Emit(system, new Vector3(x, _random.Range(0.3f, 1.8f), z), velocity, _random.Range(0.05f, 0.09f), _random.Range(6f, 9f), FxParticles.Rgba(FxPalette.Firefly, 1f));
                    }

                    return;
                default:
                    if (roll < 1f - taken)
                    {
                        var velocity = new Vector3(_random.Range(0.35f, 0.7f), 0f, _random.Range(-0.1f, 0.1f));
                        var color = FxParticles.Rgba(Color.Lerp(FxPalette.MistDay, FxPalette.MistNight, night), Mathf.Lerp(DayMistAlpha, NightMistAlpha, night));
                        FxParticles.Emit(system, new Vector3(x, _random.Range(0.6f, 0.9f), z), velocity, _random.Range(6f, 10f), _random.Range(16f, 22f), color);
                    }

                    return;
            }
        }
    }
}
