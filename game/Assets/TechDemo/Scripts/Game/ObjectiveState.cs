using UnityEngine;

namespace TechDemo
{
    public readonly struct ObjectiveState
    {
        public ObjectiveState(int region, Vector3 position, float distance, float health01)
        {
            Region = region;
            Position = position;
            Distance = distance;
            Health01 = health01;
        }

        public int Region { get; }

        public Vector3 Position { get; }

        public float Distance { get; }

        public float Health01 { get; }

        public bool Exists => Region >= 0;
    }
}
