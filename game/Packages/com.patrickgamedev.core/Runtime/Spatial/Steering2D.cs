using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class Steering2D
    {
        public static Vector2 Separation(SpatialHash2D hash, int self, Vector2 position, float spacing, int[] buffer)
        {
            var found = hash.Query(position, spacing, buffer);
            var correction = Vector2.zero;
            for (var i = 0; i < found; i++)
            {
                var other = buffer[i];
                if (other == self)
                {
                    continue;
                }
                var away = position - hash.PositionOf(other);
                var distance = away.magnitude;
                if (distance < 0.0001f)
                {
                    var angle = Mathf.Min(self, other) * 2.39996f + Mathf.Max(self, other) * 0.7548f;
                    away = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (self < other ? 1f : -1f);
                    distance = 0f;
                }
                else
                {
                    away /= distance;
                }
                correction += away * ((spacing - distance) * 0.5f);
            }
            return correction;
        }
    }
}
