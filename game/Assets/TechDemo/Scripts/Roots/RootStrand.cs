namespace TechDemo
{
    public struct RootStrand
    {
        public const byte Trunk = 0;
        public const byte Branch = 1;
        public const byte Twig = 2;
        public const byte Climb = 3;
        public const byte Wall = 4;

        public int First;
        public int Count;
        public int Region;
        public byte Kind;

        public RootStrand(int first, int count, int region, byte kind)
        {
            First = first;
            Count = count;
            Region = region;
            Kind = kind;
        }

        public int Sides => Kind == Trunk || Kind == Wall ? 7 : (Kind == Branch || Kind == Climb ? 5 : 4);
    }
}
