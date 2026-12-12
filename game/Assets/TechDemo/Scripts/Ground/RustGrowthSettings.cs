namespace TechDemo
{
    public struct RustGrowthSettings
    {
        public int Seed;
        public float InitialSpeed;
        public float Slowdown;
        public float BurstSeconds;
        public float RampSeconds;
        public float MatureSeconds;
        public float VeinBoost;
        public float RootSpeed;
        public float RegrowDelay;
        public float BurnSeconds;

        public static RustGrowthSettings Default => new RustGrowthSettings
        {
            Seed = 1931,
            InitialSpeed = 0.3f,
            Slowdown = 1.2f,
            BurstSeconds = 2.2f,
            RampSeconds = 1.6f,
            MatureSeconds = 24f,
            VeinBoost = 2.2f,
            RootSpeed = 3.2f,
            RegrowDelay = 7f,
            BurnSeconds = 22f
        };
    }
}
