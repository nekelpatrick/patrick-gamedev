namespace TechDemo
{
    public sealed class MouseIntent
    {
        public const float TravelPixels = 40f;
        public const float HoldSeconds = 1.2f;
        public const float ForgetSeconds = 0.3f;

        private float _travel;
        private float _movedAt = float.NegativeInfinity;
        private float _until = float.NegativeInfinity;

        public bool Active(float now)
        {
            return now < _until;
        }

        public void Move(float pixels, float now)
        {
            if (now - _movedAt > ForgetSeconds)
            {
                _travel = 0f;
            }
            if (pixels <= 0f)
            {
                return;
            }
            _travel += pixels;
            _movedAt = now;
            if (_travel >= TravelPixels)
            {
                _until = now + HoldSeconds;
            }
        }

        public void Click(float now)
        {
            _until = now + HoldSeconds;
        }

        public void Drop()
        {
            _travel = 0f;
            _until = float.NegativeInfinity;
        }
    }
}
