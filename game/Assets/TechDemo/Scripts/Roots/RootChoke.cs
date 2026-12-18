using UnityEngine;

namespace TechDemo
{
    public readonly struct RootChoke
    {
        public RootChoke(int region, Vector2 center, Vector2 along, float gap, float armA, float armB)
        {
            Region = region;
            Center = center;
            Along = along;
            Gap = gap;
            ArmA = armA;
            ArmB = armB;
        }

        public int Region { get; }

        public Vector2 Center { get; }

        public Vector2 Along { get; }

        public float Gap { get; }

        public float ArmA { get; }

        public float ArmB { get; }

        public static Vector2 ArmDirection(Vector2 along, int side)
        {
            var across = new Vector2(-along.y, along.x) * (side == 0 ? -1f : 1f);
            return (across * 0.96f - along * 0.28f).normalized;
        }

        public Vector2 Side => new Vector2(-Along.y, Along.x);

        public Vector2 Pocket => Center - Along * 3.2f;

        public void ArmEnds(int side, out Vector2 inner, out Vector2 outer)
        {
            var sign = side == 0 ? -1f : 1f;
            var across = Side * sign;
            inner = Center + across * (Gap * 0.5f);
            outer = inner + ArmDirection(Along, side) * (side == 0 ? ArmA : ArmB);
        }
    }
}
