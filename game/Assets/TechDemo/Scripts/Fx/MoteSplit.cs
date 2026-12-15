namespace TechDemo
{
    public static class MoteSplit
    {
        public const int MaxMotes = 8;

        public static int Motes(int count)
        {
            return count < MaxMotes ? count : MaxMotes;
        }

        public static int Share(int count, int motes, int index)
        {
            var each = count / motes;
            return index < count - each * motes ? each + 1 : each;
        }
    }
}