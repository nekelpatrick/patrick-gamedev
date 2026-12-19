using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class BackdropBuilder
    {
        private const float EdgeX = WorldLayout.HalfWidth + 0.4f;
        private const float Sink = 0.06f;

        private static readonly List<float> _xs = new List<float>(96);
        private static readonly List<float> _zs = new List<float>(128);

        public static float Height(float x, float z)
        {
            var east = x > 0f;
            var edge = EdgeX + (Mathf.PerlinNoise(z * 0.08f + (east ? 17.3f : 3.7f), 2.9f) - 0.5f) * 2.6f;
            var side = Mathf.Abs(x) - edge;
            var north = z - (WorldLayout.NorthZ + 1.5f + (Mathf.PerlinNoise(x * 0.06f + 3.1f, 7.7f) - 0.5f) * 2f);
            var south = WorldLayout.SouthZ - 0.6f - z;
            var height = 0f;
            if (side > 0f)
            {
                height = Mathf.Max(height, Cliff(side, x, z, east));
            }
            if (north > 0f)
            {
                height = Mathf.Max(height, Hill(north, x, z));
            }
            if (south > 0f)
            {
                height = Mathf.Max(height, Low(south, x, z));
            }
            return height - Sink;
        }

        public static void Build(ArenaKit kit)
        {
            BuildTerrain(kit);
            BuildForest(kit);
            BuildHeadframe(kit, new Vector3(-EdgeX - 14.6f, 0f, 22f * WorldLayout.Scale), 12f, 20f, 1);
            BuildHeadframe(kit, new Vector3(EdgeX + 16.6f, 0f, 63f * WorldLayout.Scale), 11f, -12f, 2);
        }

        private static float Cliff(float d, float x, float z, bool east)
        {
            var top = 8f + 3.5f * Mathf.PerlinNoise(z * 0.045f + (east ? 11.3f : 2.1f), 1.7f);
            var face = 3.2f + 2.2f * Mathf.PerlinNoise(z * 0.11f + (east ? 5f : 9f), 4.4f);
            var wall = WorldNoise.Smoothstep(0f, face, d) * top;
            var ledge = 1.4f * WorldNoise.Smoothstep(face + 3f, face + 5f, d);
            var rise = Mathf.Min(9f, Mathf.Max(0f, d - face - 5f) * 0.22f);
            var rough = (Mathf.PerlinNoise(x * 0.31f + 1.3f, z * 0.31f + 8.2f) - 0.5f) * 1.6f * WorldNoise.Smoothstep(0f, 2f, d);
            return wall + ledge + rise + rough;
        }

        private static float Hill(float d, float x, float z)
        {
            var face = 5.5f * WorldNoise.Smoothstep(0f, 10f, d);
            var rise = Mathf.Min(12f, Mathf.Max(0f, d - 10f) * 0.3f);
            var rough = (Mathf.PerlinNoise(x * 0.23f + 4.4f, z * 0.23f + 1.9f) - 0.5f) * 1.4f * WorldNoise.Smoothstep(0f, 3f, d);
            return face + rise + rough;
        }

        private static float Low(float d, float x, float z)
        {
            var rough = (Mathf.PerlinNoise(x * 0.2f + 6f, z * 0.2f) - 0.5f) * 0.8f * WorldNoise.Smoothstep(0f, 3f, d);
            return 1.5f * WorldNoise.Smoothstep(0f, 9f, d) + rough;
        }

        private static void Steps(List<float> list, float from, float to, float step)
        {
            for (var v = from; v < to - 0.001f; v += step)
            {
                list.Add(v);
            }
        }

        private static void BuildTerrain(ArenaKit kit)
        {
            const float half = WorldLayout.HalfWidth;
            const float south = WorldLayout.SouthZ;
            const float north = WorldLayout.NorthZ;
            _xs.Clear();
            Steps(_xs, -half - 60f, -half - 14f, 4f);
            Steps(_xs, -half - 14f, 2f - half, 1f);
            Steps(_xs, 2f - half, half - 2f, 2f);
            Steps(_xs, half - 2f, half + 14f, 1f);
            Steps(_xs, half + 14f, half + 60f, 4f);
            _xs.Add(half + 60f);
            _zs.Clear();
            Steps(_zs, south - 26f, south - 2f, 3f);
            Steps(_zs, south - 2f, north - 2f, 2f);
            Steps(_zs, north - 2f, north + 16f, 1f);
            Steps(_zs, north + 16f, north + 64f, 3f);
            _zs.Add(north + 64f);
            var columns = _xs.Count;
            var rows = _zs.Count;
            var grid = new Vector3[columns * rows];
            for (var j = 0; j < rows; j++)
            {
                for (var i = 0; i < columns; i++)
                {
                    var x = _xs[i];
                    var z = _zs[j];
                    grid[j * columns + i] = new Vector3(x, Height(x, z), z);
                }
            }
            var mesh = kit.Mesh;
            mesh.Begin(2);
            mesh.Tile(3f);
            var flat = 0.001f - Sink;
            for (var j = 0; j < rows - 1; j++)
            {
                for (var i = 0; i < columns - 1; i++)
                {
                    var p00 = grid[j * columns + i];
                    var p10 = grid[j * columns + i + 1];
                    var p01 = grid[(j + 1) * columns + i];
                    var p11 = grid[(j + 1) * columns + i + 1];
                    if (p00.y < flat && p10.y < flat && p01.y < flat && p11.y < flat)
                    {
                        continue;
                    }
                    Face(mesh, p00, p01, p11);
                    Face(mesh, p00, p11, p10);
                }
            }
            var materials = kit.Materials;
            kit.Piece("Valley Walls", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Valley Walls"), ArenaMaterials.Set(materials.Cliff, materials.CliffTop), false, true);
        }

        private static void Face(MeshBuilder mesh, Vector3 a, Vector3 b, Vector3 c)
        {
            var normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-10f)
            {
                return;
            }
            mesh.Submesh(normal.normalized.y < 0.72f ? 0 : 1);
            mesh.Triangle(a, b, c);
        }

        private static void BuildForest(ArenaKit kit)
        {
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(1.2f);
            var random = new SeededRandom(kit.Seed * 5 + 17);
            var placed = 0;
            var tries = 0;
            while (placed < 72 * WorldLayout.Scale && tries < 1200 * WorldLayout.Scale)
            {
                tries++;
                var x = random.Range(-WorldLayout.HalfWidth - 40f, WorldLayout.HalfWidth + 40f);
                var z = random.Range(WorldLayout.SouthZ - 12f, WorldLayout.NorthZ + 36f);
                var beyondSides = Mathf.Abs(x) > WorldLayout.HalfWidth + 4.5f;
                var beyondNorth = z > WorldLayout.NorthZ + 6f;
                if (!beyondSides && !beyondNorth)
                {
                    continue;
                }
                var height = Height(x, z);
                if (height < 4f)
                {
                    continue;
                }
                var root = new Vector3(x, height - 0.25f, z);
                SetDressing.DeadTree(mesh, root, random.Range(5.5f, 10.5f), kit.Seed * 7 + placed);
                placed++;
            }
            kit.Piece("Dead Forest", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Dead Forest"), ArenaMaterials.Set(kit.Materials.WoodBlack), false, false);
        }

        private static void BuildHeadframe(ArenaKit kit, Vector3 foot, float height, float yaw, int seed)
        {
            var mesh = kit.Mesh;
            mesh.Begin(2);
            mesh.Tile(1.5f);
            var baseY = Height(foot.x, foot.z) - 0.3f;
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
            kit.Piece("Headframe", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Headframe"), ArenaMaterials.Set(kit.Materials.WoodBlack, kit.Materials.Iron), false, false);
        }
    }
}
