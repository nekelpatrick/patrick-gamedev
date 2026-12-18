namespace TechDemo
{
    public static class DrawOrder
    {
        public const int AlphaTest = 2450;
        public const int Scorch = AlphaTest + 5;
        public const int Units = AlphaTest + 10;
        public const int LastOpaque = 2500;

        public static int UnitQueue(int queue)
        {
            return queue <= LastOpaque ? Units : queue;
        }
    }
}
