using UnityEngine;

namespace TechDemo
{
    public static class RegionTone
    {
        private const float MinWidth = 0.5f;

        public static float Border(float z, int wall, float width)
        {
            var t = Mathf.Clamp01((z - WorldLayout.WallZ(wall)) / Mathf.Max(MinWidth, width) + 0.5f);
            return t * t * (3f - 2f * t);
        }

        public static float Share(float z, int region, float width)
        {
            if (region < 0 || region >= WorldLayout.RegionCount)
            {
                return 0f;
            }

            var share = region == 0 ? 1f : Border(z, region - 1, width);
            for (var wall = region; wall < WorldLayout.WallCount; wall++)
            {
                share *= 1f - Border(z, wall, width);
            }

            return share;
        }

        public static RegionMood Blend(RegionMood[] moods, float z, float width)
        {
            var mood = moods[0];
            for (var wall = 0; wall < WorldLayout.WallCount && wall + 1 < moods.Length; wall++)
            {
                mood = RegionMood.Lerp(mood, moods[wall + 1], Border(z, wall, width));
            }

            return mood;
        }

        public static float DayAmount(float daylight, float globalShare, float reach, float localFloor, float local)
        {
            var valley = Mathf.Clamp01(daylight) * globalShare * Mathf.Clamp01(reach);
            var clean = localFloor + (1f - localFloor) * Mathf.Clamp01(daylight);
            return Mathf.Clamp01(Mathf.Lerp(valley, clean, Mathf.Clamp01(local)));
        }

        public static float SunReach(float daylight, float reach, float local)
        {
            var taken = 1f - Mathf.Clamp01(daylight);
            return Mathf.Max((1f - taken * taken * taken) * Mathf.Clamp01(reach), Mathf.Clamp01(local));
        }

        public static float RevealLight(float progress, float lead)
        {
            var t = Mathf.Clamp01(progress * Mathf.Max(1f, lead));
            return t * t * (3f - 2f * t);
        }

        public static LightLook Look(in RegionMood mood, in LightLook day, in LightLook nightTaken, in LightLook nightClean, float dayAmount, float dark)
        {
            var dusk = LightLook.Lerp(mood.Look, day, dayAmount);
            var night = LightLook.Lerp(nightTaken, nightClean, dayAmount);
            return LightLook.Lerp(dusk, night, dark);
        }
    }
}
