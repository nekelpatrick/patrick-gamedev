using UnityEngine;

namespace TechDemo
{
    public static class CameraMath
    {
        public const float WheelNotch = 120f;

        public static float WheelSteps(float scroll)
        {
            if (Mathf.Abs(scroll) < 0.01f)
            {
                return 0f;
            }
            return Mathf.Abs(scroll) >= 10f ? scroll / WheelNotch : scroll;
        }

        public static float Zoomed(float distance, float steps, float stepShare, float near, float far)
        {
            if (steps == 0f)
            {
                return Mathf.Clamp(distance, near, far);
            }
            return Mathf.Clamp(distance * Mathf.Pow(1f - stepShare, steps), near, far);
        }

        public static float ArmyPull(int allies, float fromAllies, float span, float pull)
        {
            return pull * Mathf.Clamp01((allies - fromAllies) / Mathf.Max(1f, span));
        }

        public static Vector2 Lead(Vector2 move, Vector2 aim, float moveLead, float aimLead, float maxLead)
        {
            var lead = Vector2.ClampMagnitude(move, 1f) * moveLead;
            if (aim.sqrMagnitude > 0.0001f)
            {
                lead += aim.normalized * aimLead;
            }
            return Vector2.ClampMagnitude(lead, maxLead);
        }
    }
}
