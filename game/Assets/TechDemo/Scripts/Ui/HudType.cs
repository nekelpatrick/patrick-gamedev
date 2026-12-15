using UnityEngine;

namespace TechDemo
{
    internal static class HudType
    {
        public const int Small = 16;
        public const int Body = 20;
        public const int Head = 28;
        public const int Display = 72;
        public const string RegularPath = "TechDemo/Fonts/Inter-Regular";
        public const string BoldPath = "TechDemo/Fonts/Inter-SemiBold";

        public static Font Load(string path)
        {
            var font = Resources.Load<Font>(path);
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
