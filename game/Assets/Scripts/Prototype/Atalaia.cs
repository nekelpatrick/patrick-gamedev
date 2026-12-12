using UnityEngine;

namespace Prototype
{
    public class Atalaia : MonoBehaviour
    {
        private const float FlickerSpeed = 11f;
        private const float RangeAlpha = 0.18f;
        private const float DecayRate = 0.5f;

        private SpriteRenderer _flame;
        private SpriteRenderer _range;
        private SpriteRenderer _light;
        private Vector2 _position;
        private float _relightRange;
        private float _relightSeconds;
        private float _cleanRadius;
        private float _progress;
        private bool _lit;

        public Vector2 Position => _position;
        public bool IsLit => _lit;
        public float Progress => _progress;
        public float CleanRadius => _cleanRadius;

        public void Init(SpriteRenderer flame, SpriteRenderer range, SpriteRenderer lightCircle, float relightRange, float relightSeconds, float cleanRadius)
        {
            _flame = flame;
            _range = range;
            _light = lightCircle;
            _position = transform.position;
            _relightRange = relightRange;
            _relightSeconds = Mathf.Max(0.01f, relightSeconds);
            _cleanRadius = cleanRadius;
            _progress = 0f;
            _lit = false;
            _flame.color = Theme.FlameDarkColor;
            _light.enabled = false;
            _range.enabled = true;
            SetRangeAlpha(RangeAlpha);
        }

        public bool Contains(Vector2 position)
        {
            return _lit && (position - _position).sqrMagnitude <= _cleanRadius * _cleanRadius;
        }

        public bool Tick(float deltaTime, Vector2 commander, bool commanderUp)
        {
            if (_lit)
            {
                _flame.color = Color.Lerp(Theme.FlameLitColor, Theme.SparkColor, 0.5f + 0.5f * Mathf.Sin(Time.time * FlickerSpeed));
                return false;
            }
            var near = commanderUp && (commander - _position).sqrMagnitude <= _relightRange * _relightRange;
            _progress = Mathf.Clamp01(_progress + deltaTime / _relightSeconds * (near ? 1f : -DecayRate));
            SetRangeAlpha(RangeAlpha + (1f - RangeAlpha) * _progress);
            _flame.color = Color.Lerp(Theme.FlameDarkColor, Theme.FlameLitColor, _progress * 0.6f);
            if (_progress < 1f)
            {
                return false;
            }
            _lit = true;
            _light.enabled = true;
            _range.enabled = false;
            return true;
        }

        private void SetRangeAlpha(float alpha)
        {
            var color = Theme.RangeColor;
            color.a = alpha;
            _range.color = color;
        }
    }
}
