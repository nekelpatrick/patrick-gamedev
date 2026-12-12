using UnityEngine;

namespace TechDemo
{
    public sealed class BellSwing
    {
        private readonly Transform _pivot;
        private readonly Quaternion _rest;
        private float _amplitude;
        private float _phase;

        public BellSwing(Transform pivot)
        {
            _pivot = pivot;
            _rest = pivot.localRotation;
        }

        public Vector3 Position => _pivot.position;

        public void Ring(float strength)
        {
            _amplitude = Mathf.Max(_amplitude, 32f * Mathf.Clamp(strength, 0.1f, 1.5f));
            _phase = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (_amplitude <= 0f)
            {
                return;
            }
            _phase += deltaTime * 4.6f;
            _amplitude -= _amplitude * Mathf.Min(1f, deltaTime * 0.75f) + deltaTime * 0.4f;
            if (_amplitude <= 0.05f)
            {
                _amplitude = 0f;
                _pivot.localRotation = _rest;
                return;
            }
            _pivot.localRotation = _rest * Quaternion.Euler(Mathf.Sin(_phase) * _amplitude, 0f, 0f);
        }
    }
}
