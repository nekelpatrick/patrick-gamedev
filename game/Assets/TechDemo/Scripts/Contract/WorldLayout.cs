using UnityEngine;

namespace TechDemo
{
    public static class WorldLayout
    {
        public const int RegionCount = 3;
        public const int WallCount = RegionCount - 1;
        public const float Width = 64f;
        public const float SouthZ = -32f;
        public const float RegionDepth = 40f;
        public const float NorthZ = SouthZ + RegionDepth * RegionCount;
        public const float CampRadius = 9f;
        public const float PulsePeriod = 2.6f;
        public const float PulseWavelength = 14f;

        public static readonly Vector3 Camp = new Vector3(0f, 0f, -22f);
        public static readonly Vector3 PlayerSpawn = new Vector3(0f, 0f, -16f);
        public static readonly Bounds PlayArea = new Bounds(new Vector3(0f, 0f, (SouthZ + NorthZ) * 0.5f), new Vector3(Width, 12f, NorthZ - SouthZ));

        private static readonly string[] RegionNames = { "Os Campos", "A Aldeia", "A Abadia" };
        private static readonly Vector3[] Mouths = { new Vector3(-10f, 0f, -1f), new Vector3(11f, 0f, 30f), new Vector3(0f, 0f, 71f) };
        private static readonly float[] MouthRadii = { 3.4f, 3.8f, 5.2f };

        public static string RegionName(int region)
        {
            return RegionNames[Clamp(region)];
        }

        public static float RegionMinZ(int region)
        {
            return SouthZ + RegionDepth * Clamp(region);
        }

        public static float RegionMaxZ(int region)
        {
            return SouthZ + RegionDepth * (Clamp(region) + 1);
        }

        public static Vector3 RegionCenter(int region)
        {
            return new Vector3(0f, 0f, SouthZ + RegionDepth * (Clamp(region) + 0.5f));
        }

        public static Vector3 MouthPosition(int region)
        {
            return Mouths[Clamp(region)];
        }

        public static float MouthRadius(int region)
        {
            return MouthRadii[Clamp(region)];
        }

        public static float WallZ(int wall)
        {
            return RegionMaxZ(Mathf.Clamp(wall, 0, WallCount - 1));
        }

        public static int RegionAt(Vector3 position)
        {
            return Clamp(Mathf.FloorToInt((position.z - SouthZ) / RegionDepth));
        }

        public static bool InCamp(Vector3 position)
        {
            var dx = position.x - Camp.x;
            var dz = position.z - Camp.z;
            return dx * dx + dz * dz <= CampRadius * CampRadius;
        }

        public static float Pulse(float time, float distance)
        {
            return 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (time / PulsePeriod - distance / PulseWavelength));
        }

        private static int Clamp(int region)
        {
            return Mathf.Clamp(region, 0, RegionCount - 1);
        }
    }
}
