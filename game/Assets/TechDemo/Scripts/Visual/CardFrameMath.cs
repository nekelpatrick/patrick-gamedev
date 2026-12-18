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

        public static Vector3 ShadowSpot(Vector3 pose, float groundY, Vector3 lightFlat, float offset)
        {
            return new Vector3(pose.x + lightFlat.x * offset, groundY, pose.z + lightFlat.z * offset);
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

        public static bool FrontFacing(Quaternion body, Vector3 toCamera, bool front, float switchDot)
        {
            var dot = Vector3.Dot(body * Vector3.forward, toCamera);
            return front ? dot > -switchDot : dot > switchDot;
        }

        public static Quaternion FaceLimit(Quaternion body, Vector3 toCamera, float maxDegrees, bool front)
        {
            var normal = body * Vector3.forward;
            var facing = front ? toCamera : -toCamera;
            if (Vector3.Angle(normal, facing) <= maxDegrees)
            {
                return body;
            }
            var limited = Vector3.RotateTowards(facing, normal, Mathf.Max(0f, maxDegrees) * Mathf.Deg2Rad, 0f);
            return Quaternion.FromToRotation(normal, limited) * body;
        }
    }
}
