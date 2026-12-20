namespace TechDemo
{
    public static class DemoPaths
    {
        public const int Renderer3DIndex = 1;

        public const string Characters = "TechDemo/Characters/";
        public const string Materials = "TechDemo/Materials/";
        public const string Fx = "TechDemo/Fx/";
        public const string Decals = "TechDemo/Decals/";
        public const string Anim = "TechDemo/Anim/";
        public const string Portraits = "TechDemo/Portraits/";

        public const string CardMaterial = Materials + "Card";
        public const string StoneMaterial = Materials + "Stone";
        public const string CobbleMaterial = Materials + "Cobble";
        public const string WoodMaterial = Materials + "Wood";
        public const string IronMaterial = Materials + "Iron";
        public const string DirtMaterial = Materials + "Dirt";
        public const string BannerMaterial = Materials + "Banner";
        public const string RustGroundMaterial = Materials + "RustGround";
        public const string FxAdditiveMaterial = Materials + "FxAdditive";
        public const string FxAlphaMaterial = Materials + "FxAlpha";
        public const string ThreatScorchMaterial = Materials + "ThreatScorch";

        public const string DecalCorpses = Decals + "corpses";
        public const string DecalDeadTemplar = Decals + "deadtemplar";
        public const string DecalBones = Decals + "bones";

        public static string Portrait(UnitKind kind)
        {
            return Portraits + CharacterTexture(kind).Substring(Characters.Length);
        }

        public static string CharacterTexture(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Commander:
                    return Characters + "commander";
                case UnitKind.Wolf:
                    return Characters + "wolf";
                case UnitKind.Templar:
                    return Characters + "templar";
                case UnitKind.Crossbowman:
                    return Characters + "crossbowman";
                case UnitKind.Chaplain:
                    return Characters + "chaplain";
                case UnitKind.Enferrujado:
                    return Characters + "enferrujado";
                case UnitKind.CaoDeFerro:
                    return Characters + "caodeferro";
                case UnitKind.Bigorna:
                    return Characters + "bigorna";
                case UnitKind.Aldeao:
                    return Characters + "aldeao";
                case UnitKind.Aldea:
                    return Characters + "aldea";
                case UnitKind.Faminto:
                    return Characters + "faminto";
                default:
                    return Characters + "fundidor";
            }
        }

        public static string AnimClip(UnitKind kind, string clip)
        {
            return Anim + CharacterTexture(kind).Substring(Characters.Length) + "_" + clip;
        }
    }
}
