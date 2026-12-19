using UnityEngine;

namespace TechDemo.Tests
{
    internal static class RootTestSites
    {
        private static readonly Vector3[] Survivors =
        {
            new Vector3(-21f, -12f, 0f), new Vector3(22f, 2f, 0f), new Vector3(-24f, 2.5f, 0f),
            new Vector3(-8.5f, 13.5f, 1f), new Vector3(8.5f, 12.5f, 1f), new Vector3(-15f, 39f, 1f),
            new Vector3(-22f, 77f, 2f), new Vector3(18.5f, 77.5f, 2f),
        };

        public static RootSite Field(int seed)
        {
            var site = RootSite.Plain(seed);
            for (var region = 0; region < WorldLayout.RegionCount; region++)
            {
                var mouth = WorldLayout.MouthPosition(region);
                var beacon = mouth + new Vector3(0f, 0f, -(WorldLayout.MouthRadius(region) * 1.12f + 0.8f));
                site.KeepOuts.Add(new Vector3(beacon.x, beacon.z, 1.8f));
            }
            for (var i = 0; i < Survivors.Length; i++)
            {
                var survivor = new Vector3(Survivors[i].x * WorldLayout.Scale, Survivors[i].y * WorldLayout.Scale, Survivors[i].z);
                site.KeepOuts.Add(new Vector3(survivor.x, survivor.y, 1.7f));
                site.Survivors.Add(survivor);
            }
            return site;
        }
    }
}
