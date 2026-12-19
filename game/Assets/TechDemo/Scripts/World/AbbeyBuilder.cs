using UnityEngine;

namespace TechDemo
{
    public static class AbbeyBuilder
    {
        private const float WallZ = 31.8f;
        private const float WallThickness = 1.3f;
        private const float FrontZ = WallZ - WallThickness * 0.5f;
        private const float ArcadeZ = 26f;
        private const float Shift = WorldLayout.NorthZ - 1.7f - WallZ;
        private const float MainWallWestX = -27.6f;
        private const float MainWallEastX = 21.6f;

        private static readonly Vector3 Offset = new Vector3(0f, 0f, Shift);

        private static readonly float[] _buttressX = { -24f, -17f, -10f, -3f, 4f, 11f, 18f };
        private static readonly float[] _buttressHeight = { 7.4f, 8.2f, 4.1f, 9.6f, 9f, 3.3f, 2.1f };
        private static readonly bool[] _buttressPinnacle = { true, true, false, true, true, false, false };
        private static readonly float[] _pillarX = { -22f, -17f, -12f, -7f, -2f, 3f, 8f, 13f };
        private static readonly float[] _pillarHeight = { 2.4f, 7.4f, 7.4f, 1.3f, 4.8f, 0.7f, 5.6f, 3f };
        private static readonly Vector3[] _frontFaces =
        {
            new Vector3(-25.75f, 3.7f, 3f), new Vector3(-20.5f, 7.1f, 2.4f), new Vector3(-16.3f, 2f, 3f), new Vector3(-10.7f, 2f, 3f),
            new Vector3(-6.5f, 7.1f, 1.5f), new Vector3(0.5f, 7.1f, 2.8f), new Vector3(7.5f, 7.1f, 2.4f), new Vector3(14.5f, 7.1f, 1.8f),
            new Vector3(19.75f, 3.7f, 2.2f)
        };

        public static void Build(ArenaKit kit)
        {
            var materials = kit.Materials;
            var stone = ArenaMaterials.Set(materials.Stone, materials.StoneDark);
            var mesh = kit.Mesh;
            mesh.Begin(2);
            mesh.Tile(2.2f);
            BuildMainWall(kit, mesh);
            BuildButtresses(kit, mesh);
            BuildTransepts(kit, mesh);
            kit.Piece("Abbey", kit.StaticRoot, Offset, Quaternion.identity, mesh.ToMesh("Abbey"), stone, true, true);
            mesh.Begin(2);
            mesh.Tile(2f);
            BuildArcade(kit, mesh);
            kit.Piece("Arcade", kit.StaticRoot, Offset, Quaternion.identity, mesh.ToMesh("Arcade"), stone, true, true);
            mesh.Begin(2);
            mesh.Tile(2.4f);
            BuildBellTower(kit, mesh);
            BuildCloister(kit, mesh);
            kit.Piece("Abbey Back", kit.StaticRoot, Offset, Quaternion.identity, mesh.ToMesh("Abbey Back"), stone, true, false);
            mesh.Begin(1);
            mesh.Tile(1.4f);
            BuildRubble(kit, mesh);
            kit.Piece("Abbey Rubble", kit.StaticRoot, Offset, Quaternion.identity, mesh.ToMesh("Abbey Rubble"), ArenaMaterials.Set(materials.StoneDark), true, true);
            mesh.Begin(1);
            mesh.Tile(0.8f);
            BuildGraves(kit, mesh);
            kit.Piece("Graves", kit.StaticRoot, Offset, Quaternion.identity, mesh.ToMesh("Graves"), ArenaMaterials.Set(materials.WoodDark), true, false);
            Climbable(kit);
        }

