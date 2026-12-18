using UnityEngine;

namespace TechDemo
{
    public struct RootNode
    {
        public Vector3 Position;
        public Vector3 Press;
        public float Radius;
        public float Flat;
        public float Bone;
        public float Crust;

        public RootNode(Vector3 position, float radius, Vector3 press, float flat, float bone, float crust)
        {
            Position = position;
            Radius = radius;
            Press = press;
            Flat = flat;
            Bone = bone;
            Crust = crust;
        }
    }
}
