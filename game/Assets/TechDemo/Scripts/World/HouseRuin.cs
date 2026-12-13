using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class HouseRuin
    {
        public const int Walls = 0;
        public const int Timber = 1;
        public const int Thatch = 2;
        public const int Stone = 3;
        public const int Submeshes = 4;

        private const float WallThickness = 0.3f;
        private const float PlateHeight = 2.6f;

        public static Material[] Materials(ArenaKit kit)
        {
            var materials = kit.Materials;
            return ArenaMaterials.Set(materials.Daub, materials.WoodCharred, materials.Thatch, materials.StoneDark);
        }

        public static Material[] ColdMaterials(ArenaKit kit)
        {
            var materials = kit.Materials;
            return ArenaMaterials.Set(materials.DaubCold, materials.WoodCold, materials.ThatchCold, materials.StoneCold);
        }

        public static Vector3 Build(ArenaKit kit, MeshBuilder mesh, Vector3 center, float yaw, float width, float depth, float doorOffset, int seed, bool chimney)
        {
            var random = new SeededRandom(seed);
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            var hx = width * 0.5f;
            var hz = depth * 0.5f;
            var doorWidth = 1.2f;
            doorOffset = Mathf.Clamp(doorOffset, -hx + 1f, hx - 1f);
            mesh.Place(center, rotation);
            mesh.Submesh(Stone);
            mesh.Box(new Vector3(0f, 0.08f, -hz), new Vector3(width + 0.34f, 0.3f, 0.44f), false);
            mesh.Box(new Vector3(0f, 0.08f, hz), new Vector3(width + 0.34f, 0.3f, 0.44f), false);
            mesh.Box(new Vector3(-hx, 0.08f, 0f), new Vector3(0.44f, 0.3f, depth), false);
            mesh.Box(new Vector3(hx, 0.08f, 0f), new Vector3(0.44f, 0.3f, depth), false);
            mesh.Submesh(Walls);
            var group = kit.ClimbGroup();
            WallRun(kit, group, mesh, random, true, -hz, -hx, doorOffset - doorWidth * 0.5f, 2.3f);
            WallRun(kit, group, mesh, random, true, -hz, doorOffset + doorWidth * 0.5f, hx, 2.3f);
            WallRun(kit, group, mesh, random, true, hz, -hx, hx, 2.5f);
            WallRun(kit, group, mesh, random, false, -hx, -hz, hz, 2.5f);
            WallRun(kit, group, mesh, random, false, hx, -hz, hz, 1.6f);
            mesh.Submesh(Timber);
            Post(kit, group, mesh, random, new Vector3(-hx, 0f, -hz), PlateHeight + 0.2f, 0.24f);
            Post(kit, group, mesh, random, new Vector3(hx, 0f, -hz), random.Range(1.1f, 2.2f), 0.24f);
            Post(kit, group, mesh, random, new Vector3(-hx, 0f, hz), PlateHeight + 0.2f, 0.24f);
            Post(kit, group, mesh, random, new Vector3(hx, 0f, hz), random.Range(1.4f, PlateHeight), 0.24f);
            Post(kit, group, mesh, random, new Vector3(doorOffset - doorWidth * 0.5f - 0.1f, 0f, -hz), 2.15f, 0.18f);
            Post(kit, group, mesh, random, new Vector3(doorOffset + doorWidth * 0.5f + 0.1f, 0f, -hz), random.Range(1.3f, 2.15f), 0.18f);
            mesh.Beam(new Vector3(doorOffset - doorWidth * 0.5f - 0.3f, 2.1f, -hz), new Vector3(doorOffset + doorWidth * 0.5f + 0.2f, 2.02f, -hz), 0.2f, 0.18f);
            mesh.Beam(new Vector3(-hx - 0.2f, PlateHeight, hz), new Vector3(hx * 0.2f, PlateHeight - 0.05f, hz), 0.2f, 0.18f);
            mesh.Beam(new Vector3(-hx - 0.2f, PlateHeight, -hz), new Vector3(-hx * 0.1f, PlateHeight + 0.02f, -hz), 0.2f, 0.18f);
            var ridgeY = PlateHeight + depth * 0.55f;
            var ridgeEnd = hx * random.Range(0.1f, 0.45f);
            mesh.Beam(new Vector3(-hx - 0.3f, ridgeY, 0f), new Vector3(ridgeEnd, ridgeY - 0.12f, 0f), 0.22f, 0.2f);
            mesh.Beam(new Vector3(ridgeEnd + 0.1f, ridgeY - 0.25f, 0.05f), new Vector3(hx + 0.5f, 0.25f, random.Range(-0.8f, 0.8f)), 0.2f, 0.18f);
            for (var x = -hx + 0.2f; x < ridgeEnd; x += random.Range(0.8f, 1.2f))
            {
                if (random.Value() < 0.72f)
                {
                    mesh.Beam(new Vector3(x, PlateHeight - 0.05f, hz + 0.25f), new Vector3(x, ridgeY + 0.05f, 0f), 0.13f, 0.11f);
                }
                if (random.Value() < 0.55f)
                {
                    var reach = random.Range(0.45f, 1f);
                    var top = Vector3.Lerp(new Vector3(x, PlateHeight - 0.05f, -hz - 0.25f), new Vector3(x, ridgeY + 0.05f, 0f), reach);
                    mesh.Beam(new Vector3(x, PlateHeight - 0.05f, -hz - 0.25f), top, 0.13f, 0.11f);
                }
            }
            for (var i = 0; i < 3; i++)
            {
                var from = new Vector3(random.Range(-hx + 0.5f, hx - 0.5f), 0.12f, random.Range(-hz + 0.4f, hz - 0.4f));
                var to = from + Quaternion.Euler(0f, random.Range(0f, 360f), 0f) * new Vector3(random.Range(1.4f, 2.6f), random.Range(0.3f, 1.2f), 0f);
                mesh.Beam(from, to, 0.16f, 0.14f);
            }
            mesh.Submesh(Thatch);
            var slope = Mathf.Atan2(ridgeY - PlateHeight, hz + 0.35f) * Mathf.Rad2Deg;
            var panelLength = Mathf.Sqrt((ridgeY - PlateHeight) * (ridgeY - PlateHeight) + (hz + 0.35f) * (hz + 0.35f));
            var panels = random.Range(1, 3);
            var panelStart = -hx - 0.25f;
            for (var i = 0; i < panels; i++)
            {
                var span = random.Range(1.2f, 2.2f);
                if (panelStart + span > ridgeEnd + 0.4f)
                {
                    break;
                }
                var mid = new Vector3(panelStart + span * 0.5f, (PlateHeight + ridgeY) * 0.5f + 0.12f, (hz + 0.35f) * 0.5f);
                Slab(mesh, random, center, rotation, mid, Quaternion.Euler(slope, 0f, 0f), new Vector3(span, 0.24f, panelLength * random.Range(0.6f, 1f)));
                panelStart += span + random.Range(0.4f, 1.4f);
            }
            if (random.Value() < 0.7f)
            {
                var mid = new Vector3(-hx * 0.4f, (PlateHeight + ridgeY) * 0.5f + 0.12f, -(hz + 0.35f) * 0.5f);
                Slab(mesh, random, center, rotation, mid, Quaternion.Euler(-slope, 0f, 0f), new Vector3(random.Range(1f, 1.8f), 0.24f, panelLength * 0.7f));
            }
            Slab(mesh, random, center, rotation, new Vector3(hx * 0.35f, 0.55f, random.Range(-0.4f, 0.4f)), Quaternion.Euler(random.Range(-22f, 22f), random.Range(-30f, 30f), random.Range(10f, 24f)), new Vector3(2.2f, 0.22f, 1.6f));
            mesh.Place(center, rotation);
            if (chimney)
            {
                mesh.Submesh(Stone);
                var height = random.Range(3.6f, 5f);
                mesh.Box(new Vector3(-hx + 0.15f, height * 0.5f - 0.1f, hz * 0.2f), new Vector3(1f, height, 1.1f), false);
                mesh.Box(new Vector3(-hx + 0.15f, height + 0.05f, hz * 0.2f), new Vector3(1.15f, 0.22f, 1.25f), false);
            }
            mesh.Place(Vector3.zero);
            mesh.Submesh(Stone);
            SetDressing.Rubble(mesh, random, center + rotation * new Vector3(hx * 0.4f, 0f, 0f), Mathf.Min(hx, hz) * 0.7f, 3, 3, seed + 7);
            mesh.Place(Vector3.zero);
            if (width >= depth)
            {
                var r = hz + 0.35f;
                kit.Obstacles.Add(center + rotation * new Vector3(-hx * 0.45f, 0f, 0f), r);
                kit.Obstacles.Add(center + rotation * new Vector3(hx * 0.45f, 0f, 0f), r);
            }
            else
            {
                var r = hx + 0.35f;
                kit.Obstacles.Add(center + rotation * new Vector3(0f, 0f, -hz * 0.45f), r);
                kit.Obstacles.Add(center + rotation * new Vector3(0f, 0f, hz * 0.45f), r);
            }
            return center + rotation * new Vector3(doorOffset, 0f, -hz - 1.3f);
        }

        public static Vector3 Hearth(Vector3 center, float yaw, float width, float depth)
        {
            return center + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-width * 0.15f, 0.25f, depth * 0.1f);
        }

        private static void WallRun(ArenaKit kit, int group, MeshBuilder mesh, SeededRandom random, bool alongX, float fixedCoordinate, float from, float to, float maxHeight)
        {
            var side = Mathf.Sign(fixedCoordinate);
            var outward = alongX ? new Vector3(0f, 0f, side) : new Vector3(side, 0f, 0f);
            var face = fixedCoordinate + side * (WallThickness * 0.5f + 0.06f);
            var t = from;
            while (t < to - 0.05f)
            {
                var length = Mathf.Min(random.Range(0.7f, 1.6f), to - t);
                var mid = t + length * 0.5f;
                var height = random.Value() < 0.16f ? 0f : random.Range(0.35f, maxHeight);
                if (height > 0.05f)
                {
                    var size = alongX ? new Vector3(length + 0.02f, height, WallThickness) : new Vector3(WallThickness, height, length + 0.02f);
                    var position = alongX ? new Vector3(mid, height * 0.5f - 0.05f, fixedCoordinate) : new Vector3(fixedCoordinate, height * 0.5f - 0.05f, mid);
                    mesh.Box(position, size, false);
                    var foot = alongX ? new Vector3(mid, 0f, face) : new Vector3(face, 0f, mid);
                    kit.Climbs.Add(ClimbSpot.Wall(group, mesh.Placed(foot), mesh.PlacedDirection(outward), length, height));
                }
                t += length;
            }
        }

        private static void Post(ArenaKit kit, int group, MeshBuilder mesh, SeededRandom random, Vector3 foot, float height, float width)
        {
            var lean = new Vector3(random.Range(-0.08f, 0.08f), 0f, random.Range(-0.08f, 0.08f));
            mesh.Beam(foot - Vector3.up * 0.2f, foot + lean + Vector3.up * height, width, width * 0.85f);
            kit.Climbs.Add(ClimbSpot.Post(group, mesh.Placed(foot), width * 0.5f, height));
        }

        private static void Slab(MeshBuilder mesh, SeededRandom random, Vector3 center, Quaternion rotation, Vector3 local, Quaternion tilt, Vector3 size)
        {
            mesh.Place(center + rotation * local, rotation * tilt);
            var strips = Mathf.Max(3, Mathf.RoundToInt(size.x / 0.42f));
            var width = size.x / strips;
            var hz = size.z * 0.5f;
            for (var k = 0; k < strips; k++)
            {
                var x0 = -size.x * 0.5f + k * width - 0.03f;
                var x1 = x0 + width + 0.06f;
                var front = -hz + random.Range(0f, 0.2f) * size.z;
                var back = hz - random.Range(0f, 0.3f) * size.z;
                var thick = size.y * random.Range(0.65f, 1.35f);
                var rise = random.Range(-0.05f, 0.05f);
                var sagFront = random.Range(0f, 0.08f);
                var sagBack = random.Range(0.02f, 0.14f);
                var bottom = rise - thick * 0.5f;
                var top = rise + thick * 0.5f;
                mesh.Hexa(
                    new Vector3(x0, bottom - sagFront, front),
                    new Vector3(x1, bottom - sagFront, front),
                    new Vector3(x1, bottom - sagBack, back),
                    new Vector3(x0, bottom - sagBack, back),
                    new Vector3(x0, top - sagFront + random.Range(-0.04f, 0.04f), front),
                    new Vector3(x1, top - sagFront + random.Range(-0.04f, 0.04f), front),
                    new Vector3(x1, top - sagBack + random.Range(-0.04f, 0.04f), back),
                    new Vector3(x0, top - sagBack + random.Range(-0.04f, 0.04f), back),
                    true);
            }
        }
    }
}