        private static void Climbable(ArenaKit kit)
        {
            for (var i = 0; i < _frontFaces.Length; i++)
            {
                var face = _frontFaces[i];
                kit.Climbs.Add(ClimbSpot.Wall(kit.ClimbGroup(), new Vector3(face.x, 0f, FrontZ - 0.42f) + Offset, Vector3.back, face.y, face.z));
            }
            for (var i = 0; i < _buttressX.Length; i++)
            {
                kit.Climbs.Add(ClimbSpot.Post(kit.ClimbGroup(), new Vector3(_buttressX[i], 0f, FrontZ - 0.9f) + Offset, 0.75f, Mathf.Min(_buttressHeight[i], 3.4f)));
            }
            for (var i = 0; i < _pillarX.Length; i++)
            {
                kit.Climbs.Add(ClimbSpot.Post(kit.ClimbGroup(), new Vector3(_pillarX[i], 0f, ArcadeZ) + Offset, 0.62f, Mathf.Min(_pillarHeight[i], 3.6f)));
            }
        }

        public static Vector3 PortalPosition => new Vector3(-13.5f, 0f, WallZ - 2.2f + Shift);

        public static Vector3 CloisterPosition => new Vector3(4.5f, 0f, ArcadeZ - 2f + Shift);

        private static void Block(ArenaKit kit, Vector3 local, float radius)
        {
            kit.Obstacles.Add(local + Offset, radius);
        }

        private static void BlockLine(ArenaKit kit, Vector3 from, Vector3 to, float radius)
        {
            kit.Obstacles.AddLine(from + Offset, to + Offset, radius);
        }

        private static void BuildMainWall(ArenaKit kit, MeshBuilder mesh)
        {
            var seed = kit.Seed;
            mesh.Submesh(0);
            var stub = RuinWallShape.Plain(3.7f, WallThickness, 6.2f, 0.6f, seed + 1);
            stub.Slope = -2f;
            Wall(mesh, new Vector3(-25.75f, 0f, WallZ), Quaternion.identity, stub);
            WindowBay(mesh, -20.5f, 2.4f, RuinWallShape.Plain(7.1f, WallThickness, 8.4f, 0.7f, seed + 2).WithArch(2.1f, 5.6f, 1f, 0f));
            var portal = RuinWallShape.Plain(7.1f, WallThickness, 9f, 0.8f, seed + 3).WithArch(3f, 3.8f, 1f, 0f).WithNotch(0.3f, 2f, 2.2f);
            Wall(mesh, new Vector3(-13.5f, 0f, WallZ), Quaternion.identity, portal);
            var collapsed = RuinWallShape.Plain(7.1f, WallThickness, 1.5f, 0.6f, seed + 4);
            collapsed.Slope = 1.2f;
            Wall(mesh, new Vector3(-6.5f, 0f, WallZ), Quaternion.identity, collapsed);
            var gable = RuinWallShape.Plain(7.1f, 1.5f, 10.5f, 0.5f, seed + 5).WithArch(3.2f, 7f, 1.15f, 0f).WithNotch(-0.28f, 1.8f, 3.5f);
            gable.Gable = 3f;
            WindowBay(mesh, 0.5f, 2.8f, gable);
            WindowBay(mesh, 7.5f, 2.4f, RuinWallShape.Plain(7.1f, WallThickness, 6.5f, 0.9f, seed + 6).WithArch(2.1f, 5.2f, 1f, 0f).WithNotch(0.05f, 2.6f, 3.2f));
            var low = RuinWallShape.Plain(7.1f, WallThickness, 3.4f, 0.8f, seed + 7).WithArch(1.8f, 2f, 0.75f, -1.2f);
            low.Slope = -1.5f;
            Wall(mesh, new Vector3(14.5f, 0f, WallZ), Quaternion.identity, low);
            var end = RuinWallShape.Plain(3.7f, WallThickness, 2.2f, 0.5f, seed + 8);
            end.Slope = -1.6f;
            Wall(mesh, new Vector3(19.75f, 0f, WallZ), Quaternion.identity, end);
            mesh.Submesh(1);
            mesh.Place(Vector3.zero);
            mesh.Box(new Vector3(-21.25f, 0.25f, FrontZ - 0.12f), new Vector3(12.5f, 0.5f, 0.5f), false);
            mesh.Box(new Vector3(4.8f, 0.25f, FrontZ - 0.12f), new Vector3(33.4f, 0.5f, 0.5f), false);
            BlockLine(kit, new Vector3(MainWallWestX, 0f, WallZ), new Vector3(MainWallEastX, 0f, WallZ), WallThickness * 0.5f + 0.2f);
        }

