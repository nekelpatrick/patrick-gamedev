using UnityEngine;

namespace Slice
{
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private SliceTuning _tuning;

        private Vector3 _base;
        private Vector3 _velocity;
        private float _trauma;

        private void Awake()
        {
            GetComponent<Camera>().fieldOfView = _tuning.CameraFov;
            var offset = _tuning.CameraOffset;
            _base = _target.position + Vector3.up * _tuning.CameraLookHeight + offset;
            transform.SetPositionAndRotation(_base, Quaternion.LookRotation(-offset));
        }

        private void LateUpdate()
        {
            var desired = _target.position + Vector3.up * _tuning.CameraLookHeight + _tuning.CameraOffset;
            _base = Vector3.SmoothDamp(_base, desired, ref _velocity, _tuning.CameraSmooth, Mathf.Infinity, Time.deltaTime);
            _trauma = Mathf.Max(0f, _trauma - _tuning.TraumaDecay * Time.unscaledDeltaTime);
            var amount = _trauma * _trauma * _tuning.MaxShake;
            var t = Time.unscaledTime * _tuning.ShakeFrequency;
            var shake = new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (2f * amount);
            transform.position = _base + transform.rotation * shake;
        }

        public void Shake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }
    }
}
