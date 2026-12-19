using UnityEngine;

namespace TechDemo
{
    public readonly struct ObjectiveState
    {
        public ObjectiveState(int region, Vector3 position, float distance, float health01)
            : this(region, position, distance, health01, -1)
        {
        }

        public ObjectiveState(int region, Vector3 position, float distance, float health01, int wall)
        {
            Region = region;
            Position = position;
            Distance = distance;
            Health01 = health01;
            Wall = wall;
        }

        public int Region { get; }

        public Vector3 Position { get; }

        public float Distance { get; }

        public float Health01 { get; }

        public int Wall { get; }

        public bool Exists => Region >= 0;

        public bool AtWall => Region >= 0 && Wall >= 0;
    }
}
