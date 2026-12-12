using UnityEngine;

namespace TechDemo
{
    internal sealed class FxAmbient
    {
        private const float DayMotes = 16f;
        private const float NightMotes = 7f;
        private const float DayAsh = 9f;
        private const float NightAsh = 6f;
        private const float DayFireflies = 0.5f;
        private const float NightFireflies = 2.4f;
        private const float DayFog = 0.9f;
        private const float NightFog = 1.3f;
        private const float DayFogAlpha = 0.12f;
        private const float NightFogAlpha = 0.2f;

        private readonly Transform _root;
        private readonly ParticleSystem _motes;
        private readonly ParticleSystem _ash;
        private readonly ParticleSystem _fireflies;
        private readonly ParticleSystem _fog;
        private float _applied = -1f;

        public FxAmbient(Transform parent, FxMaterials materials)
        {
            _root = FxParticles.Root(parent, "Ambient");

            _motes = FxParticles.Layer(_root, "Dust Motes", materials.Get(FxMaterialKind.Additive, 2.2f), 400, 5f);
            FxParticles.Loop(_motes, DayMotes);
            Prewarm(_motes, 10f);
            FxParticles.Start(_motes, 6f, 10f, 0.02f, 0.15f, 0.03f, 0.07f);
            FxParticles.Box(_motes, new Vector3(38f, 5f, 28f), new Vector3(0f, 2.6f, 2f));
            FxParticles.Noise(_motes, 0.25f, 0.35f);
            FxParticles.Velocity(_motes, new Vector3(0.05f, -0.02f, -0.03f), new Vector3(0.2f, 0.04f, 0.03f), 0f, 0f);
            FxParticles.Colors(_motes, FxParticles.Fade(Color.white, 0.2f, 0.75f));
            FxParticles.Sort(_motes, 60f);

            _ash = FxParticles.Layer(_root, "Ash", materials.Get(FxMaterialKind.Flake), 300, 5f);
            FxParticles.Loop(_ash, DayAsh);
            Prewarm(_ash, 12f);
            FxParticles.Start(_ash, 9f, 13f, 0f, 0.05f, 0.035f, 0.08f);
            FxParticles.Tint(_ash, FxPalette.AshDark, FxPalette.Ash);
            FxParticles.Box(_ash, new Vector3(38f, 3f, 28f), new Vector3(0f, 7f, 2f));
            FxParticles.Velocity(_ash, new Vector3(0.1f, -0.6f, -0.05f), new Vector3(0.3f, -0.35f, 0.05f), 0f, 0f);
            FxParticles.Noise(_ash, 0.35f, 0.5f);
            FxParticles.Spin(_ash, 1.5f);
            FxParticles.Colors(_ash, FxParticles.Fade(Color.white, 0.1f, 0.8f));
            FxParticles.Sort(_ash, 50f);

            _fireflies = FxParticles.Layer(_root, "Fireflies", materials.Get(FxMaterialKind.Ember, 5f), 40, 5f);
            FxParticles.Loop(_fireflies, DayFireflies);
            Prewarm(_fireflies, 8f);
            FxParticles.Start(_fireflies, 6f, 9f, 0.05f, 0.2f, 0.05f, 0.09f);
            FxParticles.Box(_fireflies, new Vector3(30f, 1.6f, 22f), new Vector3(0f, 1.1f, 2f));
            FxParticles.Noise(_fireflies, 0.7f, 0.45f);
            FxParticles.Colors(_fireflies, FxParticles.Blink(FxPalette.Firefly));
            FxParticles.Sort(_fireflies, 40f);

            _fog = FxParticles.Layer(_root, "Fog Wisps", materials.Get(FxMaterialKind.Smoke), 48, 5f);
            FxParticles.Loop(_fog, DayFog);
            Prewarm(_fog, 22f);
            FxParticles.Start(_fog, 16f, 22f, 0f, 0f, 6f, 10f);
            FxParticles.Box(_fog, new Vector3(44f, 0.8f, 32f), new Vector3(0f, 0.7f, 2f));
            FxParticles.Velocity(_fog, new Vector3(0.35f, 0f, -0.1f), new Vector3(0.7f, 0f, 0.1f), 0f, 0f);
            FxParticles.Spin(_fog, 0.05f);
            FxParticles.Flat(_fog);
            FxParticles.Colors(_fog, FxParticles.Fade(Color.white, 0.25f, 0.7f));
            FxParticles.Sort(_fog, 200f);

            Apply(0f);
            _root.gameObject.SetActive(true);
            _motes.Play(false);
            _ash.Play(false);
            _fireflies.Play(false);
            _fog.Play(false);
        }

        public void Tick(Vector3 focus, float night)
        {
            _root.position = new Vector3(focus.x, 0f, focus.z);
            if (Mathf.Abs(night - _applied) > 0.01f)
            {
                Apply(night);
            }
        }

        private void Apply(float night)
        {
            _applied = night;
            SetRate(_motes, Mathf.Lerp(DayMotes, NightMotes, night));
            SetRate(_ash, Mathf.Lerp(DayAsh, NightAsh, night));
            SetRate(_fireflies, Mathf.Lerp(DayFireflies, NightFireflies, night));
            SetRate(_fog, Mathf.Lerp(DayFog, NightFog, night));
            SetColor(_motes, Color.Lerp(FxPalette.MoteDay, FxPalette.MoteNight, night));
            SetColor(_fog, FxPalette.Alpha(Color.Lerp(FxPalette.FogDay, FxPalette.FogNight, night), Mathf.Lerp(DayFogAlpha, NightFogAlpha, night)));
        }

        private static void Prewarm(ParticleSystem system, float duration)
        {
            var main = system.main;
            main.duration = duration;
            main.prewarm = true;
        }

        private static void SetRate(ParticleSystem system, float rate)
        {
            var emission = system.emission;
            emission.rateOverTimeMultiplier = rate;
        }

        private static void SetColor(ParticleSystem system, Color color)
        {
            var main = system.main;
            main.startColor = color;
        }
    }
}
