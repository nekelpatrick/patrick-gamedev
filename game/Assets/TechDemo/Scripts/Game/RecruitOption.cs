namespace TechDemo
{
    public readonly struct RecruitOption
    {
        public RecruitOption(UnitKind kind, float health, float damage, float reach)
        {
            Kind = kind;
            Health = health;
            Damage = damage;
            Reach = reach;
        }

        public UnitKind Kind { get; }

        public float Health { get; }

        public float Damage { get; }

        public float Reach { get; }
    }
}
