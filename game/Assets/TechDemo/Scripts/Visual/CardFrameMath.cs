using UnityEngine;

namespace TechDemo
{
    public static class CardFrameMath
    {
        public const float HitFlashHold = 0.03f;
        public const float HitFlashFade = 0.09f;
        public const float HitFlashRearm = 0.35f;

        public static float HitFlash(float seconds, float hold, float fade)
        {
            if (seconds < 0f)
            {
                return 0f;
            }
            if (seconds <= hold)
            {
                return 1f;
            }
            if (fade <= 0f)
            {
                return 0f;
            }
            float left = 1f - (seconds - hold) / fade;
            return left <= 0f ? 0f : left * left;
        }

        public static float HitFlashGain(float strength, float sinceLast, float rearmSeconds)
        {
            float weight = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(strength));
            float ready = rearmSeconds > 0f ? Mathf.Clamp01(sinceLast / rearmSeconds) : 1f;
            return weight * Mathf.Lerp(0.3f, 1f, ready);
        }

        public static float FlipScale(float facing, float target, float minWidth)
        {
            float width = Mathf.Sin(facing * Mathf.PI * 0.5f);
            if (width > -minWidth && width < minWidth)
            {
                width = target >= 0f ? minWidth : -minWidth;
            }
            return width;
        }

        public static float RiseFacing(float lieMirror, float target, float turn)
        {
            return Mathf.Lerp(lieMirror >= 0f ? 1f : -1f, target >= 0f ? 1f : -1f, Mathf.Clamp01(turn));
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

        public static int ProgressFrame(float progress, int frames)
        {
            if (frames <= 1 || !(progress > 0f))
            {
                return 0;
            }
            return Mathf.Min(frames - 1, Mathf.FloorToInt(Mathf.Clamp01(progress) * (frames - 1) + 0.5f));
        }

        public static Vector3 ToCamera(Vector3 flatForward, float pitchDegrees)
        {
            var pitch = pitchDegrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(pitch);
            var back = new Vector3(-flatForward.x * cos, Mathf.Sin(pitch), -flatForward.z * cos);
            return back.sqrMagnitude > 0.0001f ? back.normalized : Vector3.up;
        }

        public static Quaternion FaceLimit(Quaternion body, Vector3 toCamera, float maxDegrees)
        {
            var normal = body * Vector3.forward;
            var facing = Vector3.Dot(normal, toCamera) >= 0f ? toCamera : -toCamera;
            if (Vector3.Angle(normal, facing) <= maxDegrees)
            {
                return body;
            }
            var limited = Vector3.RotateTowards(facing, normal, Mathf.Max(0f, maxDegrees) * Mathf.Deg2Rad, 0f);
            return Quaternion.FromToRotation(normal, limited) * body;
        }
    }
}
