using UnityEngine;

namespace TechDemo
{
    public readonly struct CardKindTraits
    {
        public readonly CardGait Gait;
        public readonly float Hunch;
        public readonly float LungeReach;
        public readonly float LungeSnap;
        public readonly float NightGlow;
        public readonly float GlowCut;
        public readonly bool Embers;
        public readonly bool Varied;
        public readonly Color TintA;
        public readonly Color TintB;
        public readonly float TintValue;
        public readonly float FearRadius;
        public readonly float DeathDust;

        private CardKindTraits(CardGait gait, float hunch, float lungeReach, float lungeSnap, float nightGlow, float glowCut, bool embers, bool varied, Color tintA, Color tintB, float tintValue, float fearRadius, float deathDust)
        {
            Gait = gait;
            Hunch = hunch;
            LungeReach = lungeReach;
            LungeSnap = lungeSnap;
            NightGlow = nightGlow;
            GlowCut = glowCut;
            Embers = embers;
            Varied = varied;
            TintA = tintA;
            TintB = tintB;
            TintValue = tintValue;
            FearRadius = fearRadius;
            DeathDust = deathDust;
        }

        public static bool DarkFlash(UnitKind kind)
        {
            return kind == UnitKind.Aldeao || kind == UnitKind.Aldea || kind == UnitKind.Chaplain;
        }

        public static bool EmberEyes(UnitKind kind)
        {
            return kind == UnitKind.Enferrujado || kind == UnitKind.Fundidor || kind == UnitKind.Bigorna || kind == UnitKind.CaoDeFerro;
        }

        public static float BodyLift(UnitKind kind)
        {
            return EmberEyes(kind) ? 1.83f : 1f;
        }

        public static Color BodyTint(UnitKind kind)
        {
            return EmberEyes(kind) ? new Color(0.94f, 1f, 1.06f, 1f) : Color.white;
        }

        public static bool Upright(UnitKind kind)
        {
            return kind == UnitKind.CaoDeFerro;
        }

        public static ModelProp HeldProp(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Commander:
                    return ModelProp.Sword;
                case UnitKind.Chaplain:
                    return ModelProp.Lantern;
                case UnitKind.Templar:
                    return ModelProp.Spear;
                case UnitKind.Crossbowman:
                    return ModelProp.Crossbow;
                case UnitKind.Aldeao:
                    return ModelProp.Pitchfork;
                case UnitKind.Aldea:
                    return ModelProp.Bucket;
                case UnitKind.Fundidor:
                    return ModelProp.Ladle;
                case UnitKind.Bigorna:
                    return ModelProp.Maul;
                default:
                    return ModelProp.None;
            }
        }

        public static ModelProp ArmProp(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Templar:
                    return ModelProp.Shield;
                case UnitKind.Aldea:
                    return ModelProp.Firewood;
                default:
                    return ModelProp.None;
            }
        }

        public static CardKindTraits For(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Aldeao:
                    return new CardKindTraits(CardGait.Wary, 2.5f, 0.9f, 1f, 0f, 0f, false, true, new Color(0.86f, 0.79f, 0.66f), new Color(1.02f, 0.95f, 0.82f), 0.08f, 7.5f, 0f);
                case UnitKind.Aldea:
                    return new CardKindTraits(CardGait.Wary, 3f, 0.8f, 1f, 0f, 0f, false, true, new Color(0.88f, 0.8f, 0.68f), new Color(1.03f, 0.95f, 0.83f), 0.08f, 7.5f, 0f);
                case UnitKind.Faminto:
                    return new CardKindTraits(CardGait.Shamble, 4f, 1.9f, 0.45f, 1.1f, 0.45f, true, true, new Color(0.86f, 0.89f, 0.86f), new Color(0.98f, 0.94f, 0.87f), 0.1f, 0f, 0.9f);
                default:
                    return new CardKindTraits(CardGait.Steady, 0f, 1f, 1f, 0f, 0.7f, true, false, Color.white, Color.white, 0f, 0f, 0f);
            }
        }
    }
}
