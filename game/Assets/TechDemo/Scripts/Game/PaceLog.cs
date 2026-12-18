using System.Globalization;
using UnityEngine;

namespace TechDemo
{
    internal sealed class PaceLog
    {
        private float _regionFrom;
        private float _quietFrom;
        private float _longestQuiet;

        public float LongestQuiet => _longestQuiet;

        public float LastRegionSeconds { get; private set; }

        public bool Speaks { get; set; }

        public void Beat(float now)
        {
            _longestQuiet = Mathf.Max(_longestQuiet, now - _quietFrom);
            _quietFrom = now;
        }

        public void Wave(int region, int number, int size, float now, WaveShape shape, float mouth01)
        {
            if (Speaks)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "Pace: wave {0} of region {1}, {2} foes, {3}, mouth at {4:F0}%, at {5:F1} s", number, region, size, ShapeName(shape), mouth01 * 100f, now));
            }
        }

        public void Lull(int region, float now, float mouth01)
        {
            if (Speaks)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "Pace: lull in region {0}, mouth at {1:F0}%, at {2:F1} s", region, mouth01 * 100f, now));
            }
        }

        private static string ShapeName(WaveShape shape)
        {
            switch (shape)
            {
                case WaveShape.Heavy:
                    return "heavy";
                case WaveShape.Light:
                    return "light";
                default:
                    return "building";
            }
        }

        public void Leveled(int level, float now)
        {
            Beat(now);
            if (Speaks)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "Pace: level {0} at {1:F1} s", level, now));
            }
        }

        public void Dodged(float now, float clock)
        {
            Beat(now);
            if (Speaks)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "Pace: clean dodge at {0:F1} s, clock {1:F2}", now, clock));
            }
        }

        public void Burned(int region, float now, int level, int waves, int dodges)
        {
            Beat(now);
            LastRegionSeconds = now - _regionFrom;
            if (Speaks)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture, "Pace: region {0} burned at {1:F1} s after {2:F1} s, level {3}, {4} waves, longest quiet {5:F1} s, {6} clean dodges", region, now, LastRegionSeconds, level, waves, _longestQuiet, dodges));
            }
            _regionFrom = now;
            _longestQuiet = 0f;
        }
    }
}
