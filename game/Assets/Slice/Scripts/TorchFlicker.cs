using UnityEngine;

namespace Slice
{
    [RequireComponent(typeof(Light))]
    public sealed class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private SliceTuning _tuning;
        [SerializeField] private float _seed;

        private Light _light;

        private void Awake()
        {
            _light = GetComponent<Light>();
        }

        private void Update()
        {
            var depth = _tuning.TorchFlickerDepth;
            var n = Mathf.PerlinNoise(Time.time * _tuning.TorchFlickerRate, _seed);
            _light.intensity = _tuning.TorchIntensity * (1f - depth + 2f * depth * n);
        }
    }
}
