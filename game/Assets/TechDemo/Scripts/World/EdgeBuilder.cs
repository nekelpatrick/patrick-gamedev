using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class EdgeBuilder
    {
        private const float SideX = WorldLayout.HalfWidth - 0.6f;
        private const float StakeX = WorldLayout.HalfWidth - 1.4f;

        private static readonly Vector2[] _westWalls = { new Vector2(-29f, -21f), new Vector2(-12f, -3f), new Vector2(14f, 25f), new Vector2(31f, 42f), new Vector2(55f, 64f), new Vector2(70f, 80f) };
        private static readonly Vector2[] _eastWalls = { new Vector2(-25f, -16f), new Vector2(-2f, 5f), new Vector2(17f, 27f), new Vector2(36f, 45f), new Vector2(57f, 67f), new Vector2(74f, 82f) };
        private static readonly Vector2[] _westStakes = { new Vector2(-19f, -14f), new Vector2(26f, 30f), new Vector2(65f, 69f) };
        private static readonly Vector2[] _eastStakes = { new Vector2(-30f, -26f), new Vector2(10.5f, 15f), new Vector2(50f, 55f) };

        public static void Build(ArenaKit kit)
        {
            var materials = kit.Materials;
            var random = new SeededRandom(kit.Seed * 11 + 5);
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(2f);
            BuildSideWalls(kit, mesh, random);
            kit.Piece("Edge Walls", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Edge Walls"), ArenaMaterials.Set(materials.Stone), true, true);
            mesh.Begin(1);
            mesh.Tile(1.6f);
            BuildFootRocks(kit, mesh, random);
            BuildSouthRocks(kit, mesh, random);
            kit.Piece("Edge Rocks", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Edge Rocks"), ArenaMaterials.Set(materials.StoneDark), true, true);
            mesh.Begin(2);
            mesh.Tile(1f);
            BuildPalisades(kit, mesh, random);
            kit.Piece("Edge Wood", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Edge Wood"), ArenaMaterials.Set(materials.WoodDark, materials.Iron), true, false);
            mesh.Begin(1);
            mesh.Tile(1.2f);
            BuildTrees(kit, mesh, random);
            kit.Piece("Edge Trees", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Edge Trees"), ArenaMaterials.Set(materials.WoodBlack), true, false);
        }

        private static void BuildSideWalls(ArenaKit kit, MeshBuilder mesh, SeededRandom random)
        {
            for (var i = 0; i < _westWalls.Length; i++)
            {
                SideWall(kit, mesh, random.Range(1.2f, 3.4f), random.Range(-1.2f, 1.2f), -SideX, WorldLayout.Scaled(_westWalls[i]), Quaternion.Euler(0f, -90f, 0f), kit.Seed + 70 + i);
            }
            for (var i = 0; i < _eastWalls.Length; i++)
            {
                SideWall(kit, mesh, random.Range(1.2f, 3.4f), random.Range(-1.2f, 1.2f), SideX, WorldLayout.Scaled(_eastWalls[i]), Quaternion.Euler(0f, 90f, 0f), kit.Seed + 80 + i);
            }
            mesh.Place(Vector3.zero);
        }

        private static void SideWall(ArenaKit kit, MeshBuilder mesh, float height, float slope, float x, Vector2 span, Quaternion rotation, int seed)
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

        private static void BuildFootRocks(ArenaKit kit, MeshBuilder mesh, SeededRandom random)
        {
            mesh.Place(Vector3.zero);
            for (var side = -1; side <= 1; side += 2)
            {
                var z = WorldLayout.SouthZ + random.Range(0.5f, 3f);
                var index = 0;
                while (z < WorldLayout.NorthZ - 2f)
                {
                    if (!NearWall(z, 2.5f))
                    {
                        var size = random.Range(1.1f, 2.4f);
                        var foot = new Vector3(side * random.Range(WorldLayout.HalfWidth - 1.6f, WorldLayout.HalfWidth - 0.2f), 0f, z);
                        var radii = new Vector3(size * random.Range(0.8f, 1.1f), size * random.Range(0.7f, 1.05f), size * random.Range(0.9f, 1.3f));
                        mesh.Offset(new Vector2(random.Value(), random.Value()));
                        mesh.Rock(foot + Vector3.up * (radii.y * 0.2f), radii, kit.Seed + 400 + index * 3 + side, 0.34f, 0.45f);
                        kit.Obstacles.Add(foot, Mathf.Max(radii.x, radii.z) * 0.9f);
                        index++;
                    }
                    z += random.Range(5f, 9f);
                }
            }
        }

        private static void BuildSouthRocks(ArenaKit kit, MeshBuilder mesh, SeededRandom random)
        {
            mesh.Place(Vector3.zero);
            var x = 3f - WorldLayout.HalfWidth;
            var index = 0;
            while (x < WorldLayout.HalfWidth - 3f)
            {
                var foot = new Vector3(x, 0f, WorldLayout.SouthZ + random.Range(0.3f, 1.4f));
                var dx = foot.x - WorldLayout.Camp.x;
                var dz = foot.z - WorldLayout.Camp.z;
                if (dx * dx + dz * dz > (WorldLayout.CampRadius + 1.5f) * (WorldLayout.CampRadius + 1.5f))
                {
                    var radii = new Vector3(random.Range(0.6f, 1.3f), random.Range(0.4f, 0.8f), random.Range(0.5f, 1f));
                    mesh.Offset(new Vector2(random.Value(), random.Value()));
                    mesh.Rock(foot + Vector3.up * (radii.y * 0.3f), radii, kit.Seed + 500 + index, 0.32f, 0.4f);
                    kit.Obstacles.Add(foot, Mathf.Max(radii.x, radii.z) * 0.9f);
                    index++;
                }
                x += random.Range(3.5f, 6.5f);
            }
        }

        private static void BuildPalisades(ArenaKit kit, MeshBuilder mesh, SeededRandom random)
        {
            for (var i = 0; i < _westStakes.Length; i++)
            {
                Palisade(kit, mesh, random, -StakeX, WorldLayout.Scaled(_westStakes[i]), -1f);
            }
            for (var i = 0; i < _eastStakes.Length; i++)
            {
                Palisade(kit, mesh, random, StakeX, WorldLayout.Scaled(_eastStakes[i]), 1f);
            }
            mesh.Place(Vector3.zero);
        }

        private static void Palisade(ArenaKit kit, MeshBuilder mesh, SeededRandom random, float x, Vector2 span, float outward)
        {
            mesh.Submesh(0);
            var z = span.x;
            while (z <= span.y)
            {
                if (random.Value() > 0.2f)
                {
                    var lean = new Vector3(outward * random.Range(0.18f, 0.42f), 1f, random.Range(-0.08f, 0.08f));
                    var foot = new Vector3(x + random.Range(-0.06f, 0.06f), 0f, z);
                    SetDressing.Stake(mesh, foot, lean, random.Range(1.6f, 2.7f), random.Range(0.1f, 0.14f), random.Range(0f, 1f));
                }
                z += random.Range(0.27f, 0.36f);
            }
            mesh.Place(Vector3.zero);
            var bind = new Vector3(x + outward * 0.32f, 1.05f, 0f);
            mesh.Beam(new Vector3(bind.x, bind.y, span.x - 0.1f), new Vector3(bind.x, bind.y + 0.05f, span.y + 0.1f), 0.1f, 0.1f);
            mesh.Submesh(1);
            mesh.Beam(new Vector3(bind.x, bind.y + 0.25f, span.x), new Vector3(bind.x, bind.y + 0.2f, span.y), 0.03f, 0.03f);
            mesh.Submesh(0);
        }

        private static void BuildTrees(ArenaKit kit, MeshBuilder mesh, SeededRandom random)
        {
            var count = 0;
            var z = WorldLayout.SouthZ + 4f;
            while (z < WorldLayout.NorthZ - 6f)
            {
                if (!NearWall(z, 3f))
                {
                    var side = (count & 1) == 0 ? -1f : 1f;
                    var root = new Vector3(side * random.Range(WorldLayout.HalfWidth - 3.4f, WorldLayout.HalfWidth - 2f), 0f, z);
                    var dx = root.x - WorldLayout.Camp.x;
                    var dz = root.z - WorldLayout.Camp.z;
                    if (dx * dx + dz * dz > 14f * 14f)
                    {
                        SetDressing.DeadTree(mesh, root, random.Range(6f, 9.5f), kit.Seed * 3 + count * 17);
                        kit.Obstacles.Add(root, 0.5f);
                    }
                    count++;
                }
                z += random.Range(6f, 11f);
            }
            mesh.Place(Vector3.zero);
        }

        private static bool NearWall(float z, float margin)
        {
            for (var w = 0; w < WorldLayout.RegionCount - 1; w++)
            {
                if (Mathf.Abs(z - WorldLayout.WallZ(w)) < margin)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
