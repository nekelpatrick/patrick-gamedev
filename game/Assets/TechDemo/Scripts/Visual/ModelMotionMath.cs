using System;
using UnityEngine;

namespace TechDemo
{
    public static class ModelMotionMath
    {
        public const int Idle = 0;
        public const int Walk = 1;
        public const int Run = 2;
        public const float RunStopShare = 0.85f;
        public const float StretchCap = 1.4f;

        public static float RunStart(float walkSpeed, float runSpeed, float walkRateMax, float runRateMin, float share)
        {
            float blended = Mathf.Lerp(walkSpeed, runSpeed, share);
            if (!(walkSpeed > 0.01f) || !(runSpeed > walkSpeed) || !(walkRateMax > 0f) || !(runRateMin > 0f))
            {
                return blended;
            }
            float walkCeiling = walkSpeed * walkRateMax * StretchCap;
            float runFloor = runSpeed * runRateMin / StretchCap / RunStopShare;
            if (walkCeiling >= runFloor)
            {
                return Mathf.Clamp(blended, runFloor, walkCeiling);
            }
            return Mathf.Sqrt(walkCeiling * runFloor);
        }

        public static float WalkRateCeiling(float runStart, float walkSpeed, float walkRateMax)
        {
            return walkSpeed > 0.01f ? Mathf.Min(Mathf.Max(walkRateMax, runStart / walkSpeed), walkRateMax * StretchCap) : walkRateMax;
        }

        public static float RunRateFloor(float runStart, float runSpeed, float runRateMin)
        {
            return runSpeed > 0.01f ? Mathf.Max(Mathf.Min(runRateMin, runStart * RunStopShare / runSpeed), runRateMin / StretchCap) : runRateMin;
        }

        public static bool Upright(float headAboveHips, float hipsAboveGround, float height, float share)
        {
            float limit = Mathf.Max(0.05f, height * share);
            return headAboveHips > limit || hipsAboveGround > limit;
        }

        public static float FlashScale(float flash, float boost, float ceiling)
        {
            return Mathf.Min(1f + Mathf.Max(0f, boost) * Mathf.Clamp01(flash), Mathf.Max(1f, ceiling));
        }

        public static float DarkScale(float flash, float darkest)
        {
            return Mathf.Lerp(1f, Mathf.Clamp01(darkest), Mathf.Clamp01(flash));
        }

