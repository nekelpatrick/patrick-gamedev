using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public static class BackdropBuilder
    {
        private const float Edge = 32f;
        private const float Reach = 84f;
        private const float Step = 2f;

        public static float HillHeight(float x, float z, int seed)
        {
            var dx = Mathf.Max(0f, Mathf.Abs(x) - Edge);
            var dz = Mathf.Max(0f, Mathf.Abs(z) - Edge);
            var outside = Mathf.Sqrt(dx * dx + dz * dz);
            if (outside <= 0f)
            {
                return 0f;
            }
            var south = WorldNoise.Smoothstep(-20f, -40f, z);
            var north = WorldNoise.Smoothstep(20f, 46f, z);
            var amplitude = Mathf.Lerp(Mathf.Lerp(5f, 1.4f, south), 11f, north);
            var ramp = WorldNoise.Smoothstep(0f, 22f, outside);
            var broad = Mathf.PerlinNoise(x * 0.035f + seed * 0.013f, z * 0.035f + 4.1f);
            var fine = Mathf.PerlinNoise(x * 0.13f + 17.3f, z * 0.13f + seed * 0.007f);
            var height = amplitude * ramp * (0.55f + 0.75f * broad) + fine * 0.9f * ramp;
            return height - WorldNoise.Smoothstep(0f, 3f, outside) * 0.02f;
        }

        public static void Build(ArenaKit kit)
        {
            var materials = kit.Materials;
            var ground = BuildGroundMaterial(materials);
            var hills = BuildHills(kit.Seed);
            kit.Piece("Hills", kit.StaticRoot, Vector3.zero, Quaternion.identity, hills, ArenaMaterials.Set(ground), false, true);
            BuildFarTrees(kit);
            BuildHeadframe(kit, new Vector3(-31f, 0f, 47f), 13f, 20f, 1);
            BuildHeadframe(kit, new Vector3(22f, 0f, 52f), 11f, -12f, 2);
        }

        private static Material BuildGroundMaterial(ArenaMaterials materials)
        {
            var material = ArenaMaterials.Tinted(materials.Dirt, new Color(0.6f, 0.6f, 0.56f), "Backdrop Ground");
            if (material == null)
            {
                return null;
            }
            var grass = Resources.Load<Texture2D>(DemoPaths.GrassAlbedo);
            if (grass != null && material.HasProperty(ArenaMaterials.BaseMapId))
            {
                material.SetTexture(ArenaMaterials.BaseMapId, grass);
                material.SetColor(ArenaMaterials.BaseColorId, new Color(0.5f, 0.48f, 0.42f));
            }
            return material;
        }

        private static Mesh BuildHills(int seed)
        {
            var count = Mathf.RoundToInt(Reach * 2f / Step) + 1;
            var vertices = new Vector3[count * count];
            var uvs = new Vector2[vertices.Length];
            for (var j = 0; j < count; j++)
            {
                for (var i = 0; i < count; i++)
                {
                    var x = -Reach + i * Step;
                    var z = -Reach + j * Step;
                    var index = j * count + i;
                    vertices[index] = new Vector3(x, HillHeight(x, z, seed), z);
                    uvs[index] = new Vector2(x, z) * 0.16f;
                }
            }
            var triangles = new List<int>(count * count * 6);
            for (var j = 0; j < count - 1; j++)
            {
                for (var i = 0; i < count - 1; i++)
                {
                    var x0 = -Reach + i * Step;
                    var z0 = -Reach + j * Step;
                    if (x0 >= -Edge && x0 + Step <= Edge && z0 >= -Edge && z0 + Step <= Edge)
                    {
                        continue;
                    }
                    var a = j * count + i;
                    var b = a + count;
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(b + 1);
                    triangles.Add(a);
                    triangles.Add(b + 1);
                    triangles.Add(a + 1);
                }
            }
            var mesh = new Mesh();
            mesh.name = "Hills";
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildFarTrees(ArenaKit kit)
        {
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(1.2f);
            var random = kit.Random;
            var placed = 0;
            var tries = 0;
            while (placed < 34 && tries < 400)
            {
                tries++;
                var x = random.Range(-70f, 70f);
                var z = random.Range(-30f, 72f);
                var dx = Mathf.Abs(x) - Edge;
                var dz = z - Edge;
                var outside = Mathf.Max(dx, dz);
                if (outside < 3f || outside > 30f)
                {
                    continue;
                }
                var root = new Vector3(x, HillHeight(x, z, kit.Seed) - 0.15f, z);
                SetDressing.DeadTree(mesh, root, random.Range(5.5f, 10f), kit.Seed * 7 + placed);
                placed++;
            }
            kit.Piece("Far Trees", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Far Trees"), ArenaMaterials.Set(kit.Materials.WoodBlack), false, false);
        }

        private static void BuildHeadframe(ArenaKit kit, Vector3 foot, float height, float yaw, int seed)
        {
            var mesh = kit.Mesh;
            mesh.Begin(2);
            mesh.Tile(1.5f);
            var baseY = HillHeight(foot.x, foot.z, kit.Seed) - 0.3f;
            var origin = new Vector3(foot.x, baseY, foot.z);
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            var spread = height * 0.3f;
            var top = height;
            mesh.Place(origin, rotation);
            mesh.Beam(new Vector3(-spread, 0f, -spread * 0.6f), new Vector3(-0.5f, top, 0f), 0.4f, 0.3f);
            mesh.Beam(new Vector3(spread, 0f, -spread * 0.6f), new Vector3(0.5f, top, 0f), 0.4f, 0.3f);
            mesh.Beam(new Vector3(-spread, 0f, spread * 0.6f), new Vector3(-0.5f, top, 0f), 0.4f, 0.3f);
            mesh.Beam(new Vector3(spread, 0f, spread * 0.6f), new Vector3(0.5f, top, 0f), 0.4f, 0.3f);
            for (var i = 1; i <= 3; i++)
            {
                var t = i / 4f;
                var y = top * t;
                var x = Mathf.Lerp(spread, 0.5f, t);
                var z = Mathf.Lerp(spread * 0.6f, 0f, t);
                mesh.Beam(new Vector3(-x, y, -z), new Vector3(x, y, -z), 0.25f, 0.25f);
                mesh.Beam(new Vector3(-x, y, z), new Vector3(x, y, z), 0.25f, 0.25f);
                if (i < 3)
                {
                    mesh.Beam(new Vector3(-x, y, -z), new Vector3(x * 0.8f, y + top * 0.22f, -z * 0.8f), 0.18f, 0.18f);
                }
            }
            mesh.Beam(new Vector3(-0.9f, top, 0f), new Vector3(0.9f, top, 0f), 0.35f, 0.35f);
            mesh.Box(new Vector3(-spread - 1.2f, 1.6f, 0f), new Vector3(3f, 3.2f, 3.6f), false);
            mesh.Spike(new Vector3(-spread - 1.2f, 3.2f, 0f), Vector3.up, 1.4f, 2.6f, 0f, 4, Mathf.PI * 0.25f, false);
            SetDressing.Wheel(mesh, origin + rotation * new Vector3(0f, top + 1.1f, 0f), rotation, 1.6f, 0.22f, 8, seed == 1 ? 0x24 : 0x9, 0, 1);
            kit.Piece("Headframe", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Headframe"), ArenaMaterials.Set(kit.Materials.WoodBlack, kit.Materials.Iron), true, false);
        }
    }
}
