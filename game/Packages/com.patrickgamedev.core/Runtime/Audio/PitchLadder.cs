using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class PitchLadder
    {
        private readonly float _window;
        private readonly int _maxSteps;
        private float _last = float.NegativeInfinity;
        private int _step = -1;

        public PitchLadder(float window = 0.5f, int maxSteps = 12)
        {
            _window = window;
            _maxSteps = Mathf.Max(0, maxSteps);
        }

        public int Step => Mathf.Max(0, _step);

        public float Next(float now)
        {
            _step = _step >= 0 && now - _last <= _window ? Mathf.Min(_step + 1, _maxSteps) : 0;
            _last = now;
            return Mathf.Pow(2f, _step / 12f);
        }

        public void Reset()
        {
            _step = -1;
            _last = float.NegativeInfinity;
        }
    }
}
