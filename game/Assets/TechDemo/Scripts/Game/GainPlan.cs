namespace TechDemo
{
    public static class GainPlan
    {
        public const int FirstLevel = 3;
        public const float ReachStep = 0.3f;
        public const float DashStep = 0.08f;
        public const float DashFloor = 0.15f;
        public const float VigorStep = 25f;

        private static readonly CommanderGain[] Opening = { CommanderGain.Reach, CommanderGain.Dash, CommanderGain.Strike, CommanderGain.Vigor };
        private static readonly CommanderGain[] Cycle = { CommanderGain.Reach, CommanderGain.Dash, CommanderGain.Vigor };

        public static CommanderGain ForLevel(int level)
        {
            var index = level - FirstLevel;
            if (index < 0)
            {
                return CommanderGain.None;
            }
            if (index < Opening.Length)
            {
                return Opening[index];
            }
            return Cycle[(index - Opening.Length) % Cycle.Length];
        }

        public static int OldestPending(int level, int pending)
        {
            return pending > 1 ? level - pending + 1 : level;
        }

        public static float DashCooldown(float baseCooldown, int dashGains)
        {
            var cooldown = baseCooldown - DashStep * dashGains;
            return cooldown > DashFloor ? cooldown : DashFloor;
        }
    }
}
