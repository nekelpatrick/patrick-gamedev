using UnityEngine;

namespace TechDemo
{
    public sealed class PropChunk
    {
        public PropChunk(GameObject root, Rigidbody body, Collider collider, float baseMass)
        {
            Root = root;
            Transform = root.transform;
            Body = body;
            Collider = collider;
            BaseMass = baseMass;
        }

        public GameObject Root { get; }
        public Transform Transform { get; }
        public Rigidbody Body { get; }
        public Collider Collider { get; }
        public float BaseMass { get; }
        public bool Active { get; set; }
        public bool Sinking { get; set; }
        public float Age { get; set; }
        public float Life { get; set; }
    }
}
