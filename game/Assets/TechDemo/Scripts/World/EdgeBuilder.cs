using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class EdgeBuilder
    {
        private const float SideX = 31.6f;
        private const float StakeX = 30.95f;

        private static readonly Vector2[] _westWalls = { new Vector2(-27f, -19f), new Vector2(-15f, -6f), new Vector2(-1f, 6f), new Vector2(10f, 19f) };
        private static readonly Vector2[] _eastWalls = { new Vector2(-24f, -14f), new Vector2(-9f, 0f), new Vector2(12f, 18f), new Vector2(21f, 26f) };
        private static readonly Vector2[] _westStakes = { new Vector2(-19f, -15f), new Vector2(6f, 10f), new Vector2(19f, 22f) };
        private static readonly Vector2[] _eastStakes = { new Vector2(-30f, -24f), new Vector2(0f, 4.5f), new Vector2(18f, 21f) };

        public static void Build(ArenaKit kit)
        {
            var materials = kit.Materials;
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(2f);
            BuildSideWalls(kit, mesh);
            BuildMiddleStones(kit, mesh);
            kit.Piece("Edge Stones", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Edge Stones"), ArenaMaterials.Set(materials.Stone), true, true);
            mesh.Begin(1);
            mesh.Tile(1.4f);
            BuildSouthRocks(kit, mesh);
            kit.Piece("South Rocks", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("South Rocks"), ArenaMaterials.Set(materials.StoneDark), true, true);
            mesh.Begin(2);
            mesh.Tile(1f);
            BuildPalisades(kit, mesh);
            BuildSouthWood(kit, mesh);
            kit.Piece("Edge Wood", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Edge Wood"), ArenaMaterials.Set(materials.WoodDark, materials.Iron), true, false);
            mesh.Begin(1);
            mesh.Tile(1.2f);
            BuildTrees(kit, mesh);
            kit.Piece("Edge Trees", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Edge Trees"), ArenaMaterials.Set(materials.WoodBlack), true, false);
        }

        private static void BuildSideWalls(ArenaKit kit, MeshBuilder mesh)
        {
            var random = kit.Random;
            for (var i = 0; i < _westWalls.Length; i++)
            {
                SideWall(mesh, random.Range(1.1f, 2.4f), random.Range(-0.9f, 0.9f), -SideX, _westWalls[i], Quaternion.Euler(0f, -90f, 0f), kit.Seed + 70 + i);
            }
            for (var i = 0; i < _eastWalls.Length; i++)
            {
                SideWall(mesh, random.Range(1.1f, 2.4f), random.Range(-0.9f, 0.9f), SideX, _eastWalls[i], Quaternion.Euler(0f, 90f, 0f), kit.Seed + 80 + i);
            }
        }

        private static void SideWall(MeshBuilder mesh, float height, float slope, float x, Vector2 span, Quaternion rotation, int seed)
        {
            var width = span.y - span.x;
            var shape = RuinWallShape.Plain(width, 0.9f, height, 0.55f, seed);
            shape.Slope = slope;
            shape.Course = 0.25f;
            shape.ColumnWidth = 0.45f;
            if ((seed & 1) == 0)
            {
                shape = shape.WithNotch(0.15f, width * 0.3f, height * 0.6f);
            }
            mesh.Place(new Vector3(x, 0f, (span.x + span.y) * 0.5f), rotation);
            RuinWall.Build(mesh, shape);
        }

        private static void BuildMiddleStones(ArenaKit kit, MeshBuilder mesh)
        {
            mesh.Place(Vector3.zero);
            mesh.Rock(new Vector3(7.5f, 0.3f, 2.5f), new Vector3(1.4f, 1f, 1.2f), kit.Seed + 91, 0.3f, 0.3f);
            mesh.Rock(new Vector3(8.9f, 0.2f, 3.9f), new Vector3(0.9f, 0.75f, 1f), kit.Seed + 92, 0.3f, 0.3f);
            kit.Obstacles.Add(new Vector3(7.5f, 0f, 2.5f), 1.3f);
            kit.Obstacles.Add(new Vector3(8.9f, 0f, 3.9f), 0.9f);
            SetDressing.Drum(mesh, new Vector3(-7.5f, 0.45f, 6.5f), new Vector3(1f, 0f, 0.4f), 0.5f, 1.2f, 0.2f);
            mesh.Shaft(new Vector3(-8.7f, 0f, 7.5f), 0.52f, 1.1f, 8, 0.3f, 0.25f, kit.Seed + 93, Mathf.PI / 8f);
            kit.Obstacles.Add(new Vector3(-7.5f, 0f, 6.5f), 0.8f);
            kit.Obstacles.Add(new Vector3(-8.7f, 0f, 7.5f), 0.65f);
            var fragment = RuinWallShape.Plain(5f, 0.8f, 1.6f, 0.5f, kit.Seed + 94);
            fragment.Slope = -0.8f;
            var rotation = Quaternion.Euler(0f, 15f, 0f);
            var center = new Vector3(3.5f, 0f, 16.5f);
            mesh.Place(center, rotation);
            RuinWall.Build(mesh, fragment);
            mesh.Place(Vector3.zero);
            var along = rotation * Vector3.right * 2.3f;
            kit.Obstacles.AddLine(center - along, center + along, 0.6f);
        }

        private static void BuildSouthRocks(ArenaKit kit, MeshBuilder mesh)
        {
            mesh.Place(Vector3.zero);
            Rock(kit, mesh, new Vector3(6.5f, 0f, -27.5f), new Vector3(0.9f, 0.5f, 0.7f), 1);
            Rock(kit, mesh, new Vector3(15.5f, 0f, -24.5f), new Vector3(0.6f, 0.45f, 0.8f), 2);
            Rock(kit, mesh, new Vector3(-18.5f, 0f, -28.4f), new Vector3(1.1f, 0.6f, 0.9f), 3);
            Rock(kit, mesh, new Vector3(-3.5f, 0f, -29.2f), new Vector3(0.5f, 0.35f, 0.6f), 4);
            Rock(kit, mesh, new Vector3(24f, 0f, -26f), new Vector3(0.8f, 0.5f, 0.7f), 5);
            Rock(kit, mesh, new Vector3(-8.2f, 0f, -26.9f), new Vector3(0.45f, 0.3f, 0.5f), 6);
            Rock(kit, mesh, new Vector3(-26f, 0f, -24f), new Vector3(0.9f, 0.6f, 1f), 7);
        }

        private static void Rock(ArenaKit kit, MeshBuilder mesh, Vector3 foot, Vector3 radii, int index)
        {
            mesh.Offset(kit.UvJitter());
            mesh.Rock(foot + Vector3.up * (radii.y * 0.35f), radii, kit.Seed + 100 + index, 0.32f, 0.35f);
            kit.Obstacles.Add(foot, Mathf.Max(radii.x, radii.z) * 0.95f);
        }

        private static void BuildPalisades(ArenaKit kit, MeshBuilder mesh)
        {
            for (var i = 0; i < _westStakes.Length; i++)
            {
                Palisade(kit, mesh, -StakeX, _westStakes[i], -1f);
            }
            for (var i = 0; i < _eastStakes.Length; i++)
            {
                Palisade(kit, mesh, StakeX, _eastStakes[i], 1f);
            }
        }

        private static void Palisade(ArenaKit kit, MeshBuilder mesh, float x, Vector2 span, float outward)
        {
            var random = kit.Random;
            mesh.Submesh(0);
            var z = span.x;
            while (z <= span.y)
            {
                var lean = new Vector3(outward * random.Range(0.18f, 0.42f), 1f, random.Range(-0.08f, 0.08f));
                var foot = new Vector3(x + random.Range(-0.06f, 0.06f), 0f, z);
                SetDressing.Stake(mesh, foot, lean, random.Range(1.9f, 2.7f), random.Range(0.1f, 0.14f), random.Range(0f, 1f));
                z += random.Range(0.27f, 0.36f);
            }
            mesh.Place(Vector3.zero);
            var bind = new Vector3(x + outward * 0.32f, 1.05f, 0f);
            mesh.Beam(new Vector3(bind.x, bind.y, span.x - 0.1f), new Vector3(bind.x, bind.y + 0.05f, span.y + 0.1f), 0.1f, 0.1f);
            mesh.Submesh(1);
            mesh.Beam(new Vector3(bind.x, bind.y + 0.25f, span.x), new Vector3(bind.x, bind.y + 0.2f, span.y), 0.03f, 0.03f);
            mesh.Submesh(0);
        }

        private static void BuildSouthWood(ArenaKit kit, MeshBuilder mesh)
        {
            var random = kit.Random;
            mesh.Submesh(0);
            StakeRow(mesh, random, new Vector3(-20.5f, 0f, -27.6f), new Vector3(-15.5f, 0f, -28.4f));
            StakeRow(mesh, random, new Vector3(13.8f, 0f, -27.8f), new Vector3(18.6f, 0f, -26.8f));
            kit.Obstacles.AddLine(new Vector3(-20.5f, 0f, -27.6f), new Vector3(-15.5f, 0f, -28.4f), 0.4f);
            kit.Obstacles.AddLine(new Vector3(13.8f, 0f, -27.8f), new Vector3(18.6f, 0f, -26.8f), 0.4f);
            SetDressing.Wheel(mesh, new Vector3(-9f, 0.26f, -26.4f), Quaternion.Euler(-70f, 25f, 0f), 0.62f, 0.12f, 10, 0x25, 0, 1);
            kit.Obstacles.Add(new Vector3(-9f, 0f, -26.4f), 0.65f);
            mesh.Submesh(0);
            mesh.Place(Vector3.zero);
            var log = new Vector3(10.4f, 0.24f, -25.9f);
            var axis = new Vector3(1f, 0.02f, 0.18f).normalized;
            mesh.Spike(log, axis, 3.3f, 0.28f, 0.22f, 8, 0.3f, true);
            mesh.Spike(log + axis * 1.2f + Vector3.up * 0.15f, new Vector3(0.3f, 0.8f, -0.4f), 0.7f, 0.07f, 0.01f, 5, 0f, false);
            mesh.Spike(log + axis * 2.4f, new Vector3(-0.2f, 0.4f, 0.9f), 0.9f, 0.06f, 0.01f, 5, 0f, false);
            kit.Obstacles.AddLine(log, log + axis * 3.3f, 0.35f);
        }

        private static void StakeRow(MeshBuilder mesh, SeededRandom random, Vector3 from, Vector3 to)
        {
            var count = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(from, to) / 0.55f));
            for (var i = 0; i <= count; i++)
            {
                if (random.Value() < 0.18f)
                {
                    continue;
                }
                var foot = Vector3.Lerp(from, to, (float)i / count) + new Vector3(random.Range(-0.1f, 0.1f), 0f, random.Range(-0.12f, 0.12f));
                var lean = new Vector3(random.Range(-0.15f, 0.15f), 1f, -random.Range(0.25f, 0.5f));
                SetDressing.Stake(mesh, foot, lean, random.Range(0.8f, 1.35f), random.Range(0.08f, 0.11f), random.Range(0f, 1f));
            }
            mesh.Place(Vector3.zero);
        }

        private static void BuildTrees(ArenaKit kit, MeshBuilder mesh)
        {
            Tree(kit, mesh, new Vector3(-29.4f, 0f, -11.5f), 7.2f, 1);
            Tree(kit, mesh, new Vector3(-29.8f, 0f, 8.4f), 8.4f, 2);
            Tree(kit, mesh, new Vector3(-29.6f, 0f, 17f), 6.2f, 3);
            Tree(kit, mesh, new Vector3(29.3f, 0f, -18.5f), 7.8f, 4);
            Tree(kit, mesh, new Vector3(29.9f, 0f, 3.2f), 6.6f, 5);
            Tree(kit, mesh, new Vector3(28.9f, 0f, 9.8f), 8.8f, 6);
            Tree(kit, mesh, new Vector3(-11.5f, 0f, -0.5f), 6.4f, 7);
        }

        private static void Tree(ArenaKit kit, MeshBuilder mesh, Vector3 root, float height, int index)
        {
            SetDressing.DeadTree(mesh, root, height, kit.Seed * 3 + index * 17);
            mesh.Place(Vector3.zero);
            kit.Obstacles.Add(root, 0.5f);
        }
    }
}
