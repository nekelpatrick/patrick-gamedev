using UnityEngine;

namespace TechDemo
{
    public readonly struct ClimbSpot
    {
        public const int WallKind = 0;
        public const int PostKind = 1;
        public const int BedKind = 2;

        public ClimbSpot(int kind, int group, Vector3 foot, Vector3 facing, float width, float height)
        {
            Kind = kind;
            Group = group;
            Foot = foot;
            Facing = facing;
            Width = width;
            Height = height;
        }

        public int Kind { get; }

        public int Group { get; }

        public Vector3 Foot { get; }

        public Vector3 Facing { get; }

        public float Width { get; }

        public float Height { get; }

        public static ClimbSpot Wall(int group, Vector3 foot, Vector3 outward, float width, float height)
        {
            return new ClimbSpot(WallKind, group, foot, outward, width, height);
        }

        public static ClimbSpot Post(int group, Vector3 foot, float radius, float height)
        {
            return new ClimbSpot(PostKind, group, foot, Vector3.up, radius, height);
        }

        public static ClimbSpot Bed(int group, Vector3 foot, Vector3 along, float length, float height)
        {
            return new ClimbSpot(BedKind, group, foot, along, length, height);
        }
    }
}
