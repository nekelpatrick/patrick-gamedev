using UnityEngine;

namespace TechDemo
{
    public sealed class ArenaProp : IHittable
    {
        private readonly PropYard _yard;

        public ArenaProp(PropYard yard, GameObject root, Rigidbody body, Collider collider, bool barrel, float size, float breakDamage)
        {
            _yard = yard;
            Root = root;
            Transform = root.transform;
            Body = body;
            Collider = collider;
            IsBarrel = barrel;
            Size = size;
            BreakDamage = breakDamage;
            Home = Transform.position;
            HomeRotation = Transform.rotation;
        }

        public GameObject Root { get; }
        public Transform Transform { get; }
        public Rigidbody Body { get; }
        public Collider Collider { get; }
        public bool IsBarrel { get; }
        public float Size { get; }
        public float BreakDamage { get; }
        public Vector3 Home { get; }
        public Quaternion HomeRotation { get; }
        public float Damage { get; set; }
        public bool Broken { get; set; }
        public float RespawnTimer { get; set; }

        public void TakeHit(in HitInfo hit)
        {
            _yard.Hit(this, hit);
        }
    }
}
