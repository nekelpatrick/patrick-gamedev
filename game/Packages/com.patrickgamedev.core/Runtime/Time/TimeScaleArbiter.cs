using System;
using System.Collections.Generic;

namespace PatrickGamedev.Core
{
    public sealed class TimeScaleArbiter
    {
        private readonly HashSet<object> _pauseOwners = new HashSet<object>();
        private float _hitstopUntil = float.NegativeInfinity;

        public float BaseScale { get; set; } = 1f;
        public float HitstopScale { get; set; }
        public bool IsPaused => _pauseOwners.Count > 0;

        public void SetPaused(object owner, bool paused)
        {
            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner), "each pause needs its own owner, or one release frees every null pause");
            }
            if (paused)
            {
                _pauseOwners.Add(owner);
            }
            else
            {
                _pauseOwners.Remove(owner);
            }
        }

        public void ClearPausesAndHitstop()
        {
            _pauseOwners.Clear();
            _hitstopUntil = float.NegativeInfinity;
        }

        public void Reset()
        {
            ClearPausesAndHitstop();
            BaseScale = 1f;
            HitstopScale = 0f;
        }

        public void RequestHitstop(float now, float seconds)
        {
            var until = now + seconds;
            if (until > _hitstopUntil)
            {
                _hitstopUntil = until;
            }
        }

        public bool InHitstop(float now)
        {
            return now < _hitstopUntil;
        }

        public float Evaluate(float now)
        {
            if (IsPaused)
            {
                return 0f;
            }
            return now < _hitstopUntil ? HitstopScale : BaseScale;
        }
    }
}
