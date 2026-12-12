using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public static class Hittables
    {
        private static readonly Dictionary<Collider, IHittable> ByCollider = new Dictionary<Collider, IHittable>(256);

        public static int Count => ByCollider.Count;

        public static void Register(Collider collider, IHittable hittable)
        {
            if (collider != null && hittable != null)
            {
                ByCollider[collider] = hittable;
            }
        }

        public static void Unregister(Collider collider)
        {
            if (collider != null)
            {
                ByCollider.Remove(collider);
            }
        }

        public static bool TryGet(Collider collider, out IHittable hittable)
        {
            if (collider == null)
            {
                hittable = null;
                return false;
            }
            return ByCollider.TryGetValue(collider, out hittable);
        }

        public static void Clear()
        {
            ByCollider.Clear();
        }
    }
}