        private static void WindowBay(MeshBuilder mesh, float x, float sill, RuinWallShape upper)
        {
            mesh.Submesh(0);
            mesh.Place(new Vector3(x, 0f, WallZ));
            mesh.Box(new Vector3(0f, sill * 0.5f, 0f), new Vector3(upper.Width, sill, upper.Thickness), false);
            mesh.Submesh(1);
            mesh.Box(new Vector3(upper.OpeningCenter, sill + 0.08f, -upper.Thickness * 0.5f - 0.08f), new Vector3(upper.OpeningWidth + 0.5f, 0.16f, 0.35f), true);
            mesh.Submesh(0);
            upper.Base = sill;
            RuinWall.Build(mesh, upper);
        }

        private static void Wall(MeshBuilder mesh, Vector3 position, Quaternion rotation, RuinWallShape shape)
        {
            mesh.Place(position, rotation);
            RuinWall.Build(mesh, shape);
        }

        private static void BuildButtresses(ArenaKit kit, MeshBuilder mesh)
        {
            for (var i = 0; i < _buttressX.Length; i++)
            {
                var x = _buttressX[i];
                var height = _buttressHeight[i];
                mesh.Place(new Vector3(x, 0f, FrontZ));
                mesh.Submesh(0);
                var tiers = height > 6f ? 3 : height > 3f ? 2 : 1;
                var depth = 2f;
                var bottom = 0f;
                var width = 1.3f;
                for (var t = 0; t < tiers; t++)
                {
                    var top = t == tiers - 1 ? height : bottom + height / tiers;
                    var sink = t == 0 ? 0f : 0.5f;
                    var span = top - bottom + sink;
                    mesh.Slope(new Vector3(0f, bottom - sink, -depth * 0.5f + 0.15f), width, depth + 0.3f, span - Mathf.Min(0.45f, depth * 0.25f), span);
                    bottom = top;
                    depth *= 0.68f;
                    width *= 0.92f;
                }
                if (_buttressPinnacle[i])
                {
                    mesh.Submesh(1);
                    var z = -depth * 0.5f;
                    mesh.Box(new Vector3(0f, height + 0.45f, z), new Vector3(0.62f, 1.4f, 0.62f), false);
                    mesh.Spike(new Vector3(0f, height + 1.15f, z), Vector3.up, 1.7f, 0.5f, 0f, 4, Mathf.PI * 0.25f, false);
                }
                Block(kit, new Vector3(x, 0f, FrontZ - 1.05f), 1.15f);
            }
        }

        private static void BuildTransepts(ArenaKit kit, MeshBuilder mesh)
        {
            mesh.Submesh(0);
            var west = RuinWallShape.Plain(9.4f, 1.1f, 5.2f, 0.7f, kit.Seed + 21).WithArch(1.6f, 2.2f, 1f, -1.5f);
            west.Slope = 3f;
            Wall(mesh, new Vector3(-28.2f, 0f, 27.1f), Quaternion.Euler(0f, -90f, 0f), west);
            BlockLine(kit, new Vector3(-28.2f, 0f, 22.8f), new Vector3(-28.2f, 0f, 31f), 0.8f);
            var east = RuinWallShape.Plain(6.8f, 1f, 2.8f, 0.6f, kit.Seed + 22);
            east.Slope = -1.5f;
            Wall(mesh, new Vector3(21.6f, 0f, 28.4f), Quaternion.Euler(0f, 90f, 0f), east);
            BlockLine(kit, new Vector3(21.6f, 0f, 25.4f), new Vector3(21.6f, 0f, 31f), 0.7f);
        }