        public static float Yaw(Vector3 direction, float fallback)
        {
            float squared = direction.x * direction.x + direction.z * direction.z;
            if (!(squared > 1e-8f))
            {
                return fallback;
            }
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        public static float TurnToward(float yaw, float target, float degreesPerSecond, float deltaTime)
        {
            float step = Mathf.Max(0f, degreesPerSecond) * Mathf.Max(0f, deltaTime);
            return Mathf.MoveTowardsAngle(yaw, target, step);
        }

        public static int Gait(int current, float speed, float walkStart, float walkStop, float runStart, float runStop)
        {
            switch (current)
            {
                case Run:
                    if (speed < walkStop)
                    {
                        return Idle;
                    }
                    return speed < runStop ? Walk : Run;
                case Walk:
                    if (speed >= runStart)
                    {
                        return Run;
                    }
                    return speed < walkStop ? Idle : Walk;
                default:
                    if (speed >= runStart)
                    {
                        return Run;
                    }
                    return speed >= walkStart ? Walk : Idle;
            }
        }

        public static float PlaybackRate(float speed, float naturalSpeed, float minRate, float maxRate)
        {
            if (!(naturalSpeed > 0.01f) || float.IsNaN(speed))
            {
                return 1f;
            }
            return Mathf.Clamp(speed / naturalSpeed, minRate, maxRate);
        }

        public static float StrikeRate(float hitTime, float impactSeconds, float minRate, float maxRate)
        {
            if (!(hitTime > 0f))
            {
                return 1f;
            }
            if (!(impactSeconds > 0.001f))
            {
                return maxRate;
            }
            return Mathf.Clamp(hitTime / impactSeconds, minRate, maxRate);
        }

        public static float StrikeStart(float hitTime, float impactSeconds, float rate)
        {
            return Mathf.Max(0f, hitTime - Mathf.Max(0f, impactSeconds) * rate);
        }

        public static float Flash(float time, float hold, float fade)
        {
            if (time < 0f)
            {
                return 0f;
            }
            if (time <= hold)
            {
                return 1f;
            }
            if (!(fade > 0f))
            {
                return 0f;
            }
            return Mathf.Max(0f, 1f - (time - hold) / fade);
        }

        public static float Envelope(float time, float rise, float hold, float decay)
        {
            if (time < 0f)
            {
                return 0f;
            }
            if (time < rise)
            {
                return rise > 0f ? time / rise : 1f;
            }
            time -= rise;
            if (time <= hold)
            {
                return 1f;
            }
            time -= hold;
            if (!(decay > 0f) || time >= decay)
            {
                return 0f;
            }
            float left = 1f - time / decay;
            return left * left * (3f - 2f * left);
        }

        public static float Sink(float time, float seconds, float depth)
        {
            if (!(seconds > 0f))
            {
                return depth;
            }
            float t = Mathf.Clamp01(time / seconds);
            return depth * t * t * (3f - 2f * t);
        }

        public static Vector3 Launch(Vector3 impulse, float heft, float maxSpeed, float minUp)
        {
            var launch = Vector3.ClampMagnitude(impulse, Mathf.Max(0f, maxSpeed));
            float weight = Mathf.Sqrt(Mathf.Max(0.25f, heft));
            launch.x /= weight;
            launch.z /= weight;
            launch.y = Mathf.Max(launch.y / weight, minUp);
            return launch;
        }

        public static int PeakSpeed(Vector3[] samples, int count, int from, int to)
        {
            if (samples == null)
            {
                return -1;
            }
            count = Mathf.Min(count, samples.Length);
            int first = Mathf.Max(1, from);
            int last = Mathf.Min(count - 1, to);
            int best = -1;
            float fastest = -1f;
            for (int i = first; i <= last; i++)
            {
                float speed = (samples[i] - samples[i - 1]).sqrMagnitude;
                if (speed > fastest)
                {
                    fastest = speed;
                    best = i;
                }
            }
            return best;
        }

        public static bool AimWindow(Vector3[] left, Vector3[] right, int count, float lift, float reach, out int from, out int to)
        {
            from = -1;
            to = -1;
            if (left == null || right == null)
            {
                return false;
            }
            count = Mathf.Min(count, Mathf.Min(left.Length, right.Length));
            int start = -1;
            for (int i = 0; i <= count; i++)
            {
                bool aiming = false;
                if (i < count)
                {
                    var spread = left[i] - right[i];
                    spread.y = 0f;
                    aiming = left[i].y > lift && right[i].y > lift && spread.magnitude > reach;
                }
                if (aiming && start < 0)
                {
                    start = i;
                }
                else if (!aiming && start >= 0)
                {
                    if (i - start > to - from + 1 || from < 0)
                    {
                        from = start;
                        to = i - 1;
                    }
                    start = -1;
                }
            }
            return from >= 0;
        }

        public static float AimYaw(Vector3[] left, Vector3[] right, int from, int to)
        {
            var sum = Vector3.zero;
            for (int i = Mathf.Max(0, from); i <= to && i < left.Length && i < right.Length; i++)
            {
                sum += left[i] - right[i];
            }
            return Yaw(sum, 0f);
        }

        public static float LurchStart(float walkSpeed, float walkRateMax)
        {
            return Mathf.Max(0f, walkSpeed) * Mathf.Max(0f, walkRateMax) * StretchCap;
        }

        public static float StanceSpeed(float[] leftZ, float[] rightZ, int count, float step)
        {
            if (leftZ == null || rightZ == null || !(step > 0f))
            {
                return 0f;
            }
            count = Mathf.Min(count, Mathf.Min(leftZ.Length, rightZ.Length));
            if (count < 3)
            {
                return 0f;
            }
            var back = new float[count - 1];
            int found = 0;
            for (int i = 1; i < count; i++)
            {
                float left = leftZ[i - 1] - leftZ[i];
                float right = rightZ[i - 1] - rightZ[i];
                float fastest = left > right ? left : right;
                if (fastest > 0f)
                {
                    back[found] = fastest / step;
                    found++;
                }
            }
            if (found == 0)
            {
                return 0f;
            }
            Array.Sort(back, 0, found);
            return back[found / 2];
        }

        public static void HeightSpan(Bounds local, Matrix4x4 toWorld, ref float low, ref float high)
        {
            var min = local.min;
            var max = local.max;
            for (int c = 0; c < 8; c++)
            {
                var corner = new Vector3((c & 1) == 0 ? min.x : max.x, (c & 2) == 0 ? min.y : max.y, (c & 4) == 0 ? min.z : max.z);
                float y = toWorld.MultiplyPoint3x4(corner).y;
                if (y < low)
                {
                    low = y;
                }
                if (y > high)
                {
                    high = y;
                }
            }
        }

        public static Vector3 CenterShift(Vector3 a, Vector3 b)
        {
            return new Vector3(-(a.x + b.x) * 0.5f, 0f, -(a.z + b.z) * 0.5f);
        }

        public static float RiseBlend(float time, float seconds, float share)
        {
            if (!(seconds > 0f) || !(share > 0f))
            {
                return 1f;
            }
            float t = Mathf.Clamp01(time / (seconds * share));
            return t * t * (3f - 2f * t);
        }
    }
}
