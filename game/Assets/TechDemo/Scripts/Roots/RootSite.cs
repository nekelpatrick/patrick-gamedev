using System;
using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public sealed class RootSite
    {
        public RootSite(int seed)
        {
            Seed = seed;
        }

        public int Seed { get; }

        public Func<Vector2, float, bool> Blocked { get; set; }

        public List<Vector3> KeepOuts { get; } = new List<Vector3>(64);

        public List<Vector3> Survivors { get; } = new List<Vector3>(16);

        public List<Vector3> Bodies { get; } = new List<Vector3>(64);

        public List<ClimbSpot> Climbs { get; } = new List<ClimbSpot>(64);

        public List<Vector3> Mounds { get; } = new List<Vector3>(8);

        public bool Kept(Vector2 point, float margin)
        {
            for (var i = 0; i < KeepOuts.Count; i++)
            {
                var keep = KeepOuts[i];
                var dx = point.x - keep.x;
                var dz = point.y - keep.y;
                var reach = keep.z + margin;
                if (dx * dx + dz * dz < reach * reach)
                {
                    return true;
                }
            }
            return false;
        }

        public bool Solid(Vector2 point, float margin)
        {
            return InMound(point, margin) || (Blocked != null && Blocked(point, margin));
        }

        public bool InMound(Vector2 point, float margin)
        {
            for (var i = 0; i < Mounds.Count; i++)
            {
                var mound = Mounds[i];
                var dx = point.x - mound.x;
                var dz = point.y - mound.y;
                var reach = mound.z + margin;
                if (dx * dx + dz * dz < reach * reach)
                {
                    return true;
                }
            }
            return false;
        }

        public static RootSite Plain(int seed)
        {
            var site = new RootSite(seed);
            site.KeepOuts.Add(new Vector3(WorldLayout.Camp.x, WorldLayout.Camp.z, WorldLayout.CampRadius + RootNetwork.CampPad));
            return site;
        }
    }
}
