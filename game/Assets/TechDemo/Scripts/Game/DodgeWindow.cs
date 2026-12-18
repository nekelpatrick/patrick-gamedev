namespace TechDemo
{
    internal sealed class DodgeWindow
    {
        private readonly float _window;
        private readonly float _counterSeconds;
        private float _openedAt = float.NegativeInfinity;
        private bool _counter;
        private float _lastDodgeAt = float.NegativeInfinity;

        public DodgeWindow(float window, float counterSeconds)
        {
            _window = window;
            _counterSeconds = counterSeconds;
        }

        public int Dodges { get; private set; }

        public void Open(float now)
        {
            _openedAt = now;
        }

        public void Close()
        {
            _openedAt = float.NegativeInfinity;
        }

        public bool IsOpen(float now)
        {
            return now >= _openedAt && now - _openedAt < _window;
        }

        public bool CounterReady(float now)
        {
            return _counter && now - _lastDodgeAt < _counterSeconds;
        }

        public bool TryDodge(float now)
        {
            if (!IsOpen(now) || _lastDodgeAt >= _openedAt)
            {
                return false;
            }
            _lastDodgeAt = now;
            Dodges++;
            _counter = true;
            return true;
        }

        public bool TakeCounter(float now)
        {
            var ready = CounterReady(now);
            _counter = false;
            return ready;
        }
    }
}
