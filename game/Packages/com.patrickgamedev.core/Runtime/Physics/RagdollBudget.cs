using System;

namespace PatrickGamedev.Core
{
    public sealed class RagdollBudget
    {
        private readonly IRagdoll[] _live;
        private int _count;

        public RagdollBudget(int capacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "a ragdoll budget needs room for at least one ragdoll");
            }
            _live = new IRagdoll[capacity];
        }

        public int Capacity => _live.Length;

        public int Count => _count;

        public IRagdoll Oldest => _count > 0 ? _live[0] : null;

        public IRagdoll Newest => _count > 0 ? _live[_count - 1] : null;

        public IRagdoll this[int index] => index >= 0 && index < _count ? _live[index] : null;

        public bool Contains(IRagdoll ragdoll)
        {
            return IndexOf(ragdoll) >= 0;
        }

        public IRagdoll Admit(IRagdoll ragdoll)
        {
            if (ragdoll == null)
            {
                return null;
            }
            int index = IndexOf(ragdoll);
            if (index >= 0)
            {
                RemoveAt(index);
            }
            IRagdoll evicted = null;
            if (_count == _live.Length)
            {
                evicted = _live[0];
                RemoveAt(0);
                evicted.Freeze();
            }
            _live[_count] = ragdoll;
            _count++;
            return evicted;
        }

        public bool Release(IRagdoll ragdoll)
        {
            int index = IndexOf(ragdoll);
            if (index < 0)
            {
                return false;
            }
            RemoveAt(index);
            return true;
        }

        public int ReleaseStill()
        {
            int released = 0;
            for (int i = _count - 1; i >= 0; i--)
            {
                if (!_live[i].Simulating)
                {
                    RemoveAt(i);
                    released++;
                }
            }
            return released;
        }

        public void Clear()
        {
            for (int i = 0; i < _count; i++)
            {
                _live[i] = null;
            }
            _count = 0;
        }

        private int IndexOf(IRagdoll ragdoll)
        {
            for (int i = 0; i < _count; i++)
            {
                if (ReferenceEquals(_live[i], ragdoll))
                {
                    return i;
                }
            }
            return -1;
        }

        private void RemoveAt(int index)
        {
            _count--;
            for (int i = index; i < _count; i++)
            {
                _live[i] = _live[i + 1];
            }
            _live[_count] = null;
        }
    }
}
