namespace TechDemo
{
    public static class CardOutline
    {
        public const string MaterialPath = DemoPaths.Materials + "CardOutline";

        public static bool Marks(UnitKind kind)
        {
            return kind == UnitKind.Commander || kind == UnitKind.Wolf;
        }
    }
}
