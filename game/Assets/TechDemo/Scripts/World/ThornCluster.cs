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
            var thorns = random.Range(3, 6);
            for (var i = 0; i < thorns; i++)
            {
                var angle = i * Mathf.PI * 2f / thorns + random.Range(-0.4f, 0.4f);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var root = outward * random.Range(0.1f, 0.6f) * size;
                var lean = outward * random.Range(0.25f, 0.8f) + Vector3.up;
                var length = random.Range(1.5f, 3.6f) * size;
                ThornShapes.Thorn(mesh, random, root, lean, length, random.Range(0.13f, 0.24f) * size, random.Range(18f, 48f), random.Range(1, 4));
            }
            for (var i = 0; i < 2; i++)
            {
                var a = random.Range(0f, Mathf.PI * 2f);
                var from = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (1.3f * size) + Vector3.up * random.Range(0.1f, 0.4f);
                var to = new Vector3(-Mathf.Cos(a + 0.6f), 0f, -Mathf.Sin(a + 0.6f)) * (1.2f * size) + Vector3.up * random.Range(0.6f, 1.6f) * size;
                ThornShapes.Bramble(mesh, random, from, to, random.Range(0.06f, 0.1f) * size, 0.2f, random.Range(4, 7));
            }
            ThornShapes.Barbs(mesh, random, Vector3.zero, 1.3f * size, 6, 0.35f * size, 1f * size);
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
            var crumble = Mathf.Clamp(1.6f * size, 1f, 2f);
            var mass = ThornMass.Create(kit, "Thorn Cluster", parent, foot, shape, ArenaMaterials.Set(materials.IronBlack, materials.Tumor, materials.TumorDead), extent, 0f, null, Color.black, false, 0.5f, crumble);
            var block = kit.Obstacles.Count;
            kit.Obstacles.Add(foot, 1.05f * size);
            mass.SetBlocks(block, kit.Obstacles.Count);
            kit.Clusters.Add(mass);
            return mass;
        }
    }
}
