using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public readonly struct AcceptAbove : ISpatialFilter
    {
        private readonly float _minY;

        public AcceptAbove(float minY)
        {
            _minY = minY;
        }

        public bool Accept(int index, Vector2 position)
        {
            return position.y >= _minY;
        }
    }
}
