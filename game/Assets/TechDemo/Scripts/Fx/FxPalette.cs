using UnityEngine;

namespace TechDemo
{
    internal static class FxPalette
    {
        public static readonly Color Gold = new Color(1f, 0.76f, 0.34f);
        public static readonly Color GoldPale = new Color(1f, 0.9f, 0.62f);
        public static readonly Color WarmWhite = new Color(1f, 0.95f, 0.84f);
        public static readonly Color SlagHot = new Color(1f, 0.86f, 0.52f);
        public static readonly Color Slag = new Color(1f, 0.56f, 0.16f);
        public static readonly Color Ember = new Color(1f, 0.44f, 0.11f);
        public static readonly Color EmberDeep = new Color(0.72f, 0.14f, 0.04f);
        public static readonly Color Rot = new Color(0.15f, 0.06f, 0.05f);
        public static readonly Color RotDark = new Color(0.07f, 0.035f, 0.03f);
        public static readonly Color Soot = new Color(0.06f, 0.05f, 0.05f);
        public static readonly Color Stone = new Color(0.2f, 0.165f, 0.14f);
        public static readonly Color Blood = new Color(0.33f, 0.02f, 0.02f);
        public static readonly Color BloodDark = new Color(0.16f, 0.01f, 0.01f);
        public static readonly Color Dust = new Color(0.24f, 0.19f, 0.155f);
        public static readonly Color DustDark = new Color(0.15f, 0.12f, 0.1f);
        public static readonly Color Char = new Color(0.12f, 0.1f, 0.088f);
        public static readonly Color CharDark = new Color(0.07f, 0.058f, 0.05f);
        public static readonly Color Bone = new Color(0.94f, 0.91f, 0.84f);
        public static readonly Color BoneDim = new Color(0.72f, 0.7f, 0.66f);
        public static readonly Color LightBone = new Color(0.9f, 0.89f, 0.85f);
        public static readonly Color BoneGrey = new Color(0.6f, 0.59f, 0.56f);
        public static readonly Color BoneGreyDark = new Color(0.4f, 0.395f, 0.38f);
        public static readonly Color WolfRed = new Color(0.82f, 0.09f, 0.04f);
        public static readonly Color Sac = new Color(0.478f, 0.431f, 0.365f);
        public static readonly Color Slime = new Color(0.06f, 0.05f, 0.042f);
        public static readonly Color MoteDay = new Color(1f, 0.8f, 0.52f);
        public static readonly Color MoteNight = new Color(0.62f, 0.68f, 0.78f);
        public static readonly Color Firefly = new Color(1f, 0.72f, 0.3f);
        public static readonly Color LightGold = new Color(1f, 0.8f, 0.48f);
        public static readonly Color LightEmber = new Color(1f, 0.5f, 0.2f);
        public static readonly Color LightWolf = new Color(1f, 0.32f, 0.1f);
        public static readonly Color MurkBrown = new Color(0.155f, 0.13f, 0.112f);
        public static readonly Color MurkDeep = new Color(0.088f, 0.075f, 0.066f);
        public static readonly Color Spore = new Color(0.1f, 0.088f, 0.08f);
        public static readonly Color Cinder = new Color(1f, 0.42f, 0.12f);
        public static readonly Color Seed = new Color(1f, 0.9f, 0.68f);
        public static readonly Color MistDay = new Color(0.18f, 0.149f, 0.125f);
        public static readonly Color MistNight = new Color(0.118f, 0.098f, 0.082f);
        public static readonly Color CleanseFire = new Color(1f, 0.72f, 0.3f);
        public static readonly Color CleanseFireCool = new Color(0.86f, 0.36f, 0.14f);
        public static readonly Color Iron = new Color(0.16f, 0.13f, 0.12f);
        public static readonly Color ThornDust = new Color(0.13f, 0.1f, 0.085f);
        public static readonly Color GraveDust = new Color(0.24f, 0.19f, 0.155f);

        public static Color Alpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }
    }
}
