using UnityEngine;

namespace TechDemo
{
    public readonly struct HitTones
    {
        public readonly Color FlashHot;
        public readonly Color FlashCool;
        public readonly Color SparkHot;
        public readonly Color SparkCool;
        public readonly Color SparkMiddle;
        public readonly Color SparkEnd;
        public readonly Color MoteHot;
        public readonly Color MoteCool;
        public readonly Color MoteMiddle;
        public readonly Color MoteEnd;
        public readonly Color EmberHot;
        public readonly Color EmberCool;
        public readonly Color EmberMiddle;
        public readonly Color EmberEnd;
        public readonly Color DeathFlashHot;
        public readonly Color DeathFlashCool;
        public readonly Color DeathLight;

        private HitTones(Color flashHot, Color flashCool, Color sparkHot, Color sparkCool, Color sparkMiddle, Color sparkEnd, Color moteHot, Color moteCool, Color moteMiddle, Color moteEnd, Color emberHot, Color emberCool, Color emberMiddle, Color emberEnd, Color deathFlashHot, Color deathFlashCool, Color deathLight)
        {
            FlashHot = flashHot;
            FlashCool = flashCool;
            SparkHot = sparkHot;
            SparkCool = sparkCool;
            SparkMiddle = sparkMiddle;
            SparkEnd = sparkEnd;
            MoteHot = moteHot;
            MoteCool = moteCool;
            MoteMiddle = moteMiddle;
            MoteEnd = moteEnd;
            EmberHot = emberHot;
            EmberCool = emberCool;
            EmberMiddle = emberMiddle;
            EmberEnd = emberEnd;
            DeathFlashHot = deathFlashHot;
            DeathFlashCool = deathFlashCool;
            DeathLight = deathLight;
        }

        public static HitTones For(bool night)
        {
            if (night)
            {
                return new HitTones(
                    FxPalette.Bone, FxPalette.BoneDim,
                    FxPalette.Bone, FxPalette.BoneDim, FxPalette.Bone, FxPalette.AshDark,
                    FxPalette.Bone, FxPalette.BoneDim, FxPalette.BoneDim, FxPalette.AshDark,
                    FxPalette.Bone, FxPalette.BoneDim, FxPalette.BoneDim, FxPalette.AshDark,
                    FxPalette.Bone, FxPalette.BoneDim,
                    FxPalette.LightBone);
            }
            return new HitTones(
                FxPalette.WarmWhite, FxPalette.GoldPale,
                FxPalette.WarmWhite, FxPalette.GoldPale, FxPalette.Gold, FxPalette.EmberDeep,
                FxPalette.GoldPale, FxPalette.Gold, FxPalette.Gold, FxPalette.Ember,
                FxPalette.SlagHot, FxPalette.Ember, FxPalette.Ember, FxPalette.EmberDeep,
                FxPalette.Slag, FxPalette.Ember,
                FxPalette.LightEmber);
        }

        public static bool HasNightVariant(VfxKind kind)
        {
            return kind == VfxKind.HitSpark || kind == VfxKind.DeathBurst;
        }
    }
}
