using UnityEngine;

namespace Slice
{
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 14f, -13.5f);
        [SerializeField] private float _lookHeight = 1f;
        [SerializeField] private float _smooth = 0.16f;
        [SerializeField] private float _maxShake = 0.35f;
        [SerializeField] private float _traumaDecay = 1.8f;

        private Vector3 _base;
        private Vector3 _velocity;
        private float _trauma;

        private void Awake()
        {
            _base = _target.position + Vector3.up * _lookHeight + _offset;
            transform.SetPositionAndRotation(_base, Quaternion.LookRotation(-_offset));
        }

        private void LateUpdate()
        {
            var desired = _target.position + Vector3.up * _lookHeight + _offset;
            _base = Vector3.SmoothDamp(_base, desired, ref _velocity, _smooth, Mathf.Infinity, Time.deltaTime);
            _trauma = Mathf.Max(0f, _trauma - _traumaDecay * Time.unscaledDeltaTime);
            var amount = _trauma * _trauma * _maxShake;
            var t = Time.unscaledTime * 31f;
            var shake = new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (2f * amount);
            transform.position = _base + transform.rotation * shake;
        }

        public void Shake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }
    }
}