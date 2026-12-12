using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class Steering2D
    {
        private const float ReverseDot = -0.9f;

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
                    away = Apart(self, other);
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

        public static Vector2 Separation<TFilter>(SpatialHash2D hash, int self, Vector2 position, float radius, float mass, float[] radii, float[] masses, float maxRadius, int[] buffer, ref TFilter filter) where TFilter : struct, ISpatialFilter
        {
            var selfRadius = radius > 0f ? radius : 0f;
            var found = hash.Query(position, selfRadius + (maxRadius > 0f ? maxRadius : 0f), buffer);
            var selfMass = Mathf.Max(0f, mass);
            var push = Vector2.zero;
            for (var i = 0; i < found; i++)
            {
                var other = buffer[i];
                if (other == self)
                {
                    continue;
                }
                var otherPosition = hash.PositionOf(other);
                if (!filter.Accept(other, otherPosition))
                {
                    continue;
                }
                var otherRadius = radii[other];
                var want = selfRadius + (otherRadius > 0f ? otherRadius : 0f);
                var away = position - otherPosition;
                var sqr = away.sqrMagnitude;
                if (sqr >= want * want)
                {
                    continue;
                }
                var distance = Mathf.Sqrt(sqr);
                if (distance < 0.0001f)
                {
                    away = Apart(self, other);
                    distance = 0f;
                }
                else
                {
                    away /= distance;
                }
                push += away * ((want - distance) * Share(selfMass, Mathf.Max(0f, masses[other])));
            }
            return push;
        }

        public static float ArriveSpeed(float distance, float maxSpeed, float stopDistance, float slowDistance, float minShare)
        {
            if (!(distance > stopDistance))
            {
                return 0f;
            }
            var share = slowDistance > 0f ? Mathf.Clamp01((distance - stopDistance) / slowDistance) : 1f;
            return maxSpeed * Mathf.Max(Mathf.Clamp01(minShare), share);
        }

        public static Vector2 Turn(Vector2 facing, Vector2 toward, float rate, float deltaTime)
        {
            var sqr = toward.sqrMagnitude;
            if (!(sqr >= 0.0001f) || !(rate > 0f) || !(deltaTime > 0f))
            {
                return facing;
            }
            var wanted = toward / Mathf.Sqrt(sqr);
            var facingSqr = facing.sqrMagnitude;
            if (!(facingSqr >= 0.0001f))
            {
                return wanted;
            }
            var current = facing / Mathf.Sqrt(facingSqr);
            var dot = Vector2.Dot(current, wanted);
            if (dot < ReverseDot)
            {
                return wanted;
            }
            var cross = current.x * wanted.y - current.y * wanted.x;
            var angle = Mathf.Atan2(cross, dot) * (1f - Mathf.Exp(-rate * deltaTime));
            var cos = Mathf.Cos(angle);
            var sin = Mathf.Sin(angle);
            return new Vector2(current.x * cos - current.y * sin, current.x * sin + current.y * cos);
        }

        public static Vector2 Confine(Vector2 position, Vector2 min, Vector2 max, ref Vector2 velocity)
        {
            var low = Vector2.Min(min, max);
            var high = Vector2.Max(min, max);
            if (position.x < low.x || position.x > high.x)
            {
                position.x = Mathf.Clamp(position.x, low.x, high.x);
                velocity.x = 0f;
            }
            if (position.y < low.y || position.y > high.y)
            {
                position.y = Mathf.Clamp(position.y, low.y, high.y);
                velocity.y = 0f;
            }
            return position;
        }

        private static float Share(float selfMass, float otherMass)
        {
            if (float.IsPositiveInfinity(otherMass))
            {
                return float.IsPositiveInfinity(selfMass) ? 0.5f : 1f;
            }
            var total = selfMass + otherMass;
            return total > 0f ? otherMass / total : 0.5f;
        }

        private static Vector2 Apart(int self, int other)
        {
            var angle = Mathf.Min(self, other) * 2.39996f + Mathf.Max(self, other) * 0.7548f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (self < other ? 1f : -1f);
        }
    }
}
