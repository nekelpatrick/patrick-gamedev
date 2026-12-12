namespace TechDemo
{
    public struct RustGrowthSettings
    {
        public int Seed;
        public float RegrowDelay;
        public float GrowSeconds;
        public float LaneSpeed;
        public float FieldSpeed;
        public float YouthSeconds;
        public float BurnSeconds;
        public float CleanseBurnSeconds;
        public float GreenSeconds;

        public static RustGrowthSettings Default => new RustGrowthSettings
        {
            Seed = 1931,
            RegrowDelay = 5f,
            GrowSeconds = 2.8f,
            LaneSpeed = 1.5f,
            FieldSpeed = 0.25f,
            YouthSeconds = 7f,
            BurnSeconds = 22f,
            CleanseBurnSeconds = 5f,
            GreenSeconds = 3.2f
        };
    }
}
