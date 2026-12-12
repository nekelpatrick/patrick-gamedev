using System;

namespace PatrickGamedev.Core
{
    public sealed class VoiceAllocator
    {
        private const int NoKey = -1;

        private readonly int[] _limits;
        private readonly int[] _keys;
        private readonly double[] _starts;
        private readonly double[] _ends;

        public VoiceAllocator(int voices, int[] limitPerKey)
        {
            if (voices < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(voices), "A voice allocator needs at least one voice.");
            }
            if (limitPerKey == null || limitPerKey.Length == 0)
            {
                throw new ArgumentException("A voice allocator needs at least one key.", nameof(limitPerKey));
            }
            _limits = new int[limitPerKey.Length];
            for (var i = 0; i < _limits.Length; i++)
            {
                _limits[i] = Math.Max(1, limitPerKey[i]);
            }
            _keys = new int[voices];
            _starts = new double[voices];
            _ends = new double[voices];
            Clear();
        }

        public int VoiceCount => _keys.Length;
        public int KeyCount => _limits.Length;

        public int LimitOf(int key)
        {
            return _limits[CheckKey(key)];
        }

        public bool IsBusy(int voice, double now)
        {
            return Busy(CheckVoice(voice), now);
        }

        public int KeyOf(int voice, double now)
        {
            var index = CheckVoice(voice);
            return Busy(index, now) ? _keys[index] : NoKey;
        }

        public int CountPlaying(int key, double now)
        {
            CheckKey(key);
            var count = 0;
            for (var i = 0; i < _keys.Length; i++)
            {
                if (_keys[i] == key && Busy(i, now))
                {
                    count++;
                }
            }
            return count;
        }

        public int Claim(int key, double now, float seconds)
        {
            CheckKey(key);
            if (!double.IsFinite(now))
            {
                throw new ArgumentOutOfRangeException(nameof(now), "A voice needs a finite start time.");
            }
            var same = 0;
            var oldestSame = -1;
            var free = -1;
            var soonest = -1;
            for (var i = 0; i < _keys.Length; i++)
            {
                if (!Busy(i, now))
                {
                    if (free < 0)
                    {
                        free = i;
                    }
                    continue;
                }
                if (_keys[i] == key)
                {
                    same++;
                    if (oldestSame < 0 || _starts[i] < _starts[oldestSame])
                    {
                        oldestSame = i;
                    }
                }
                if (soonest < 0 || _ends[i] < _ends[soonest])
                {
                    soonest = i;
                }
            }
            int voice;
            if (same >= _limits[key])
            {
                voice = oldestSame;
            }
            else if (free >= 0)
            {
                voice = free;
            }
            else
            {
                voice = soonest;
            }
            _keys[voice] = key;
            _starts[voice] = now;
            _ends[voice] = now + (seconds > 0f ? seconds : 0f);
            return voice;
        }

        public void Release(int voice)
        {
            Free(CheckVoice(voice));
        }

        public void Clear()
        {
            for (var i = 0; i < _keys.Length; i++)
            {
                Free(i);
            }
        }

        private bool Busy(int voice, double now)
        {
            return now >= _starts[voice] && now < _ends[voice];
        }

        private void Free(int voice)
        {
            _keys[voice] = NoKey;
            _starts[voice] = double.NegativeInfinity;
            _ends[voice] = double.NegativeInfinity;
        }

        private int CheckKey(int key)
        {
            if (key < 0 || key >= _limits.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(key));
            }
            return key;
        }

        private int CheckVoice(int voice)
        {
            if (voice < 0 || voice >= _keys.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(voice));
            }
            return voice;
        }
    }
}
