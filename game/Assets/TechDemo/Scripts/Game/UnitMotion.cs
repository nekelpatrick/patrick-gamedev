using UnityEngine;

namespace TechDemo
{
    internal static class UnitMotion
    {
        public const float Acceleration = 28f;
        private const float TurnRate = 12f;
        private const float ArriveBand = 1.2f;

        public static void Approach(Roster roster, Unit unit, Vector2 point, float speed, float stopDistance, float deltaTime)
        {
            var via = roster.Detour(unit.Position, point);
            if (via != point)
            {
                point = via;
                stopDistance = 0f;
            }
            var offset = point - unit.Position;
            var distance = offset.magnitude;
            if (distance <= stopDistance || distance < 0.0001f)
            {
                Brake(unit, deltaTime);
                return;
            }
            var direction = roster.Steer(unit.Position, offset / distance, unit.Radius);
            var arrive = Mathf.Clamp01((distance - stopDistance) / ArriveBand);
            var wanted = direction * (speed * Mathf.Max(0.3f, arrive));
            unit.Move = Vector2.MoveTowards(unit.Move, wanted, Acceleration * deltaTime);
            Turn(unit, direction, deltaTime);
        }

        public static void Walk(Roster roster, Unit unit, Vector2 direction, float speed, float deltaTime, bool face)
        {
            if (direction.sqrMagnitude < 0.0001f)
            {
                Brake(unit, deltaTime);
                return;
            }
            var steered = roster.Steer(unit.Position, direction.normalized, unit.Radius);
            unit.Move = Vector2.MoveTowards(unit.Move, steered * speed, Acceleration * deltaTime);
            if (face)
            {
                Turn(unit, steered, deltaTime);
            }
        }

        public static void Brake(Unit unit, float deltaTime)
        {
            unit.Move = Vector2.MoveTowards(unit.Move, Vector2.zero, Acceleration * 1.5f * deltaTime);
        }

        public static void Turn(Unit unit, Vector2 direction, float deltaTime)
        {
            var sqr = direction.sqrMagnitude;
            if (sqr < 0.0001f)
            {
                return;
            }
            var wanted = direction / Mathf.Sqrt(sqr);
            if (Vector2.Dot(unit.Facing, wanted) < -0.9f)
            {
                unit.Facing = wanted;
                return;
            }
            var blended = Vector2.Lerp(unit.Facing, wanted, Mathf.Min(1f, TurnRate * deltaTime));
            unit.Facing = blended.sqrMagnitude > 0.0001f ? blended.normalized : wanted;
        }

        public static void FaceNow(Unit unit, Vector2 point)
        {
            var offset = point - unit.Position;
            if (offset.sqrMagnitude > 0.0004f)
            {
                unit.Facing = offset.normalized;
            }
        }
    }
}
