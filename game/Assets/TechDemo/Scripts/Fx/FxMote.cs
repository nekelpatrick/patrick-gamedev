using System;
using UnityEngine;

namespace TechDemo
{
    internal struct FxMote
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Age;
        public float Size;
        public float Trail;
        public int Value;
        public Transform Target;
        public Action<int> Arrived;
        public bool Alive;
    }
}