        private static void BuildArcade(ArenaKit kit, MeshBuilder mesh)
        {
            for (var i = 0; i < _pillarX.Length; i++)
            {
                var x = _pillarX[i];
                var height = _pillarHeight[i];
                var foot = new Vector3(x, 0f, ArcadeZ);
                mesh.Place(Vector3.zero);
                mesh.Submesh(1);
                mesh.Box(foot + new Vector3(0f, 0.25f, 0f), new Vector3(1.35f, 0.5f, 1.35f), false);
                mesh.Submesh(0);
                if (height >= 5f)
                {
                    mesh.Shaft(foot + Vector3.up * 0.5f, 0.5f, height - 0.5f, 8, 0f, 0f, kit.Seed + i, Mathf.PI / 8f);
                    mesh.Submesh(1);
                    mesh.Box(foot + new Vector3(0f, height + 0.12f, 0f), new Vector3(1f, 0.3f, 1f), false);
                    mesh.Box(foot + new Vector3(0f, height + 0.45f, 0f), new Vector3(1.35f, 0.36f, 1.35f), true);
                }
                else
                {
                    mesh.Shaft(foot + Vector3.up * 0.5f, 0.5f, Mathf.Max(0.3f, height - 0.5f), 8, 0.35f, 0.3f, kit.Seed + i, Mathf.PI / 8f);
                }
                Block(kit, foot, 0.8f);
            }
            mesh.Submesh(0);
            var arch = RuinWallShape.Plain(6.2f, 0.8f, 11f, 0.45f, kit.Seed + 31).WithArch(4.6f, 7.65f, 0.6f, 0f).WithNotch(0.3f, 1.5f, 1.8f);
            arch.Base = 7.65f;
            Wall(mesh, new Vector3(-14.5f, 0f, ArcadeZ), Quaternion.identity, arch);
            mesh.Place(Vector3.zero);
            SetDressing.Drum(mesh, new Vector3(-5.2f, 0.42f, 24.3f), new Vector3(1f, 0f, 0.3f), 0.48f, 1.1f, 0.3f);
            SetDressing.Drum(mesh, new Vector3(-3.7f, 0.42f, 23.4f), new Vector3(0.2f, 0f, 1f), 0.48f, 0.9f, 0.7f);
            SetDressing.Drum(mesh, new Vector3(1.4f, 0.42f, 24.7f), new Vector3(1f, 0f, -0.4f), 0.48f, 1.2f, 0.1f);
            SetDressing.Drum(mesh, new Vector3(9.6f, 0.4f, 23.8f), new Vector3(0.6f, 0.05f, 1f), 0.45f, 1f, 0.5f);
            Block(kit, new Vector3(-5.2f, 0f, 24.3f), 0.75f);
            Block(kit, new Vector3(-3.7f, 0f, 23.4f), 0.7f);
            Block(kit, new Vector3(1.4f, 0f, 24.7f), 0.8f);
            Block(kit, new Vector3(9.6f, 0f, 23.8f), 0.7f);
        }

        private static void BuildBellTower(ArenaKit kit, MeshBuilder mesh)
        {
            var center = new Vector3(-13.5f, 0f, 38.2f);
            var y = BackdropBuilder.Height(center.x, center.z - 2.2f + Shift) - 0.6f;
            const float half = 2.3f;
            const float thickness = 0.75f;
            mesh.Submesh(0);
            mesh.Place(new Vector3(center.x, y, center.z - half + thickness * 0.5f));
            mesh.Box(new Vector3(0f, 5f, 0f), new Vector3(half * 2f, 10f, thickness), false);
            var belfry = RuinWallShape.Plain(half * 2f, thickness, 15f, 0.5f, kit.Seed + 41).WithArch(1.4f, 11.8f, 1f, 0f);
            belfry.Base = 10f;
            belfry.Slope = -3.2f;
            RuinWall.Build(mesh, belfry);
            var back = RuinWallShape.Plain(half * 2f, thickness, 15.5f, 0.6f, kit.Seed + 42);
            back.Slope = 2f;
            Wall(mesh, new Vector3(center.x, y, center.z + half - thickness * 0.5f), Quaternion.Euler(0f, 180f, 0f), back);
            var west = RuinWallShape.Plain(half * 2f, thickness, 14.5f, 0.6f, kit.Seed + 43);
            west.Slope = -2.6f;
            Wall(mesh, new Vector3(center.x - half + thickness * 0.5f, y, center.z), Quaternion.Euler(0f, 90f, 0f), west);
            var east = RuinWallShape.Plain(half * 2f, thickness, 13.2f, 0.6f, kit.Seed + 44);
            east.Slope = 2.4f;
            Wall(mesh, new Vector3(center.x + half - thickness * 0.5f, y, center.z), Quaternion.Euler(0f, -90f, 0f), east);
            mesh.Submesh(1);
            mesh.Place(Vector3.zero);
            mesh.Box(new Vector3(center.x, y + 10.05f, center.z - half - 0.05f), new Vector3(half * 2f + 0.3f, 0.3f, 0.35f), true);
            mesh.Box(new Vector3(center.x, y + 0.5f, center.z), new Vector3(half * 2f + 0.6f, 1f, half * 2f + 0.6f), false);
        }

