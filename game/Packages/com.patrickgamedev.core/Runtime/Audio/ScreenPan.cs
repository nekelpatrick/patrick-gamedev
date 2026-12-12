using UnityEngine;

namespace PatrickGamedev.Core
{
    public readonly struct ScreenPan
    {
        private readonly float _width;
        private readonly float _edgeFade;
        private readonly float _edgeFloor;
        private readonly float _behindGain;
        private readonly float _topFade;

        public ScreenPan(float width, float edgeFade, float edgeFloor, float behindGain, float topFade)
        {
            _width = Unit(width);
            _edgeFade = edgeFade > 0f ? edgeFade : 0f;
            _edgeFloor = Unit(edgeFloor);
            _behindGain = Unit(behindGain);
            _topFade = Unit(topFade);
        }

        public void Evaluate(Vector3 viewport, out float pan, out float gain)
        {
            if (!(viewport.z > 0f) || !float.IsFinite(viewport.x) || !float.IsFinite(viewport.y))
            {
                pan = 0f;
                gain = _behindGain;
                return;
            }
            var x = viewport.x - 0.5f;
            var y = viewport.y - 0.5f;
            pan = Mathf.Clamp(x * 2f * _width, -_width, _width);
            var outside = Mathf.Max(0f, Mathf.Abs(x) - 0.5f) + Mathf.Max(0f, Mathf.Abs(y) - 0.5f);
            float fade;
            if (_edgeFade > 0f)
            {
                fade = Mathf.Clamp01(outside / _edgeFade);
            }
            else
            {
                fade = outside > 0f ? 1f : 0f;
            }
            gain = Mathf.Lerp(1f, _edgeFloor, fade) * (1f - _topFade * Mathf.Clamp01(viewport.y));
        }

        public void Evaluate(Camera camera, Vector3 world, out float pan, out float gain)
        {
            if (camera == null)
            {
                pan = 0f;
                gain = 1f;
                return;
            }
            Evaluate(camera.WorldToViewportPoint(world), out pan, out gain);
        }

        private static float Unit(float value)
        {
            return value > 0f ? Mathf.Min(value, 1f) : 0f;
        }
    }
}
