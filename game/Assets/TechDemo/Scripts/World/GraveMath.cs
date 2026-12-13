using UnityEngine;

namespace TechDemo
{
    public static class GraveMath
    {
        public const float Spacing = 1.1f;
        public const float LayDelay = 0.7f;
        public const float SlotStagger = 0.45f;
        public const float MoundSeconds = 1.3f;
        public const float MarkerDelay = 0.7f;
        public const float MarkerSeconds = 0.9f;
        public const float BodySeconds = 1.2f;
        public const float LyingAngle = 72f;
        public const float MarkerSink = 0.65f;
        public const float MoundSink = 0.16f;
        public const float MoundSpread = 0.7f;
        public const float HalfWidth = 0.42f;
        public const float HalfLength = 0.9f;
        public const float MoundHeight = 0.3f;
        public const float LayYaw = -90f;
        public const float MarkerTurn = 10f;
        public const int MaxRow = 3;

        private const float Overshoot = 1.2f;

        public static float Arrival(float reach, float waveSeconds, float distance)
        {
            if (waveSeconds <= 0f)
            {
                return 0f;
            }
            var share = Mathf.Clamp01(distance / Mathf.Max(0.01f, reach));
            return Mathf.Max(0.15f, waveSeconds) * (1f - Mathf.Sqrt(1f - share));
        }

        public static int RowCount(int kind, float size)
        {
            if (kind == ArenaMaterials.DecalCorpses)
            {
                return Mathf.Clamp(Mathf.RoundToInt(size / 0.95f), 2, MaxRow);
            }
            return 1;
        }

        public static float RowOffset(int slot, int count, float spacing)
        {
            return (slot - (count - 1) * 0.5f) * spacing;
        }

        public static float GraveStart(float arrival, int slot)
        {
            return arrival + LayDelay + slot * SlotStagger;
        }

        public static float BodyStart(float arrival)
        {
            return arrival + LayDelay * 0.5f;
        }

        public static float GraveEnd(float start)
        {
            return start + Mathf.Max(MoundSeconds, MarkerDelay + MarkerSeconds);
        }

        public static float Mound(float since)
        {
            return Smooth01(since / MoundSeconds);
        }

        public static float Marker(float since)
        {
            var t = Mathf.Clamp01((since - MarkerDelay) / MarkerSeconds);
            if (t <= 0f)
            {
                return 0f;
            }
            if (t >= 1f)
            {
                return 1f;
            }
            var u = t - 1f;
            return 1f + (Overshoot + 1f) * u * u * u + Overshoot * u * u;
        }

        public static float Body(float since)
        {
            return Smooth01(since / BodySeconds);
        }

        public static Vector3 MoundVertex(Vector3 rest, Vector3 center, float rise)
        {
            var spread = Mathf.Lerp(MoundSpread, 1f, rise);
            return new Vector3(center.x + (rest.x - center.x) * spread, rest.y * rise - (1f - rise) * MoundSink, center.z + (rest.z - center.z) * spread);
        }

        public static Quaternion MarkerTilt(Vector3 right, float raise)
        {
            return Quaternion.AngleAxis(LyingAngle * (1f - raise), right);
        }

        public static Vector3 MarkerVertex(Vector3 rest, Vector3 pivot, Quaternion tilt, float raise)
        {
            var sink = (1f - Mathf.Clamp01(raise)) * MarkerSink;
            return pivot + tilt * (rest - pivot) + Vector3.down * sink;
        }

        public static Vector2 Footprint(Vector3 center)
        {
            return new Vector2(center.z, center.x);
        }

        public static bool Overlaps(Vector2 a, Vector2 b)
        {
            return Mathf.Abs(a.x - b.x) < HalfWidth * 2f + 0.12f && Mathf.Abs(a.y - b.y) < HalfLength * 2f + 0.2f;
        }

        public static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
