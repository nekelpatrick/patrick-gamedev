using System;

namespace PatrickGamedev.Core
{
    public sealed class PhaseClock
    {
        private readonly float[] _durations;
        private int _index;
        private float _timeInPhase;

        public PhaseClock(float[] durations)
        {
            if (durations == null || durations.Length == 0)
            {
                throw new ArgumentException("A phase clock needs at least one phase.", nameof(durations));
            }
            var copy = (float[])durations.Clone();
            for (var i = 0; i < copy.Length; i++)
            {
                if (!(copy[i] >= 0f) || float.IsInfinity(copy[i]))
                {
                    throw new ArgumentOutOfRangeException(nameof(durations), copy[i], "Each phase duration must be finite and zero or more.");
                }
            }
            _durations = copy;
        }

        public int PhaseCount => _durations.Length;
        public int Index => _index;
        public bool IsFinished => _index >= _durations.Length;
        public float TimeInPhase => _timeInPhase;

        public float PhaseProgress
        {
            get
            {
                if (IsFinished)
                {
                    return 1f;
                }
                var duration = _durations[_index];
                return duration <= 0f ? 1f : _timeInPhase / duration;
            }
        }

        public float RemainingInPhase => IsFinished ? 0f : Math.Max(0f, _durations[_index] - _timeInPhase);

        public int Tick(float deltaTime)
        {
            if (IsFinished || !(deltaTime > 0f) || float.IsInfinity(deltaTime))
            {
                return 0;
            }
            _timeInPhase += deltaTime;
            var crossed = 0;
            while (!IsFinished && _timeInPhase >= _durations[_index])
            {
                _timeInPhase -= _durations[_index];
                _index++;
                crossed++;
            }
            if (IsFinished)
            {
                _timeInPhase = 0f;
            }
            return crossed;
        }

        public void Restart()
        {
            _index = 0;
            _timeInPhase = 0f;
        }
    }
}
