using PatrickGamedev.Core;
using UnityEngine;

namespace Prototype
{
    public struct LightFilter : ISpatialFilter
    {
        private Vector2 _cart;
        private float _cartRadius;
        private Vector2 _atalaia;
        private float _atalaiaRadius;

        public void Set(Vector2 cart, float cartRadius, Vector2 atalaia, float atalaiaRadius)
        {
            _cart = cart;
            _cartRadius = cartRadius;
            _atalaia = atalaia;
            _atalaiaRadius = atalaiaRadius;
        }

        public bool Accept(int index, Vector2 position)
        {
            return Contains(position, 0f);
        }

        public bool Contains(Vector2 position, float margin)
        {
            return Within(position, _cart, _cartRadius, margin) || Within(position, _atalaia, _atalaiaRadius, margin);
        }

        private static bool Within(Vector2 position, Vector2 center, float radius, float margin)
        {
            if (radius <= 0f)
            {
                return false;
            }
            var reach = radius + margin;
            return (position - center).sqrMagnitude <= reach * reach;
        }
    }
}
