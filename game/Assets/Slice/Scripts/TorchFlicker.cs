using UnityEngine;

namespace Slice
{
    [RequireComponent(typeof(Light))]
    public sealed class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private float _base = 2.4f;
        [SerializeField] private float _depth = 0.22f;
        [SerializeField] private float _rate = 7f;
        [SerializeField] private float _seed;

        private Light _light;

        private void Awake()
        {
            _light = GetComponent<Light>();
        }

        private void Update()
        {
            var n = Mathf.PerlinNoise(Time.time * _rate, _seed);
            _light.intensity = _base * (1f - _depth + 2f * _depth * n);
        }
    }
}