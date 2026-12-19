using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class RegionDressing
    {
        private const int Wood = 0;
        private const int Iron = 1;
        private const int Cloth = 2;
        private const int Rock = 3;
        private const int Corpses = ArenaMaterials.DecalCorpses;
        private const int Templar = ArenaMaterials.DecalTemplar;
        private const int Bones = ArenaMaterials.DecalBones;
        private const float FireIntensity = 5.5f;
        private const float FireRange = 7.5f;
        private const float VillageFireShare = 0.3f;
        private const float S = WorldLayout.Scale;

        private static readonly Vector3[] _fieldClusters =
        {
            new Vector3(-17f, 1.1f, -3f), new Vector3(-3.5f, 0.9f, 4f), new Vector3(-13f, 1f, 6f), new Vector3(6.5f, 0.8f, -9f),
            new Vector3(24f, 0.9f, -10f), new Vector3(-23f, 0.95f, -16f), new Vector3(14f, 1f, 4.5f), new Vector3(-5f, 0.85f, -6.5f)
        };

        private static readonly Vector3[] _villageClusters =
        {
            new Vector3(16f, 1f, 24.5f), new Vector3(4.5f, 0.9f, 34f), new Vector3(-8.5f, 0.9f, 34.5f), new Vector3(-19.5f, 1f, 12f),
            new Vector3(17f, 0.9f, 10.5f), new Vector3(2.5f, 0.9f, 41f), new Vector3(-13f, 1f, 30f), new Vector3(24f, 1.1f, 34f)
        };

        private static readonly Vector3[] _abbeyClusters =
        {
            new Vector3(8.5f, 1.1f, 63f), new Vector3(-9.5f, 1f, 62.5f), new Vector3(13f, 1f, 73.5f), new Vector3(-12.5f, 1.1f, 70f),
            new Vector3(5f, 0.9f, 56.5f), new Vector3(-4f, 0.9f, 52.5f), new Vector3(18f, 1f, 51.5f), new Vector3(21f, 1.1f, 67f)
        };

        private static readonly Vector2[] _fieldDormant =
        {
            new Vector2(-12f, -11f), new Vector2(7f, -11.5f), new Vector2(-3f, -3f), new Vector2(13f, -1f),
            new Vector2(-19f, -4f), new Vector2(20.5f, -12f), new Vector2(2f, 3f), new Vector2(-10f, -14f)
        };

        private static readonly Vector2[] _villageDormant =
        {
            new Vector2(-2f, 25f), new Vector2(3f, 29f), new Vector2(-6f, 38f), new Vector2(5f, 18f),
            new Vector2(-14.5f, 23f), new Vector2(16f, 17f), new Vector2(21f, 30f), new Vector2(-20f, 32.5f)
        };

        private static readonly Vector2[] _abbeyDormant =
        {
            new Vector2(-20f, 57.5f), new Vector2(-16f, 63.5f), new Vector2(-24.5f, 61f), new Vector2(19f, 57.5f), new Vector2(23f, 62.5f),
            new Vector2(-6f, 60f), new Vector2(7f, 59.5f), new Vector2(-17f, 75.5f), new Vector2(16f, 69f), new Vector2(0f, 54f)
        };

        public static void Build(ArenaKit kit, PropYard yard)
        {
            var clusters = kit.Group("Thorn Clusters", kit.DynamicRoot);
            Fields(kit, yard, clusters);
            Village(kit, yard, clusters);
            Abbey(kit, yard, clusters);
        }

        private static void Fields(ArenaKit kit, PropYard yard, Transform clusters)
        {
            const int region = 0;
            var random = new SeededRandom(kit.Seed + 1001);
            var mesh = kit.Mesh;
            mesh.Begin(HouseRuin.Submeshes);
            mesh.Tile(1.6f);
            var farm = At(15f, 0f, -9f);
            kit.Points.AddSurvivor(region, HouseRuin.Build(kit, mesh, farm, -12f, 7f, 5f, -1.2f, kit.Seed + 11, true));
            kit.Points.AddSurvivor(region, HouseRuin.Build(kit, mesh, At(-21f, 0f, -12f), 24f, 5f, 4f, 0.6f, kit.Seed + 12, false));
            kit.Points.AddSurvivor(region, HouseRuin.Build(kit, mesh, At(22f, 0f, 2f), 30f, 5f, 4.2f, -0.4f, kit.Seed + 13, true));
            kit.Points.AddSurvivor(region, HouseRuin.Build(kit, mesh, At(-24f, 0f, 2.5f), -110f, 4.2f, 3.6f, 0.3f, kit.Seed + 14, false));
            kit.Piece("Field Ruins", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Field Ruins"), HouseRuin.Materials(kit), true, true);
            mesh.Begin(4);
            mesh.Tile(1f);
            Gibbet(kit, mesh, S * -3f, S * -9.5f, 15f);
            Cart(kit, mesh, S * -6f, S * -12.5f, 30f, 2);
            Cart(kit, mesh, S * 17.5f, S * -15.5f, -70f, 1);
            Cart(kit, mesh, S * 9f, S * 2.5f, 100f, 0);
            SetDressing.Fence(mesh, random, At(9f, 0f, -13.5f), At(20f, 0f, -16.5f), Wood);
            SetDressing.Fence(mesh, random, At(-15f, 0f, -7f), At(-25f, 0f, -5f), Wood);
            SetDressing.Fence(mesh, random, At(18f, 0f, -3f), At(27f, 0f, -5.5f), Wood);
            SetDressing.Fence(mesh, random, At(-27f, 0f, -14f), At(-27.5f, 0f, -22f), Wood);
            RagPole(kit, mesh, random, S * -14f, S * -8.5f);
            RagPole(kit, mesh, random, S * 11f, S * -4.5f);
            RagPole(kit, mesh, random, S * -18f, S * 4f);
            RagPole(kit, mesh, random, S * 24f, S * -17f);
            RagPole(kit, mesh, random, S * 5f, S * 5.5f);
            SetDressing.Shovel(mesh, At(6.2f, 0.75f, -1.95f), new Vector3(0.25f, 1f, -0.2f), 1.35f, Wood, Iron);
            Props(kit, mesh, "Field Props");
            mesh.Begin(2);
            mesh.Tile(1.4f);
            MassGrave(kit, mesh, random, At(4f, 0f, -4.5f), 9f, 2.6f);
            kit.Piece("Mass Grave", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Mass Grave"), ArenaMaterials.Set(kit.Materials.Earth, kit.Materials.PitFloor), true, false);
            mesh.Begin(1);
            mesh.Tile(1.2f);
            Tree(kit, mesh, S * -26f, S * -20f, 8.5f, 1);
            Tree(kit, mesh, S * 12.5f, S * -19.5f, 6.5f, 2);
            Tree(kit, mesh, S * -6.5f, S * 4.5f, 7.5f, 3);
            Tree(kit, mesh, S * -16f, S * -16f, 7f, 4);
            Tree(kit, mesh, S * 10.5f, S * -1f, 6f, 5);
            kit.Piece("Field Trees", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Field Trees"), ArenaMaterials.Set(kit.Materials.WoodBlack), true, false);
            Clusters(kit, clusters, _fieldClusters, 100);
            Dormant(kit, random, region, _fieldDormant);
            Decal(kit, random, S * -6f, S * -13.5f, Templar, 3f);
            Decal(kit, random, S * 13f, S * -13f, Corpses, 2.6f);
            Decal(kit, random, S * -17f, S * -8.5f, Corpses, 2.4f);
            Decal(kit, random, S * 19f, S * -2f, Corpses, 2.5f);
            Decal(kit, random, S * -3f, S * -8.8f, Bones, 2.2f);
            Decal(kit, random, S * 8.5f, S * -6.5f, Bones, 2f);
            Decal(kit, random, S * 0.5f, S * -6.5f, Templar, 2.8f);
            Decal(kit, random, S * -21f, S * -16.5f, Bones, 2.3f);
            Decal(kit, random, S * 24.5f, S * -8f, Corpses, 2.6f);
            Ring(kit, random, region, 6, 0.9f, 2.1f);
            Scatter(kit, random, region, 4);
            yard.AddCrate(At(12.4f, 0f, -12.6f), 14f, 1);
            yard.AddBarrel(At(13.6f, 0f, -13.4f), 0f, false);
            yard.AddBarrel(At(16f, 0f, -13.7f), 80f, true);
            yard.AddCrate(At(-19f, 0f, -15f), -22f, 0);
            yard.AddCrate(At(8.4f, 0f, 4.6f), 35f, 2);
            yard.AddBarrel(At(-22.5f, 0f, -0.8f), 0f, false);
        }

        private static void Village(ArenaKit kit, PropYard yard, Transform clusters)
        {
            const int region = 1;
            var random = new SeededRandom(kit.Seed + 2002);
            var mesh = kit.Mesh;
            mesh.Begin(HouseRuin.Submeshes);
            mesh.Tile(1.6f);
            var west = At(-9.5f, 0f, 22f);
            kit.Points.AddSurvivor(region, HouseRuin.Build(kit, mesh, At(-8.5f, 0f, 13.5f), -86f, 7f, 5f, 0.8f, kit.Seed + 21, true));
            kit.Points.AddSurvivor(region, HouseRuin.Build(kit, mesh, west, -95f, 6f, 4.6f, -0.5f, kit.Seed + 22, false));
            HouseRuin.Build(kit, mesh, At(-22f, 0f, 27f), -80f, 5f, 4f, 0f, kit.Seed + 23, true);
            kit.Points.AddSurvivor(region, HouseRuin.Build(kit, mesh, At(8.5f, 0f, 12.5f), 92f, 6.5f, 5f, 0.4f, kit.Seed + 24, true));
            HouseRuin.Build(kit, mesh, At(9.5f, 0f, 19.2f), 84f, 6f, 4.5f, 0f, kit.Seed + 25, false);
            HouseRuin.Build(kit, mesh, At(22f, 0f, 15f), 100f, 5f, 4f, 0.5f, kit.Seed + 26, false);
            HouseRuin.Build(kit, mesh, At(18.5f, 0f, 37f), 20f, 6f, 4.5f, -0.6f, kit.Seed + 27, true);
            kit.Piece("Village Ruins", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Village Ruins"), HouseRuin.ColdMaterials(kit), true, true);
            kit.Points.AddSurvivor(region, Chapel(kit, mesh, random, At(-15f, 0f, 39f)));
            mesh.Begin(4);
            mesh.Tile(1f);
            SetDressing.Well(mesh, At(-3.5f, 0f, 31f), 20f, Rock, Wood, Iron);
            Block(kit, S * -3.5f, S * 31f, 1.25f);
            kit.Climbs.Add(ClimbSpot.Post(kit.ClimbGroup(), At(-3.5f, 0f, 31f), 1.02f, 0.85f));
            Gibbet(kit, mesh, S * 4.5f, S * 24f, -20f);
            Gibbet(kit, mesh, S * -5.5f, S * 43f, 30f);
            Cart(kit, mesh, S * 4.5f, S * 16.5f, 10f, 0);
            Cart(kit, mesh, S * -16.5f, S * 18f, -40f, 2);
            Cart(kit, mesh, S * 15f, S * 44f, 120f, 1);
            SetDressing.Fence(mesh, random, At(-14f, 0f, 9.8f), At(-14.5f, 0f, 17.5f), Wood);
            SetDressing.Fence(mesh, random, At(14f, 0f, 9.8f), At(14.5f, 0f, 16f), Wood);
            SetDressing.Fence(mesh, random, At(-25f, 0f, 36f), At(-25.5f, 0f, 45f), Wood);
            RagPole(kit, mesh, random, S * -3.5f, S * 21.5f);
            RagPole(kit, mesh, random, S * 12.5f, S * 41f);
            RagPole(kit, mesh, random, S * -26f, S * 31f);
            RagPole(kit, mesh, random, S * 3.5f, S * 45f);
            Props(kit, mesh, "Village Props");
            mesh.Begin(1);
            mesh.Tile(1.2f);
            Tree(kit, mesh, S * -25f, S * 20f, 8f, 11);
            Tree(kit, mesh, S * 24.5f, S * 26f, 7.5f, 12);
            Tree(kit, mesh, S * -1f, S * 45.5f, 6.5f, 13);
            Tree(kit, mesh, S * 26f, S * 43f, 8.5f, 14);
            kit.Piece("Village Trees", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Village Trees"), ArenaMaterials.Set(kit.Materials.WoodBlack), true, false);
            Clusters(kit, clusters, _villageClusters, 200);
            Dormant(kit, random, region, _villageDormant);
            Decal(kit, random, S * 1f, S * 19f, Templar, 3f);
            Decal(kit, random, S * -2f, S * 37f, Templar, 2.9f);
            Decal(kit, random, S * -1f, S * 28.5f, Corpses, 2.7f);
            Decal(kit, random, S * -5f, S * 14f, Corpses, 2.4f);
            Decal(kit, random, S * 5.5f, S * 22f, Bones, 2.2f);
            Decal(kit, random, S * -15f, S * 39f, Bones, 2.6f);
            Decal(kit, random, S * -12f, S * 40.5f, Corpses, 2.4f);
            Decal(kit, random, S * -5f, S * 42f, Bones, 2.1f);
            Decal(kit, random, S * 20f, S * 20f, Corpses, 2.5f);
            Decal(kit, random, S * -21f, S * 22f, Bones, 2.2f);
            Ring(kit, random, region, 6, 1f, 2.3f);
            Scatter(kit, random, region, 3);
            yard.AddBarrel(At(-6f, 0f, 28.5f), 0f, false);
            yard.AddBarrel(At(-6.9f, 0f, 29.3f), 60f, true);
            yard.AddCrate(At(-5.2f, 0f, 33.5f), 18f, 1);
            yard.AddCrate(At(6f, 0f, 9.6f), -12f, 0);
            yard.AddBarrel(At(-5.5f, 0f, 16.5f), 20f, true);
            yard.AddBarrel(At(2f, 0f, 44.5f), 0f, false);
            yard.AddCrate(At(16.5f, 0f, 41f), 33f, 2);
        }

        private static void Abbey(ArenaKit kit, PropYard yard, Transform clusters)
        {
            const int region = 2;
            var random = new SeededRandom(kit.Seed + 3003);
            var mesh = kit.Mesh;
            mesh.Begin(4);
            mesh.Tile(1f);
            Graveyard(kit, mesh, random, At(-20f, 0f, 60f), 4, 4, 2.6f, 2.8f, 0);
            Graveyard(kit, mesh, random, At(19.5f, 0f, 60f), 3, 3, 2.7f, 2.9f, 1);
            mesh.Place(Vector3.zero);
            mesh.Submesh(Rock);
            SetDressing.Rubble(mesh, random, At(-8f, 0f, 57.5f), 1.4f, 5, 3, kit.Seed + 31);
            SetDressing.Rubble(mesh, random, At(9.5f, 0f, 54.5f), 1.2f, 4, 3, kit.Seed + 32);
            SetDressing.Rubble(mesh, random, At(-20f, 0f, 71.5f), 1.6f, 5, 4, kit.Seed + 33);
            SetDressing.Rubble(mesh, random, At(18.5f, 0f, 72.5f), 1.3f, 4, 3, kit.Seed + 34);
            SetDressing.Drum(mesh, At(-6.4f, 0.45f, 66f), new Vector3(1f, 0f, 0.35f), 0.48f, 1.2f, 0.2f);
            SetDressing.Drum(mesh, At(6.8f, 0.42f, 66.5f), new Vector3(0.3f, 0f, 1f), 0.46f, 1f, 0.6f);
            mesh.Place(Vector3.zero);
            Block(kit, S * -8f, S * 57.5f, 1.3f);
            Block(kit, S * 9.5f, S * 54.5f, 1.1f);
            Block(kit, S * -20f, S * 71.5f, 1.5f);
            Block(kit, S * 18.5f, S * 72.5f, 1.2f);
            Block(kit, S * -6.4f, S * 66f, 0.75f);
            Block(kit, S * 6.8f, S * 66.5f, 0.7f);
            RagPole(kit, mesh, random, S * -11f, S * 53f);
            RagPole(kit, mesh, random, S * 13.5f, S * 66f);
            Props(kit, mesh, "Abbey Grounds");
            mesh.Begin(2);
            mesh.Tile(1.2f);
            OpenGraves(mesh, random, At(-20f, 0f, 60f), 4, 4, 2.6f, 2.8f);
            OpenGraves(mesh, random, At(19.5f, 0f, 60f), 3, 3, 2.7f, 2.9f);
            kit.Piece("Open Graves", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Open Graves"), ArenaMaterials.Set(kit.Materials.Earth, kit.Materials.PitFloor), true, false);
            mesh.Begin(1);
            mesh.Tile(1.2f);
            Tree(kit, mesh, S * -27f, S * 52f, 8.5f, 21);
            Tree(kit, mesh, S * 27.5f, S * 55f, 7.5f, 22);
            Tree(kit, mesh, S * -23.5f, S * 74f, 9f, 23);
            Tree(kit, mesh, S * 23f, S * 75f, 8f, 24);
            Tree(kit, mesh, S * -2.5f, S * 50.5f, 6f, 25);
            kit.Piece("Abbey Trees", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Abbey Trees"), ArenaMaterials.Set(kit.Materials.WoodBlack), true, false);
            kit.Points.AddSurvivor(region, AbbeyBuilder.PortalPosition);
            kit.Points.AddSurvivor(region, AbbeyBuilder.CloisterPosition);
            kit.Points.AddSurvivor(region, At(-22f, 0f, 77f));
            kit.Points.AddSurvivor(region, At(18.5f, 0f, 77.5f));
            Clusters(kit, clusters, _abbeyClusters, 300);
            Dormant(kit, random, region, _abbeyDormant);
            Decal(kit, random, S * -3f, S * 63f, Templar, 3f);
            Decal(kit, random, S * 4.5f, S * 76.5f, Templar, 2.9f);
            Decal(kit, random, S * -8f, S * 80.5f, Corpses, 2.6f);
            Decal(kit, random, S * 9f, S * 80f, Corpses, 2.5f);
            Decal(kit, random, S * -18f, S * 66.5f, Bones, 2.3f);
            Decal(kit, random, S * 17f, S * 64.5f, Bones, 2.2f);
            Decal(kit, random, S * 0f, S * 58.5f, Corpses, 2.6f);
            Decal(kit, random, S * 12f, S * 59.5f, Bones, 2.1f);
            Ring(kit, random, region, 8, 1f, 2.6f);
            Scatter(kit, random, region, 3);
            yard.AddCrate(At(-9f, 0f, 82f), 9f, 2);
            yard.AddBarrel(At(-10.2f, 0f, 81.2f), 0f, false);
            yard.AddCrate(At(6f, 0f, 81.5f), -14f, 1);
            yard.AddBarrel(At(-20f, 0f, 79f), 30f, true);
            yard.AddCrate(At(16f, 0f, 78f), 21f, 0);
        }

        private static Vector3 Chapel(ArenaKit kit, MeshBuilder mesh, SeededRandom random, Vector3 center)
        {
            mesh.Begin(3);
            mesh.Tile(2f);
            var seed = kit.Seed + 77;
            var south = RuinWallShape.Plain(12f, 0.8f, 4.6f, 0.7f, seed).WithArch(1.8f, 2.3f, 1f, -2.2f).WithNotch(0.3f, 3f, 2.4f);
            mesh.Place(center + new Vector3(0f, 0f, -3.2f), Quaternion.identity);
            RuinWall.Build(mesh, south);
            var north = RuinWallShape.Plain(12f, 0.8f, 5.8f, 0.8f, seed + 1).WithArch(1.2f, 3.2f, 1f, 2.5f);
            north.Slope = 1.5f;
            mesh.Place(center + new Vector3(0f, 0f, 3.2f), Quaternion.identity);
            RuinWall.Build(mesh, north);
            var gable = RuinWallShape.Plain(6.4f, 0.9f, 6.2f, 0.5f, seed + 2).WithArch(1.1f, 3.6f, 1f, 0f);
            gable.Gable = 2.4f;
            mesh.Place(center + new Vector3(-6f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            RuinWall.Build(mesh, gable);
            var east = RuinWallShape.Plain(6.4f, 0.9f, 1.8f, 0.9f, seed + 3);
            east.Slope = -1.2f;
            mesh.Place(center + new Vector3(6f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            RuinWall.Build(mesh, east);
            mesh.Place(Vector3.zero);
            mesh.Submesh(1);
            SetDressing.Rubble(mesh, random, center + new Vector3(3.5f, 0f, 0.5f), 2f, 7, 5, seed + 4);
            SetDressing.Rubble(mesh, random, center + new Vector3(-2.5f, 0f, 1.5f), 1.4f, 4, 3, seed + 5);
            SetDressing.Rubble(mesh, random, center + new Vector3(7.5f, 0f, -1f), 1.2f, 4, 2, seed + 6);
            mesh.Place(Vector3.zero);
            mesh.Submesh(2);
            for (var i = 0; i < 4; i++)
            {
                var x = -4.5f + i * 2.6f + random.Range(-0.4f, 0.4f);
                var from = center + new Vector3(x, 0.15f, random.Range(-2.6f, -1.2f));
                var to = center + new Vector3(x + random.Range(-1.2f, 1.2f), random.Range(0.8f, 3.4f), random.Range(1.4f, 2.9f));
                mesh.Beam(from, to, 0.22f, 0.2f);
            }
            mesh.Beam(center + new Vector3(-5.8f, 5.6f, 0f), center + new Vector3(-1.5f, 0.3f, 0.6f), 0.26f, 0.24f);
            kit.Piece("Chapel", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Chapel"), ArenaMaterials.Set(kit.Materials.Stone, kit.Materials.StoneDark, kit.Materials.WoodCharred), true, true);
            Block(kit, center.x - 4f, center.z, 3.5f);
            Block(kit, center.x, center.z, 3.5f);
            Block(kit, center.x + 4f, center.z, 3.5f);
            kit.Climbs.Add(ClimbSpot.Wall(kit.ClimbGroup(), center + new Vector3(-4.6f, 0f, -3.7f), Vector3.back, 2.8f, 3.2f));
            kit.Climbs.Add(ClimbSpot.Wall(kit.ClimbGroup(), center + new Vector3(2.4f, 0f, -3.7f), Vector3.back, 7.2f, 2.6f));
            kit.Climbs.Add(ClimbSpot.Wall(kit.ClimbGroup(), center + new Vector3(6.55f, 0f, 0f), Vector3.right, 6.4f, 1.5f));
            return center + new Vector3(-2.2f, 0f, -4.6f);
        }

        private static void MassGrave(ArenaKit kit, MeshBuilder mesh, SeededRandom random, Vector3 center, float length, float width)
        {
            const int count = 14;
            var half = new Vector2(length * 0.5f, width * 0.5f);
            mesh.Submesh(1);
            mesh.Place(Vector3.zero);
            var middle = center + Vector3.up * 0.022f;
            var previous = Vector3.zero;
            var first = Vector3.zero;
            for (var k = 0; k <= count; k++)
            {
                var angle = (k % count) * Mathf.PI * 2f / count;
                var c = Mathf.Cos(angle);
                var s = Mathf.Sin(angle);
                var squircle = new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.35f), Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.35f));
                var wobble = 0.9f + 0.2f * WorldNoise.Smooth(k * 0.9f, kit.Seed + 41);
                var point = k == count ? first : center + new Vector3(squircle.x * half.x * wobble, 0.022f, squircle.y * half.y * wobble);
                if (k == 0)
                {
                    first = point;
                }
                else
                {
                    mesh.Triangle(middle, point, previous);
                }
                previous = point;
            }
            mesh.Submesh(0);
            for (var x = -half.x + 0.5f; x <= half.x - 0.4f; x += random.Range(1.1f, 1.5f))
            {
                var south = center + new Vector3(x, 0f, -half.y - 0.35f);
                mesh.Rock(south, new Vector3(random.Range(0.7f, 1f), random.Range(0.2f, 0.32f), random.Range(0.45f, 0.6f)), kit.Seed + 600 + Mathf.RoundToInt(x * 10f), 0.25f, 0.92f);
            }
            mesh.Rock(center + new Vector3(-half.x - 0.4f, 0f, 0f), new Vector3(0.6f, 0.28f, half.y + 0.3f), kit.Seed + 650, 0.25f, 0.92f);
            mesh.Rock(center + new Vector3(half.x + 0.4f, 0f, 0f), new Vector3(0.6f, 0.25f, half.y + 0.2f), kit.Seed + 651, 0.25f, 0.92f);
            mesh.Rock(center + new Vector3(0f, 0f, half.y + 1.4f), new Vector3(half.x * 0.85f, 1.05f, 1.35f), kit.Seed + 652, 0.22f, 0.92f);
            mesh.Rock(center + new Vector3(-half.x * 0.55f, 0f, half.y + 1.1f), new Vector3(1.6f, 0.7f, 1.1f), kit.Seed + 653, 0.28f, 0.92f);
            mesh.Rock(center + new Vector3(half.x * 0.6f, 0f, half.y + 1.3f), new Vector3(1.4f, 0.8f, 1f), kit.Seed + 654, 0.28f, 0.92f);
            for (var i = 0; i < 4; i++)
            {
                var x = -half.x + 1f + i * (length - 2f) / 3f + random.Range(-0.3f, 0.3f);
                kit.Decals.Add(center + new Vector3(x, 0f, random.Range(-0.25f, 0.25f)), random.Range(2.3f, 2.7f), i == 2 ? Bones : Corpses, random.Range(0f, 360f), 0.02f);
            }
            Decal(kit, random, center.x - half.x - 1.6f, center.z - 0.8f, Bones, 2f);
            Decal(kit, random, center.x + half.x + 1.5f, center.z - 1.2f, Corpses, 2.4f);
            kit.Obstacles.AddLine(center + new Vector3(-half.x + 1f, 0f, 0f), center + new Vector3(half.x - 1f, 0f, 0f), half.y + 0.25f);
            kit.Obstacles.AddLine(center + new Vector3(-half.x * 0.7f, 0f, half.y + 1.3f), center + new Vector3(half.x * 0.7f, 0f, half.y + 1.3f), 1.2f);
        }

        private static void Graveyard(ArenaKit kit, MeshBuilder mesh, SeededRandom random, Vector3 center, int columns, int rows, float spacingX, float spacingZ, int seed)
        {
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < columns; c++)
                {
                    var foot = center + new Vector3((c - (columns - 1) * 0.5f) * spacingX + random.Range(-0.3f, 0.3f), 0f, (r - (rows - 1) * 0.5f) * spacingZ + random.Range(-0.25f, 0.25f));
                    var head = foot + new Vector3(0f, 0f, 0.9f);
                    var yaw = random.Range(-12f, 12f);
                    var roll = random.Value();
                    if (roll < 0.45f)
                    {
                        mesh.Submesh(Rock);
                        SetDressing.Tombstone(mesh, head, yaw, random.Range(-14f, 14f), random.Range(0.55f, 0.8f), random.Range(0.8f, 1.25f), random.Value() < 0.35f);
                    }
                    else if (roll < 0.85f)
                    {
                        mesh.Submesh(Wood);
                        SetDressing.GraveCross(mesh, head, random.Range(1f, 1.4f), random.Range(-16f, 16f), yaw);
                    }
                    mesh.Place(Vector3.zero);
                    kit.Obstacles.Add(foot + new Vector3(0f, 0f, 0.3f), 0.55f);
                }
            }
            mesh.Place(Vector3.zero);
        }

        private static void OpenGraves(MeshBuilder mesh, SeededRandom random, Vector3 center, int columns, int rows, float spacingX, float spacingZ)
        {
            var rowsOpen = 0;
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < columns; c++)
                {
                    var foot = center + new Vector3((c - (columns - 1) * 0.5f) * spacingX, 0f, (r - (rows - 1) * 0.5f) * spacingZ);
                    if (random.Value() < 0.42f && rowsOpen < 6)
                    {
                        rowsOpen++;
                        mesh.Submesh(1);
                        mesh.Place(Vector3.zero);
                        var a = foot + new Vector3(-0.45f, 0.02f, -0.9f);
                        var b = foot + new Vector3(-0.45f, 0.02f, 0.75f);
                        var cc = foot + new Vector3(0.45f, 0.02f, 0.75f);
                        var d = foot + new Vector3(0.45f, 0.02f, -0.9f);
                        mesh.Quad(a, b, cc, d);
                        mesh.Submesh(0);
                        mesh.Rock(foot + new Vector3(1.05f, 0f, -0.1f), new Vector3(0.42f, 0.38f, 0.95f), random.Range(0, 100000), 0.25f, 0.92f);
                    }
                    else
                    {
                        mesh.Submesh(0);
                        mesh.Rock(foot + new Vector3(0f, 0f, -0.05f), new Vector3(0.45f, 0.16f, 0.95f), random.Range(0, 100000), 0.2f, 0.92f);
                    }
                }
            }
            mesh.Place(Vector3.zero);
        }

        private static void Clusters(ArenaKit kit, Transform parent, Vector3[] spots, int seed)
        {
            for (var i = 0; i < spots.Length; i++)
            {
                var spot = spots[i];
                ThornCluster.Create(kit, parent, At(spot.x, 0f, spot.z), spot.y, kit.Seed + seed + i * 13);
            }
        }

        private static void Dormant(ArenaKit kit, SeededRandom random, int region, Vector2[] spots)
        {
            for (var i = 0; i < spots.Length; i++)
            {
                var spot = spots[i] * S;
                kit.Points.AddDormant(region, new Vector3(spot.x, 0f, spot.y));
                var angle = random.Range(0f, Mathf.PI * 2f);
                var kind = (i % 3) == 0 ? Corpses : Bones;
                Decal(kit, random, spot.x + Mathf.Cos(angle) * 1.7f, spot.y + Mathf.Sin(angle) * 1.7f, kind, random.Range(1.9f, 2.5f));
            }
        }

        private static void Ring(ArenaKit kit, SeededRandom random, int region, int count, float minFactor, float maxFactor)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var radius = WorldLayout.MouthRadius(region);
            for (var i = 0; i < count; i++)
            {
                var angle = (i + random.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / count;
                var distance = radius * random.Range(1.15f + minFactor * 0.2f, 1.15f + maxFactor * 0.5f) + 1.2f;
                var kind = i % 4 == 0 ? Corpses : (i % 4 == 2 && region > 0 ? Templar : Bones);
                Decal(kit, random, mouth.x + Mathf.Cos(angle) * distance, mouth.z + Mathf.Sin(angle) * distance, kind, random.Range(2f, 3f));
            }
        }

        private static void Scatter(ArenaKit kit, SeededRandom random, int region, int count)
        {
            var minZ = WorldLayout.RegionMinZ(region) + 2f;
            var maxZ = WorldLayout.RegionMaxZ(region) - 2f;
            var mouth = WorldLayout.MouthPosition(region);
            var keep = WorldLayout.MouthRadius(region) * 1.2f + 1.5f;
            var placed = 0;
            var tries = 0;
            count *= Mathf.RoundToInt(S * S);
            while (placed < count && tries < count * 25)
            {
                tries++;
                var x = random.Range(5f - WorldLayout.HalfWidth, WorldLayout.HalfWidth - 5f);
                var z = random.Range(minZ, maxZ);
                var dx = x - mouth.x;
                var dz = z - mouth.z;
                if (dx * dx + dz * dz < keep * keep || kit.Obstacles.Blocked(new Vector3(x, 0f, z), 0.4f))
                {
                    continue;
                }
                var roll = random.Value();
                var kind = roll < 0.45f ? Bones : roll < 0.85f ? Corpses : Templar;
                if (kit.Decals.Add(new Vector3(x, 0f, z), random.Range(2f, 3.2f), kind, random.Range(0f, 360f)))
                {
                    placed++;
                }
            }
        }

        private static void Decal(ArenaKit kit, SeededRandom random, float x, float z, int kind, float size)
        {
            kit.Decals.Add(new Vector3(x, 0f, z), size, kind, random.Range(0f, 360f));
        }

        private static void Gibbet(ArenaKit kit, MeshBuilder mesh, float x, float z, float yaw)
        {
            SetDressing.Gibbet(mesh, new Vector3(x, 0f, z), yaw, Wood, Iron);
            Block(kit, x, z, 0.5f);
            kit.Climbs.Add(ClimbSpot.Post(kit.ClimbGroup(), new Vector3(x, 0f, z), 0.15f, 4.4f));
        }

        private static void Cart(ArenaKit kit, MeshBuilder mesh, float x, float z, float yaw, int state)
        {
            SetDressing.Cart(mesh, new Vector3(x, 0f, z), yaw, state, Wood, Iron);
            var along = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            var center = new Vector3(x, 0f, z) + along * 0.6f;
            kit.Obstacles.AddLine(center - along * 0.9f, center + along * 0.9f, 1.05f);
            kit.Climbs.Add(ClimbSpot.Bed(kit.ClimbGroup(), new Vector3(x, 0f, z), along, 2.5f, state == 2 ? 0.7f : 1.05f));
        }

        private static void RagPole(ArenaKit kit, MeshBuilder mesh, SeededRandom random, float x, float z)
        {
            var height = random.Range(2.6f, 3.6f);
            SetDressing.RagPole(mesh, random, new Vector3(x, 0f, z), height, Wood, Cloth);
            Block(kit, x, z, 0.3f);
            kit.Climbs.Add(ClimbSpot.Post(kit.ClimbGroup(), new Vector3(x, 0f, z), 0.07f, height * 0.85f));
        }

        private static void Tree(ArenaKit kit, MeshBuilder mesh, float x, float z, float height, int index)
        {
            SetDressing.DeadTree(mesh, new Vector3(x, 0f, z), height, kit.Seed * 9 + index * 31);
            mesh.Place(Vector3.zero);
            Block(kit, x, z, 0.5f);
            kit.Climbs.Add(ClimbSpot.Post(kit.ClimbGroup(), new Vector3(x, 0f, z), 0.055f * height, height * 0.45f));
        }

        private static void DyingFire(ArenaKit kit, Vector3 position)
        {
            DyingFire(kit, position, 1f);
        }

        private static void DyingFire(ArenaKit kit, Vector3 position, float share)
        {
            var size = Mathf.Lerp(0.6f, 1f, share);
            kit.Fires.Add(FireSpot.Create(kit, kit.DynamicRoot, position, 0.6f * size, FireIntensity * share, FireRange * size, false, 0.45f));
        }

        private static void Props(ArenaKit kit, MeshBuilder mesh, string name)
        {
            var materials = kit.Materials;
            kit.Piece(name, kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh(name), ArenaMaterials.Set(materials.WoodDark, materials.Iron, materials.Rag, materials.StoneDark), true, false);
        }

        private static Vector3 At(float x, float y, float z)
        {
            return new Vector3(x * S, y, z * S);
        }

        private static void Block(ArenaKit kit, float x, float z, float radius)
        {
            kit.Obstacles.Add(new Vector3(x, 0f, z), radius);
        }
    }
}
