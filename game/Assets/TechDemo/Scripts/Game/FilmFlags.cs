using System;
using System.Globalization;
using PatrickGamedev.Core;

namespace TechDemo
{
    public readonly struct FilmFlags
    {
        public const string FocusFlag = "-focus";
        public const string NoDepthOfFieldFlag = "-nodof";
        public const string AutoRecruitFlag = "-autorecruit";
        public const string StandInFlag = "-standin";
        public const string NoSpawnFlag = "-nospawn";
        public const float StandInGap = 2.5f;
        public const int NoFocus = -1;

        private static readonly string[] RegionKeys = { "campos", "aldeia", "abadia" };
        private static FilmFlags _current;
        private static bool _read;

        public FilmFlags(int focusRegion, bool noDepthOfField, bool autoRecruit)
            : this(focusRegion, noDepthOfField, autoRecruit, false)
        {
        }

        public FilmFlags(int focusRegion, bool noDepthOfField, bool autoRecruit, bool standIn)
            : this(focusRegion, noDepthOfField, autoRecruit, standIn, false)
        {
        }

        public FilmFlags(int focusRegion, bool noDepthOfField, bool autoRecruit, bool standIn, bool noSpawn)
        {
            FocusRegion = focusRegion >= 0 && focusRegion < WorldLayout.RegionCount ? focusRegion : NoFocus;
            NoDepthOfField = noDepthOfField;
            AutoRecruit = autoRecruit;
            StandIn = standIn && FocusRegion != NoFocus;
            NoSpawn = noSpawn;
        }

        public int FocusRegion { get; }

        public bool NoDepthOfField { get; }

        public bool AutoRecruit { get; }

        public bool StandIn { get; }

        public bool NoSpawn { get; }

        public bool Still => FocusRegion != NoFocus;

        public static FilmFlags None => new FilmFlags(NoFocus, false, false);

        public static FilmFlags Current
        {
            get
            {
                if (!_read)
                {
                    _current = Parse(Environment.GetCommandLineArgs());
                    _read = true;
                }
                return _current;
            }
        }

        public static FilmFlags Parse(string[] args)
        {
            if (args == null)
            {
                return None;
            }
            var focus = CommandLine.Has(args, FocusFlag) ? RegionIndex(CommandLine.Value(args, FocusFlag)) : NoFocus;
            return new FilmFlags(focus, CommandLine.Has(args, NoDepthOfFieldFlag), CommandLine.Has(args, AutoRecruitFlag), CommandLine.Has(args, StandInFlag), CommandLine.Has(args, NoSpawnFlag));
        }

        public static UnityEngine.Vector2 StandInPoint(int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            return new UnityEngine.Vector2(mouth.x, mouth.z - WorldLayout.MouthRadius(region) - StandInGap);
        }

        public static int RegionIndex(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return NoFocus;
            }
            for (var r = 0; r < RegionKeys.Length; r++)
            {
                if (string.Equals(key, RegionKeys[r], StringComparison.OrdinalIgnoreCase))
                {
                    return r;
                }
            }
            if (int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) && index >= 0 && index < WorldLayout.RegionCount)
            {
                return index;
            }
            return NoFocus;
        }

        internal static void Override(FilmFlags flags)
        {
            _current = flags;
            _read = true;
        }

        internal static void ClearOverride()
        {
            _read = false;
        }
    }
}
