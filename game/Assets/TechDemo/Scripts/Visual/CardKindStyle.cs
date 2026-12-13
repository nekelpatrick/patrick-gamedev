using UnityEngine;

namespace TechDemo
{
    public readonly struct CardKindStyle
    {
        public readonly float Height;
        public readonly float Stride;
        public readonly float Bob;
        public readonly float Hop;
        public readonly float Sway;
        public readonly float Lean;
        public readonly float Squash;
        public readonly float Breath;
        public readonly float AttackPace;
        public readonly float Mass;
        public readonly float GlowFloor;
        public readonly bool Rust;
        public readonly Color Fallback;

        public CardKindStyle(float height, float stride, float bob, float hop, float sway, float lean, float squash, float breath, float attackPace, float mass, float glowFloor, bool rust, Color fallback)
        {
            Height = height;
            Stride = stride;
            Bob = bob;
            Hop = hop;
            Sway = sway;
            Lean = lean;
            Squash = squash;
            Breath = breath;
            AttackPace = attackPace;
            Mass = mass;
            GlowFloor = glowFloor;
            Rust = rust;
            Fallback = fallback;
        }

        public static CardKindStyle For(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Commander:
                    return new CardKindStyle(2.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 0.3f, false, new Color(0.84f, 0.81f, 0.74f));
                case UnitKind.Wolf:
                    return new CardKindStyle(2.9f, 1.3f, 1.25f, 1.7f, 1.2f, 1.35f, 1.25f, 1.4f, 0.8f, 1.6f, 0.25f, false, new Color(0.42f, 0.40f, 0.38f));
                case UnitKind.Templar:
                    return new CardKindStyle(2.05f, 1.0f, 0.85f, 0.8f, 0.8f, 0.9f, 1.0f, 0.9f, 1.05f, 1.1f, 0.3f, false, new Color(0.86f, 0.84f, 0.78f));
                case UnitKind.Crossbowman:
                    return new CardKindStyle(1.9f, 0.95f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 0.9f, 0.9f, 0.3f, false, new Color(0.58f, 0.52f, 0.43f));
                case UnitKind.Chaplain:
                    return new CardKindStyle(1.9f, 0.9f, 0.8f, 0.7f, 0.9f, 0.8f, 0.9f, 1.15f, 1.1f, 0.9f, 0.3f, false, new Color(0.34f, 0.25f, 0.18f));
                case UnitKind.Enferrujado:
                    return new CardKindStyle(1.85f, 0.85f, 1.2f, 0.9f, 2.2f, 1.3f, 1.1f, 1.25f, 1.0f, 0.9f, 0.15f, true, new Color(0.44f, 0.22f, 0.12f));
                case UnitKind.CaoDeFerro:
                    return new CardKindStyle(1.25f, 2.8f, 1.3f, 2.4f, 0.6f, 1.4f, 1.2f, 1.5f, 0.75f, 0.7f, 0.15f, true, new Color(0.40f, 0.21f, 0.12f));
                case UnitKind.Bigorna:
                    return new CardKindStyle(3.0f, 1.0f, 0.6f, 0.25f, 0.7f, 0.55f, 1.9f, 0.8f, 1.6f, 2.6f, 0.15f, true, new Color(0.30f, 0.17f, 0.10f));
                case UnitKind.Aldeao:
                    return new CardKindStyle(1.75f, 0.95f, 0.9f, 0.55f, 1.1f, 1.1f, 1.0f, 1.45f, 1.2f, 0.85f, 0.3f, false, new Color(0.46f, 0.38f, 0.28f));
                case UnitKind.Aldea:
                    return new CardKindStyle(1.65f, 0.9f, 0.85f, 0.45f, 1.15f, 1.0f, 1.0f, 1.55f, 1.25f, 0.75f, 0.3f, false, new Color(0.42f, 0.33f, 0.24f));
                case UnitKind.Faminto:
                    return new CardKindStyle(1.8f, 0.72f, 0.75f, 0.2f, 1.7f, 0.7f, 1.15f, 0.6f, 1.35f, 0.8f, 0f, true, new Color(0.38f, 0.30f, 0.24f));
                case UnitKind.Sobrevivente:
                    return new CardKindStyle(1.75f, 0.9f, 0.85f, 0.45f, 1.0f, 1.0f, 1.0f, 1.5f, 1.2f, 0.85f, 0.3f, false, new Color(0.50f, 0.48f, 0.45f));
                default:
                    return new CardKindStyle(2.0f, 0.95f, 0.9f, 0.6f, 1.0f, 0.8f, 1.3f, 1.0f, 1.3f, 1.2f, 0.15f, true, new Color(0.42f, 0.20f, 0.10f));
            }
        }
    }
}
