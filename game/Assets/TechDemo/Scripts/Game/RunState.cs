namespace TechDemo
{
    public readonly struct RunState
    {
        public RunState(bool over, bool won, int falls, int fallsAllowed, float seconds, int kills, int menLost)
        {
            Over = over;
            Won = won;
            Falls = falls;
            FallsAllowed = fallsAllowed;
            Seconds = seconds;
            Kills = kills;
            MenLost = menLost;
        }

        public bool Over { get; }

        public bool Won { get; }

        public int Falls { get; }

        public int FallsAllowed { get; }

        public float Seconds { get; }

        public int Kills { get; }

        public int MenLost { get; }
    }
}
