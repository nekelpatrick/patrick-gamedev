using System.Globalization;

namespace TechDemo
{
    internal static class NumberText
    {
        private const int Size = 4096;
        private const string Overflow = "4095+";
        private const int FallSlots = 10;

        private static readonly string[] Plain = new string[Size];
        private static readonly string[] Levels = new string[128];
        private static readonly string[] ChoiceTitles = new string[128];
        private static readonly string[] HowlWaits = new string[32];
        private static readonly string[] CleanShares = new string[101];
        private static readonly string[] Distances = new string[1000];
        private static readonly string[] FallCounts = new string[FallSlots * FallSlots];
        private static bool _ready;

        public static void Warm()
        {
            if (_ready)
            {
                return;
            }
            _ready = true;
            var culture = CultureInfo.InvariantCulture;
            for (var i = 0; i < Size; i++)
            {
                Plain[i] = i.ToString(culture);
            }
            for (var i = 0; i < Levels.Length; i++)
            {
                Levels[i] = string.Format(culture, GameText.LevelFormat, i);
                ChoiceTitles[i] = string.Format(culture, GameText.ChoiceTitleFormat, i);
            }
            for (var i = 0; i < HowlWaits.Length; i++)
            {
                HowlWaits[i] = string.Format(culture, GameText.HowlWaitFormat, i);
            }
            for (var i = 0; i < CleanShares.Length; i++)
            {
                CleanShares[i] = string.Format(culture, GameText.CleanLandFormat, i);
            }
            for (var i = 0; i < Distances.Length; i++)
            {
                Distances[i] = string.Format(culture, GameText.MetresFormat, i);
            }
            for (var i = 0; i < FallCounts.Length; i++)
            {
                FallCounts[i] = string.Format(culture, GameText.FallsFormat, i % FallSlots, i / FallSlots);
            }
        }

        public static string Metres(int metres)
        {
            return Distances[Clamp(metres, Distances.Length)];
        }

        public static string Falls(int falls, int allowed)
        {
            return FallCounts[Clamp(allowed, FallSlots) * FallSlots + Clamp(falls, FallSlots)];
        }

        public static string Of(int value)
        {
            if (value < 0)
            {
                return Plain[0];
            }
            return value < Size ? Plain[value] : Overflow;
        }

        public static string Level(int level)
        {
            return Levels[Clamp(level, Levels.Length)];
        }

        public static string ChoiceTitle(int level)
        {
            return ChoiceTitles[Clamp(level, ChoiceTitles.Length)];
        }

        public static string HowlWait(int seconds)
        {
            return HowlWaits[Clamp(seconds, HowlWaits.Length)];
        }

        public static string CleanLand(int percent)
        {
            return CleanShares[Clamp(percent, CleanShares.Length)];
        }

        private static int Clamp(int value, int length)
        {
            if (value < 0)
            {
                return 0;
            }
            return value >= length ? length - 1 : value;
        }
    }
}
