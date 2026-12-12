namespace Prototype
{
    public readonly struct RecruitStats
    {
        public readonly float MaxHealth;
        public readonly float Speed;
        public readonly float Damage;
        public readonly float Range;
        public readonly float Cooldown;
        public readonly float Area;

        public RecruitStats(float maxHealth, float speed, float damage, float range, float cooldown, float area = 0f)
        {
            MaxHealth = maxHealth;
            Speed = speed;
            Damage = damage;
            Range = range;
            Cooldown = cooldown;
            Area = area;
        }

        public float PerSecond => Damage / Cooldown;

        public static RecruitStats For(RecruitKind kind)
        {
            switch (kind)
            {
                case RecruitKind.Melee:
                    return new RecruitStats(14f, 6.5f, 2.5f, 0.9f, 0.45f);
                case RecruitKind.Ranged:
                    return new RecruitStats(6f, 5.5f, 3f, 5.5f, 0.9f);
                case RecruitKind.Lantern:
                    return new RecruitStats(16f, 5.8f, 2f, 1f, 0.9f, 1.3f);
                default:
                    return new RecruitStats(12f, 5.2f, 0.8f, 2.6f, 0.6f);
            }
        }
    }
}
