using UnityEngine;

namespace TechDemo
{
    public readonly struct CardCharStyle
    {
        public CardCharStyle(float delay, float seconds, float smearSeconds, float rimBand, float scorchShare, Color charColor, Color heat, Color rim, Color ash, float flakes, float ashPuffs, float embers)
        {
            Delay = delay;
            Seconds = seconds;
            SmearSeconds = smearSeconds;
            RimBand = rimBand;
            ScorchShare = scorchShare;
            CharColor = charColor;
            Heat = heat;
            Rim = rim;
            Ash = ash;
            Flakes = flakes;
            AshPuffs = ashPuffs;
            Embers = embers;
        }

        public float Delay { get; }

        public float Seconds { get; }

        public float SmearSeconds { get; }

        public float RimBand { get; }

        public float ScorchShare { get; }

        public Color CharColor { get; }

        public Color Heat { get; }

        public Color Rim { get; }

        public Color Ash { get; }

        public float Flakes { get; }

        public float AshPuffs { get; }

        public float Embers { get; }

        public float CrumbleSeconds => Delay + Seconds;
    }
}
