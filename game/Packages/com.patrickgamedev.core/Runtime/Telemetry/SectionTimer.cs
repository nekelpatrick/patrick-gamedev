using System.Diagnostics;

namespace PatrickGamedev.Core
{
    public sealed class SectionTimer
    {
        private static readonly double MsPerTick = 1000.0 / Stopwatch.Frequency;

        private long _startedAt;

        public float LastMs { get; private set; }
        public float MaxMs { get; private set; }

        public void Begin()
        {
            _startedAt = Stopwatch.GetTimestamp();
        }

        public float End()
        {
            LastMs = (float)((Stopwatch.GetTimestamp() - _startedAt) * MsPerTick);
            if (LastMs > MaxMs)
            {
                MaxMs = LastMs;
            }
            return LastMs;
        }

        public void Reset()
        {
            LastMs = 0f;
            MaxMs = 0f;
        }
    }
}
