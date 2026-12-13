using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class ThornCluster
    {
        public static ThornMass Create(ArenaKit kit, Transform parent, Vector3 foot, float size, int seed)
        {
            var random = new SeededRandom(seed);
            var mesh = kit.Mesh;
            mesh.Begin(3);
            mesh.Tile(1f);
            var tendrils = random.Range(1, 4);
            for (var i = 0; i < tendrils; i++)
            {
                var angle = i * Mathf.PI * 2f / tendrils + random.Range(-0.4f, 0.4f);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var root = outward * random.Range(0.1f, 0.6f) * size;
                var length = random.Range(1.1f, 4f) * size;
                if ((i & 1) == 1)
                {
                    BlightShapes.Roots(mesh, random, root + outward * (0.6f * size), outward, length, random.Range(0.04f, 0.07f) * size, 2);
                    continue;
                }
                BlightShapes.Tendril(mesh, random, root, outward, length, random.Range(0.1f, 0.22f) * size, random.Range(40f, 290f), 8);
            }
            for (var i = 0; i < 2; i++)
            {
                var a = random.Range(0f, Mathf.PI * 2f);
                var from = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (1.3f * size) + Vector3.up * random.Range(0.1f, 0.4f);
                var to = new Vector3(-Mathf.Cos(a + 0.6f), 0f, -Mathf.Sin(a + 0.6f)) * (1.2f * size) + Vector3.up * random.Range(0.6f, 1.6f) * size;
                BlightShapes.Cord(mesh, random, from, to, random.Range(0.06f, 0.1f) * size, 0.2f, 6);
            }
            BlightShapes.ClearPores();
            BlightShapes.Cluster(mesh, random, new Vector3(0f, -0.05f, 0f), 0.95f * size, seed + 3, 1, 1, 2, 1, 0.18f, 0);
            for (var i = 0; i < 3; i++)
            {
                var a = random.Range(0f, Mathf.PI * 2f);
                var heading = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                BlightShapes.Strand(mesh, random, heading * (0.8f * size) + Vector3.up * (0.2f * size), heading, random.Range(2f, 3.6f) * size, random.Range(0.07f, 0.11f) * size, 6);
            }
            var shape = mesh.ToMesh("Thorn Cluster");
            var extent = new Vector3(1.3f * size, 3.6f * size, 1.3f * size);
            var materials = kit.Materials;
            var sinew = BlightMaterials.Sinew(materials);
            var crumble = Mathf.Clamp(1.6f * size, 1f, 2f);
            var set = ArenaMaterials.Set(sinew != null ? sinew : materials.IronBlack, BlightMaterials.Flesh(materials), BlightMaterials.Bone(materials));
            var mass = ThornMass.Create(kit, "Thorn Cluster", parent, foot, shape, set, extent, 0f, null, Color.black, false, 0.5f, crumble);
            var block = kit.Obstacles.Count;
            kit.Obstacles.Add(foot, 1.05f * size);
            mass.SetBlocks(block, kit.Obstacles.Count);
            kit.Clusters.Add(mass);
            return mass;
        }
    }
}