        private static void BuildCloister(ArenaKit kit, MeshBuilder mesh)
        {
            mesh.Submesh(0);
            var left = RuinWallShape.Plain(10f, 0.9f, 4.4f, 1f, kit.Seed + 51).WithArch(2.2f, 2.4f, 0.9f, 1.5f).WithNotch(-0.2f, 2f, 1.6f);
            var y = BackdropBuilder.Height(0f, 37f + Shift) - 0.5f;
            Wall(mesh, new Vector3(0f, y, 37.4f), Quaternion.identity, left);
            var right = RuinWallShape.Plain(8f, 0.9f, 3f, 0.9f, kit.Seed + 52);
            right.Slope = -1.6f;
            var y2 = BackdropBuilder.Height(10f, 37f + Shift) - 0.5f;
            Wall(mesh, new Vector3(10.5f, y2, 37.8f), Quaternion.Euler(0f, -8f, 0f), right);
        }

        private static void BuildRubble(ArenaKit kit, MeshBuilder mesh)
        {
            var random = kit.Random;
            SetDressing.Rubble(mesh, random, new Vector3(-6.5f, 0f, 29.4f), 2.2f, 9, 5, kit.Seed + 61);
            SetDressing.Rubble(mesh, random, new Vector3(15.2f, 0f, 29.6f), 1.5f, 5, 3, kit.Seed + 62);
            SetDressing.Rubble(mesh, random, new Vector3(-25.2f, 0f, 27.6f), 1.4f, 5, 3, kit.Seed + 63);
            SetDressing.Rubble(mesh, random, new Vector3(2.6f, 0f, 24.9f), 0.9f, 3, 2, kit.Seed + 64);
            SetDressing.Rubble(mesh, random, new Vector3(-13.5f, 0f, 30.1f), 0.8f, 3, 2, kit.Seed + 65);
            mesh.Place(Vector3.zero);
            Block(kit, new Vector3(-6.5f, 0f, 29.4f), 2f);
            Block(kit, new Vector3(15.2f, 0f, 29.6f), 1.4f);
            Block(kit, new Vector3(-25.2f, 0f, 27.6f), 1.3f);
            Block(kit, new Vector3(2.6f, 0f, 24.9f), 0.9f);
        }

        private static void BuildGraves(ArenaKit kit, MeshBuilder mesh)
        {
            var random = kit.Random;
            for (var i = 0; i < 5; i++)
            {
                var foot = new Vector3(-22.6f + i * 1.25f + random.Range(-0.2f, 0.2f), 0f, 20.6f + random.Range(-0.5f, 0.5f) + (i & 1) * 0.9f);
                SetDressing.GraveCross(mesh, foot, random.Range(1f, 1.35f), random.Range(-9f, 9f), random.Range(-12f, 12f));
                Block(kit, foot, 0.3f);
            }
            mesh.Place(Vector3.zero);
        }
    }
}
