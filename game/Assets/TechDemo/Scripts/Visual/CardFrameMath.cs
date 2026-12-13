using UnityEngine;

namespace TechDemo
{
    public static class CardFrameMath
    {
        public static float FlipScale(float facing, float target, float minWidth)
        {
            float width = Mathf.Sin(facing * Mathf.PI * 0.5f);
            if (width > -minWidth && width < minWidth)
            {
                width = target >= 0f ? minWidth : -minWidth;
            }
            return width;
        }

        public static float StrikePoseTime(float seconds, float lead, float recover, float poseLead, float poseRecover)
        {
            if (seconds < lead)
            {
                return lead > 0f ? seconds / lead * poseLead : poseLead;
            }
            float progress = recover > 0f ? Mathf.Clamp01((seconds - lead) / recover) : 1f;
            return poseLead + progress * poseRecover;
        }

        public static bool Walking(bool walking, float speed, float startSpeed, float stopSpeed)
        {
            return walking ? speed > stopSpeed : speed > startSpeed;
        }
    }
}
