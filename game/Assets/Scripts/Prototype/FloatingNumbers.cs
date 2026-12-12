using UnityEngine;

namespace Prototype
{
    public sealed class FloatingNumbers
    {
        private const float Lifetime = 0.55f;
        private const float RiseSpeed = 1.8f;
        private const int MaxValue = 999;
        private const int BigValue = 10;

        private static string[] _texts;

        private readonly Vector2[] _positions;
        private readonly float[] _ages;
        private readonly int[] _values;
        private int _next;

        public FloatingNumbers(int capacity)
        {
            _positions = new Vector2[capacity];
            _ages = new float[capacity];
            _values = new int[capacity];
            Clear();
            if (_texts != null)
            {
                return;
            }
            _texts = new string[MaxValue + 1];
            for (var i = 0; i <= MaxValue; i++)
            {
                _texts[i] = i.ToString();
            }
        }

        public void Clear()
        {
            for (var i = 0; i < _ages.Length; i++)
            {
                _ages[i] = Lifetime;
            }
        }

        public void Add(Vector2 position, float amount)
        {
            var slot = _next;
            _next = (_next + 1) % _ages.Length;
            _positions[slot] = position + new Vector2(Random.Range(-0.25f, 0.25f), 0.3f);
            _ages[slot] = 0f;
            _values[slot] = Mathf.Clamp(Mathf.CeilToInt(amount), 1, MaxValue);
        }

        public void Step(float deltaTime)
        {
            for (var i = 0; i < _ages.Length; i++)
            {
                if (_ages[i] < Lifetime)
                {
                    _ages[i] += deltaTime;
                }
            }
        }

        public void Draw(Camera camera, GUIStyle small, GUIStyle big)
        {
            var tint = GUI.color;
            for (var i = 0; i < _ages.Length; i++)
            {
                var age = _ages[i];
                if (age >= Lifetime)
                {
                    continue;
                }
                var progress = age / Lifetime;
                var screen = camera.WorldToScreenPoint(_positions[i] + new Vector2(0f, RiseSpeed * age));
                var rect = new Rect(screen.x - 50f, Screen.height - screen.y - 16f, 100f, 32f);
                var style = _values[i] >= BigValue ? big : small;
                var text = _texts[_values[i]];
                var alpha = 1f - progress * progress;
                GUI.color = new Color(0f, 0f, 0f, alpha * 0.8f);
                GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(rect, text, style);
            }
            GUI.color = tint;
        }
    }
}
