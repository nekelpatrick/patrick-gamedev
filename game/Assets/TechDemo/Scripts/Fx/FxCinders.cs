using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class FxCinders
    {
        private readonly ParticleSystem _flakes;
        private readonly ParticleSystem _ash;
        private readonly ParticleSystem _embers;
        private readonly Color32[] _flakeColors;
        private readonly Color32 _ashLight;
        private readonly Color32 _ashDark;
        private readonly Color32 _ember;
        private readonly SeededRandom _random;

        public FxCinders(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            _random = random;
            var root = FxParticles.Root(parent, "Card Cinders");

            _flakes = FxParticles.Layer(root, "Char Flakes", m.Get(FxMaterialKind.Flake), 900, 5f);
            FxParticles.Loop(_flakes, 0f);
            FxParticles.Gravity(_flakes, 1.25f);
            FxParticles.Drag(_flakes, 1.1f);
            FxParticles.Spin(_flakes, 9f);
            FxParticles.Noise(_flakes, 0.35f, 1.4f);
            FxParticles.Collide(_flakes, ground, 0.12f, 0.75f, 0f);
            FxParticles.Colors(_flakes, FxParticles.Fade(Color.white, 0f, 0.75f));

            _ash = FxParticles.Layer(root, "Char Ash", m.Get(FxMaterialKind.Dust), 500, 5f);
            FxParticles.Loop(_ash, 0f);
            FxParticles.Gravity(_ash, 0.05f);
            FxParticles.Drag(_ash, 1.6f);
            FxParticles.Noise(_ash, 0.45f, 0.9f);
            FxParticles.Grow(_ash, 0.5f, 1.7f);
            FxParticles.Spin(_ash, 0.6f);
            FxParticles.Colors(_ash, FxParticles.Fade(Color.white, 0.12f, 0.45f));
            FxParticles.Sort(_ash, 15f);

            _embers = FxParticles.Layer(root, "Char Embers", m.Get(FxMaterialKind.Ember, 3.5f), 240, 5f);
            FxParticles.Loop(_embers, 0f);
            FxParticles.Gravity(_embers, -0.15f);
            FxParticles.Noise(_embers, 0.5f, 1.2f);
            FxParticles.Colors(_embers, FxParticles.Cool(Color.white, FxPalette.Ember, FxPalette.EmberDeep, 0.35f));
            FxParticles.Sort(_embers, -20f);

            _flakeColors = new[]
            {
                FxParticles.Rgba(FxPalette.Soot, 1f),
                FxParticles.Rgba(FxPalette.Char, 1f),
                FxParticles.Rgba(FxPalette.CharBrown, 1f),
                FxParticles.Rgba(FxPalette.AshDark, 1f)
            };
            _ashLight = FxParticles.Rgba(FxPalette.Ash, 0.5f);
            _ashDark = FxParticles.Rgba(FxPalette.AshDark, 0.55f);
            _ember = FxParticles.Rgba(FxPalette.Ember, 1f);

            root.gameObject.SetActive(true);
            _flakes.Play(false);
            _ash.Play(false);
            _embers.Play(false);
        }

        public void Flake(Vector3 position, Vector3 velocity)
        {
            var drift = velocity + new Vector3(_random.Range(-0.5f, 0.5f), _random.Range(0f, 0.9f), _random.Range(-0.5f, 0.5f));
            var color = _flakeColors[_random.Range(0, _flakeColors.Length)];
            FxParticles.Emit(_flakes, position, drift, _random.Range(0.03f, 0.075f), _random.Range(1.1f, 2f), color);
        }

        public void Ash(Vector3 position, Vector3 velocity)
        {
            var drift = velocity * 0.4f + new Vector3(_random.Range(-0.25f, 0.25f), _random.Range(0.2f, 0.7f), _random.Range(-0.25f, 0.25f));
            var color = _random.Value() < 0.5f ? _ashLight : _ashDark;
            FxParticles.Emit(_ash, position, drift, _random.Range(0.1f, 0.22f), _random.Range(1.6f, 2.8f), color);
        }

        public void Ember(Vector3 position, Vector3 velocity)
        {
            var drift = velocity * 0.3f + new Vector3(_random.Range(-0.4f, 0.4f), _random.Range(0.4f, 1.4f), _random.Range(-0.4f, 0.4f));
            FxParticles.Emit(_embers, position, drift, _random.Range(0.025f, 0.05f), _random.Range(0.4f, 0.9f), _ember);
        }
    }
}
