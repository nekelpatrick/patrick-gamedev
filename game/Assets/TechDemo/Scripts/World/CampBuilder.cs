using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public static class CampBuilder
    {
        private const float Tau = Mathf.PI * 2f;
        private const float BellX = -1.45f;

        private static readonly Vector2[] _bowlProfile =
        {
            new Vector2(0f, 0.78f), new Vector2(0.16f, 0.78f), new Vector2(0.3f, 0.84f), new Vector2(0.42f, 0.97f),
            new Vector2(0.47f, 1.08f), new Vector2(0.47f, 1.08f), new Vector2(0.44f, 1.11f), new Vector2(0.44f, 1.11f),
            new Vector2(0.4f, 1f), new Vector2(0.28f, 0.9f), new Vector2(0f, 0.88f)
        };

        private static readonly Vector2[] _bandProfile =
        {
            new Vector2(0.38f, 0.4f), new Vector2(0.42f, 0.4f), new Vector2(0.42f, 0.4f), new Vector2(0.42f, 0.46f),
            new Vector2(0.42f, 0.46f), new Vector2(0.38f, 0.46f), new Vector2(0.38f, 0.46f), new Vector2(0.38f, 0.4f)
        };

        private static readonly Vector2[] _bellProfile =
        {
            new Vector2(0f, -0.5f), new Vector2(0.24f, -0.56f), new Vector2(0.31f, -0.62f), new Vector2(0.31f, -0.62f),
            new Vector2(0.37f, -0.61f), new Vector2(0.37f, -0.61f), new Vector2(0.33f, -0.56f), new Vector2(0.27f, -0.45f),
            new Vector2(0.24f, -0.3f), new Vector2(0.215f, -0.15f), new Vector2(0.17f, -0.04f), new Vector2(0.1f, 0f),
            new Vector2(0f, 0f)
        };

        private static readonly Vector2[] _basketProfile =
        {
            new Vector2(0f, 9.4f), new Vector2(0.3f, 9.4f), new Vector2(0.62f, 9.62f), new Vector2(0.82f, 10.05f),
            new Vector2(0.82f, 10.05f), new Vector2(0.75f, 10.08f), new Vector2(0.75f, 10.08f), new Vector2(0.66f, 9.78f),
            new Vector2(0f, 9.7f)
        };

        public static void Build(ArenaKit kit, PropYard yard, Vector3 camp)
        {
            var link = HangingLantern.BuildLinkMesh(kit.Mesh);
            var lamp = HangingLantern.BuildLampMesh(kit.Mesh);
            BuildCobble(kit, camp + new Vector3(0f, 0f, -0.6f), new Vector2(7.6f, 5.4f));
            BuildPath(kit, new[]
            {
                camp + new Vector3(0.8f, 0f, -5.2f), camp + new Vector3(1.6f, 0f, -9f), camp + new Vector3(1.9f, 0f, -14f),
                camp + new Vector3(0.3f, 0f, -19f), camp + new Vector3(-0.9f, 0f, -24f), camp + new Vector3(-1.3f, 0f, -27f)
            }, 1.25f);
            BuildCarroccio(kit, yard, camp + new Vector3(-3.4f, 0f, -3.2f), link, lamp);
            BuildBrazier(kit, camp + new Vector3(-5f, 0f, 2.2f), 10f);
            BuildBrazier(kit, camp + new Vector3(4.4f, 0f, 1.6f), 70f);
            BuildLanternPost(kit, camp + new Vector3(-7.6f, 0f, -0.6f), 0f, link, lamp);
            BuildLanternPost(kit, camp + new Vector3(7.2f, 0f, -1.6f), 180f, link, lamp);
            BuildLanternPost(kit, camp + new Vector3(2.8f, 0f, -5.8f), 180f, link, lamp);
            BuildTents(kit, camp + new Vector3(-10.8f, 0f, 0.8f), 12f, camp + new Vector3(11f, 0f, -0.8f), -10f);
            BuildTower(kit, new Vector3(24.5f, 0f, 19f));
        }

        private static void BuildCobble(ArenaKit kit, Vector3 center, Vector2 radii)
        {
            const int count = 40;
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(1.6f);
            mesh.Place(center);
            var top = new Vector3[count];
            var bottom = new Vector3[count];
            for (var k = 0; k < count; k++)
            {
                var angle = k * Tau / count;
                var c = Mathf.Cos(angle);
                var s = Mathf.Sin(angle);
                var f = 0.84f + 0.32f * WorldNoise.Field(new Vector3(c * 1.8f, 0f, s * 1.8f), kit.Seed + 5);
                top[k] = new Vector3(c * radii.x * f, 0.025f, s * radii.y * f);
                bottom[k] = new Vector3(top[k].x * 1.02f, -0.05f, top[k].z * 1.02f);
            }
            var middle = new Vector3(0f, 0.025f, 0f);
            for (var k = 0; k < count; k++)
            {
                var n = (k + 1) % count;
                mesh.Triangle(middle, top[n], top[k]);
                mesh.Quad(bottom[k], top[k], top[n], bottom[n]);
            }
            kit.Piece("Cobble", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Cobble"), ArenaMaterials.Set(kit.Materials.Cobble), false, false);
            mesh.Begin(1);
            mesh.Tile(0.6f);
            var random = kit.Random;
            for (var i = 0; i < 18; i++)
            {
                var k = random.Range(0, count);
                var edge = center + top[k] * random.Range(0.97f, 1.12f);
                edge.y = 0f;
                mesh.Rock(edge, new Vector3(random.Range(0.1f, 0.2f), random.Range(0.06f, 0.1f), random.Range(0.1f, 0.2f)), kit.Seed + 200 + i, 0.35f, 0.5f);
            }
            kit.Piece("Cobble Stones", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Cobble Stones"), ArenaMaterials.Set(kit.Materials.StoneDark), false, false);
        }

        private static void BuildPath(ArenaKit kit, Vector3[] points, float width)
        {
            var samples = new List<Vector3>(64);
            for (var i = 0; i < points.Length - 1; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                var steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.7f));
                for (var s = 0; s < steps; s++)
                {
                    samples.Add(Vector3.Lerp(a, b, (float)s / steps));
                }
            }
            samples.Add(points[points.Length - 1]);
            var count = samples.Count;
            var left = new Vector3[count];
            var right = new Vector3[count];
            for (var i = 0; i < count; i++)
            {
                var previous = samples[Mathf.Max(0, i - 1)];
                var next = samples[Mathf.Min(count - 1, i + 1)];
                var forward = next - previous;
                forward.y = 0f;
                forward.Normalize();
                var side = new Vector3(forward.z, 0f, -forward.x);
                var taper = Mathf.Min(WorldNoise.Smoothstep(0f, 4f, i), WorldNoise.Smoothstep(0f, 5f, count - 1 - i));
                var w = width * (0.25f + 0.75f * taper);
                var lw = w * (0.7f + 0.6f * WorldNoise.Smooth(i * 0.45f, kit.Seed + 11));
                var rw = w * (0.7f + 0.6f * WorldNoise.Smooth(i * 0.45f, kit.Seed + 12));
                var p = samples[i];
                p.y = 0.012f;
                left[i] = p - side * lw;
                right[i] = p + side * rw;
            }
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(2f);
            for (var i = 0; i < count - 1; i++)
            {
                mesh.Quad(left[i], left[i + 1], right[i + 1], right[i]);
            }
            kit.Piece("Path", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Path"), ArenaMaterials.Set(kit.Materials.Dirt), false, false);
        }

        private static void BuildCarroccio(ArenaKit kit, PropYard yard, Vector3 origin, Mesh link, Mesh lamp)
        {
            var materials = kit.Materials;
            var rotation = Quaternion.identity;
            var mesh = kit.Mesh;
            mesh.Begin(4);
            mesh.Tile(1.2f);
            mesh.Place(origin, rotation);
            mesh.Submesh(0);
            mesh.Box(new Vector3(0f, 1.05f, 0f), new Vector3(4.4f, 0.16f, 2.1f), true);
            mesh.Box(new Vector3(0f, 1.33f, -1f), new Vector3(4.3f, 0.34f, 0.07f), true);
            mesh.Box(new Vector3(0f, 1.33f, 1f), new Vector3(4.3f, 0.34f, 0.07f), true);
            mesh.Box(new Vector3(2.15f, 1.33f, 0f), new Vector3(0.07f, 0.34f, 1.95f), true);
            mesh.Box(new Vector3(-2.15f, 1.33f, 0f), new Vector3(0.07f, 0.34f, 1.95f), true);
            mesh.Submesh(1);
            for (var s = -1; s <= 1; s += 2)
            {
                mesh.Box(new Vector3(0f, 0.9f, s * 0.7f), new Vector3(4.7f, 0.18f, 0.18f), true);
                mesh.Box(new Vector3(s * 1.4f, 0.9f, 0f), new Vector3(0.2f, 0.16f, 2f), true);
                for (var p = -2; p <= 2; p++)
                {
                    mesh.Box(new Vector3(p * 1.06f, 1.37f, s * 1.02f), new Vector3(0.1f, 0.55f, 0.1f), true);
                }
            }
            mesh.Beam(new Vector3(2.2f, 0.95f, 0f), new Vector3(4.3f, 0.55f, 0f), 0.16f, 0.12f);
            mesh.Box(new Vector3(4.25f, 0.6f, 0f), new Vector3(0.14f, 0.12f, 1.6f), true);
            mesh.Beam(new Vector3(4.1f, 0.56f, 0f), new Vector3(4.16f, 0f, 0.06f), 0.08f, 0.08f);
            mesh.Box(new Vector3(0.5f, 1.27f, 0f), new Vector3(0.45f, 0.3f, 0.45f), true);
            mesh.Beam(new Vector3(0.5f, 1.1f, 0f), new Vector3(0.5f, 7.4f, 0f), 0.2f, 0.13f);
            mesh.Beam(new Vector3(-0.35f, 6.75f, -0.12f), new Vector3(1.35f, 6.75f, -0.12f), 0.09f, 0.09f);
            for (var a = -1; a <= 1; a += 2)
            {
                for (var b = -1; b <= 1; b += 2)
                {
                    mesh.Beam(new Vector3(BellX + a * 0.42f, 1.13f, b * 0.55f), new Vector3(BellX + a * 0.38f, 3.86f, b * 0.5f), 0.13f, 0.11f);
                }
                mesh.Beam(new Vector3(BellX - 0.42f, 1.9f, a * 0.54f), new Vector3(BellX + 0.36f, 3.3f, a * 0.5f), 0.07f, 0.07f);
                mesh.Beam(new Vector3(BellX + 0.42f, 1.9f, a * 0.54f), new Vector3(BellX - 0.36f, 3.3f, a * 0.5f), 0.07f, 0.07f);
            }
            mesh.Box(new Vector3(BellX, 3.92f, 0f), new Vector3(1f, 0.14f, 1.3f), true);
            mesh.Spike(new Vector3(BellX, 3.99f, 0f), Vector3.up, 0.85f, 0.98f, 0f, 4, Mathf.PI * 0.25f, true);
            mesh.Submesh(2);
            mesh.Box(new Vector3(1.4f, 0.62f, 0f), new Vector3(0.1f, 0.1f, 2.9f), true);
            mesh.Box(new Vector3(-1.4f, 0.62f, 0f), new Vector3(0.1f, 0.1f, 2.9f), true);
            mesh.Box(new Vector3(BellX, 3.72f, 0f), new Vector3(0.09f, 0.09f, 1.15f), true);
            mesh.Beam(new Vector3(0.5f, 4.05f, 0f), new Vector3(1.42f, 4.05f, 0f), 0.05f, 0.05f);
            mesh.Beam(new Vector3(0.56f, 3.55f, 0f), new Vector3(1.1f, 4.03f, 0f), 0.04f, 0.04f);
            mesh.Submesh(3);
            mesh.Box(new Vector3(0.5f, 7.62f, 0f), new Vector3(0.07f, 0.5f, 0.07f), true);
            mesh.Box(new Vector3(0.5f, 7.7f, 0f), new Vector3(0.32f, 0.07f, 0.07f), true);
            mesh.Spike(new Vector3(1.35f, 6.75f, -0.12f), Vector3.right, 0.12f, 0.06f, 0f, 6, 0f, true);
            mesh.Spike(new Vector3(-0.35f, 6.75f, -0.12f), Vector3.left, 0.12f, 0.06f, 0f, 6, 0f, true);
            for (var a = -1; a <= 1; a += 2)
            {
                for (var b = -1; b <= 1; b += 2)
                {
                    SetDressing.Wheel(mesh, origin + rotation * new Vector3(a * 1.4f, 0.62f, b * 1.32f), rotation, 0.62f, 0.14f, 10, 0, 1, 2);
                }
            }
            kit.Piece("Carroccio", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Carroccio"), ArenaMaterials.Set(materials.Wood, materials.WoodDark, materials.Iron, materials.Bronze), true, false);
            var colliders = kit.Group("Carroccio Colliders", kit.StaticRoot);
            colliders.SetPositionAndRotation(origin, rotation);
            AddBox(colliders, new Vector3(0f, 0.86f, 0f), new Vector3(4.4f, 0.54f, 2.1f));
            AddBox(colliders, new Vector3(BellX, 2.55f, 0f), new Vector3(0.95f, 2.85f, 1.2f));
            for (var a = -1; a <= 1; a += 2)
            {
                for (var b = -1; b <= 1; b += 2)
                {
                    AddBox(colliders, new Vector3(a * 1.4f, 0.62f, b * 1.32f), new Vector3(1.2f, 1.2f, 0.14f));
                }
            }
            var mast = colliders.gameObject.AddComponent<CapsuleCollider>();
            mast.center = new Vector3(0.5f, 4.25f, 0f);
            mast.radius = 0.1f;
            mast.height = 6.3f;
            mast.direction = 1;
            kit.Obstacles.Add(origin + rotation * new Vector3(-1.2f, 0f, 0f), 1.55f);
            kit.Obstacles.Add(origin + rotation * new Vector3(1.1f, 0f, 0f), 1.55f);
            kit.Obstacles.Add(origin + rotation * new Vector3(3.4f, 0f, 0f), 0.45f);
            kit.Banner = BannerCloth.Create(kit, kit.DynamicRoot, origin + rotation * new Vector3(0.5f, 6.7f, -0.18f), rotation, 1.3f, 2.1f, mast, rotation * new Vector3(0.9f, 0f, 2.3f));
            BuildBell(kit, origin + rotation * new Vector3(BellX, 3.66f, 0f), rotation * Quaternion.Euler(0f, -90f, 0f));
            for (var i = 0; i < 2; i++)
            {
                var x = i == 0 ? -0.75f : 0.95f;
                var drape = kit.Piece("Drape", kit.StaticRoot, origin + rotation * new Vector3(x, 0.86f, -1.09f), rotation, kit.UnitQuad, ArenaMaterials.Set(materials.Banner), true, false);
                drape.transform.localScale = new Vector3(1.05f, 0.62f, 1f);
            }
            kit.Lanterns.Add(HangingLantern.Create(kit, kit.DynamicRoot, origin + rotation * new Vector3(1.38f, 3.99f, 0f), 3, link, lamp, kit.LanternIntensity, kit.LanternRange));
            yard.AddCrate(origin + rotation * new Vector3(1.55f, 1.13f, 0.4f), 12f, 0);
            yard.AddBarrel(origin + rotation * new Vector3(-0.35f, 1.13f, 0.45f), 30f, false);
        }

        private static void BuildBell(ArenaKit kit, Vector3 position, Quaternion rotation)
        {
            var pivot = kit.Group("Bell", kit.DynamicRoot);
            pivot.SetPositionAndRotation(position, rotation);
            var mesh = kit.Mesh;
            mesh.Begin(2);
            mesh.Tile(0.5f);
            mesh.Lathe(_bellProfile, 18, true, 0f);
            mesh.Submesh(1);
            mesh.Box(new Vector3(0f, 0.05f, 0f), new Vector3(0.05f, 0.1f, 0.18f), true);
            kit.Piece("Bell Body", pivot, position, rotation, mesh.ToMesh("Bell"), ArenaMaterials.Set(kit.Materials.Bronze, kit.Materials.Iron), true, false);
            kit.Bell = new BellSwing(pivot);
        }

        private static void AddBox(Transform host, Vector3 center, Vector3 size)
        {
            var box = host.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        private static void BuildBrazier(ArenaKit kit, Vector3 foot, float yaw)
        {
            var mesh = kit.Mesh;
            mesh.Begin(2);
            mesh.Tile(0.8f);
            mesh.Place(foot, Quaternion.Euler(0f, yaw, 0f));
            mesh.Lathe(_bowlProfile, 14, true, 0f);
            mesh.Lathe(_bandProfile, 14, true, 0f);
            for (var i = 0; i < 3; i++)
            {
                var angle = i * Tau / 3f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                mesh.Beam(direction * 0.3f + Vector3.up * 0.86f, direction * 0.56f, 0.07f, 0.06f);
                mesh.Box(direction * 0.57f + Vector3.up * 0.03f, new Vector3(0.14f, 0.06f, 0.14f), true);
            }
            mesh.Submesh(1);
            for (var i = 0; i < 6; i++)
            {
                var angle = i * 1.05f + 0.3f;
                mesh.Rock(new Vector3(Mathf.Cos(angle) * 0.2f, 0.94f, Mathf.Sin(angle) * 0.2f), new Vector3(0.12f, 0.08f, 0.12f), kit.Seed + 300 + i, 0.35f, 0.5f);
            }
            kit.Piece("Brazier", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Brazier"), ArenaMaterials.Set(kit.Materials.Iron, kit.Materials.StoneBlack), true, false);
            var host = kit.Group("Brazier Collider", kit.StaticRoot);
            host.position = foot;
            var capsule = host.gameObject.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.6f, 0f);
            capsule.radius = 0.5f;
            capsule.height = 1.25f;
            kit.Obstacles.Add(foot, 0.7f);
            kit.Fires.Add(FireSpot.Create(kit, kit.DynamicRoot, foot + Vector3.up, 1f, kit.BrazierIntensity, kit.BrazierRange, true, 0.8f));
        }

        private static void BuildLanternPost(ArenaKit kit, Vector3 foot, float yaw, Mesh link, Mesh lamp)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            var mesh = kit.Mesh;
            mesh.Begin(2);
            mesh.Tile(1f);
            mesh.Place(foot, rotation);
            mesh.Beam(new Vector3(0f, -0.2f, 0f), new Vector3(0f, 3.05f, 0f), 0.17f, 0.13f);
            mesh.Beam(new Vector3(0f, 2.78f, 0f), new Vector3(0.95f, 2.78f, 0f), 0.1f, 0.08f);
            mesh.Beam(new Vector3(0f, 2.15f, 0f), new Vector3(0.6f, 2.76f, 0f), 0.06f, 0.06f);
            mesh.Beam(new Vector3(-0.3f, 0f, 0.1f), new Vector3(0f, 0.5f, 0f), 0.09f, 0.07f);
            mesh.Beam(new Vector3(0.2f, 0f, -0.28f), new Vector3(0f, 0.45f, 0f), 0.09f, 0.07f);
            mesh.Submesh(1);
            mesh.Box(new Vector3(0.88f, 2.7f, 0f), new Vector3(0.05f, 0.12f, 0.05f), true);
            mesh.Spike(new Vector3(0f, 3.05f, 0f), Vector3.up, 0.12f, 0.1f, 0f, 4, Mathf.PI * 0.25f, false);
            kit.Piece("Lantern Post", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Lantern Post"), ArenaMaterials.Set(kit.Materials.WoodDark, kit.Materials.Iron), true, false);
            var host = kit.Group("Post Collider", kit.StaticRoot);
            host.position = foot;
            var capsule = host.gameObject.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.5f, 0f);
            capsule.radius = 0.11f;
            capsule.height = 3.1f;
            kit.Obstacles.Add(foot, 0.35f);
            var anchor = foot + rotation * new Vector3(0.88f, 2.63f, 0f);
            kit.Lanterns.Add(HangingLantern.Create(kit, kit.DynamicRoot, anchor, 4, link, lamp, kit.LanternIntensity, kit.LanternRange));
        }

        private static void BuildTents(ArenaKit kit, Vector3 a, float yawA, Vector3 b, float yawB)
        {
            var vertices = new List<Vector3>(48);
            var uvs = new List<Vector2>(48);
            var triangles = new List<int>(48);
            AddTent(vertices, uvs, triangles, a, yawA);
            AddTent(vertices, uvs, triangles, b, yawB);
            var canvas = new Mesh();
            canvas.name = "Tents";
            canvas.SetVertices(vertices);
            canvas.SetUVs(0, uvs);
            canvas.SetTriangles(triangles, 0);
            canvas.RecalculateNormals();
            canvas.RecalculateTangents();
            canvas.RecalculateBounds();
            kit.Piece("Tents", kit.StaticRoot, Vector3.zero, Quaternion.identity, canvas, ArenaMaterials.Set(kit.Materials.Banner), true, false);
            var mesh = kit.Mesh;
            mesh.Begin(1);
            mesh.Tile(1f);
            TentPoles(kit, mesh, a, yawA);
            TentPoles(kit, mesh, b, yawB);
            kit.Piece("Tent Poles", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Tent Poles"), ArenaMaterials.Set(kit.Materials.WoodDark), true, false);
        }

        private static void AddTent(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, Vector3 position, float yaw)
        {
            const float w = 1.3f;
            const float h = 2.05f;
            const float l = 1.5f;
            var m = Matrix4x4.TRS(position, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            AddFace(vertices, uvs, triangles, m, new Vector3(-w, 0f, l), new Vector3(0f, h, l), new Vector3(0f, h, -l), new Vector3(-w, 0f, -l));
            AddFace(vertices, uvs, triangles, m, new Vector3(w, 0f, -l), new Vector3(0f, h, -l), new Vector3(0f, h, l), new Vector3(w, 0f, l));
            AddGable(vertices, uvs, triangles, m, new Vector3(-w, 0f, -l), new Vector3(0f, h, -l), new Vector3(w, 0f, -l));
            AddGable(vertices, uvs, triangles, m, new Vector3(w, 0f, l), new Vector3(0f, h, l), new Vector3(-w, 0f, l));
        }

        private static void AddFace(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, Matrix4x4 m, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br)
        {
            var start = vertices.Count;
            vertices.Add(m.MultiplyPoint3x4(bl));
            vertices.Add(m.MultiplyPoint3x4(tl));
            vertices.Add(m.MultiplyPoint3x4(tr));
            vertices.Add(m.MultiplyPoint3x4(br));
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 1f));
            uvs.Add(new Vector2(1f, 0f));
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        private static void AddGable(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, Matrix4x4 m, Vector3 left, Vector3 top, Vector3 right)
        {
            var start = vertices.Count;
            vertices.Add(m.MultiplyPoint3x4(left));
            vertices.Add(m.MultiplyPoint3x4(top));
            vertices.Add(m.MultiplyPoint3x4(right));
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            uvs.Add(new Vector2(1f, 0f));
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        private static void TentPoles(ArenaKit kit, MeshBuilder mesh, Vector3 position, float yaw)
        {
            const float h = 2.05f;
            const float l = 1.5f;
            mesh.Place(position, Quaternion.Euler(0f, yaw, 0f));
            mesh.Beam(new Vector3(0f, h + 0.03f, -l - 0.18f), new Vector3(0f, h + 0.03f, l + 0.18f), 0.07f, 0.07f);
            mesh.Beam(new Vector3(0f, -0.1f, -l - 0.06f), new Vector3(0f, h + 0.28f, -l - 0.06f), 0.07f, 0.06f);
            mesh.Beam(new Vector3(0f, -0.1f, l + 0.06f), new Vector3(0f, h + 0.28f, l + 0.06f), 0.07f, 0.06f);
            mesh.Place(Vector3.zero);
            kit.Obstacles.Add(position, 1.45f);
            var host = kit.Group("Tent Collider", kit.StaticRoot);
            host.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            AddBox(host, new Vector3(0f, 0.7f, 0f), new Vector3(2.1f, 1.4f, 3f));
        }

        private static void BuildTower(ArenaKit kit, Vector3 foot)
        {
            var mesh = kit.Mesh;
            mesh.Begin(4);
            mesh.Tile(2f);
            mesh.Place(foot);
            mesh.Submesh(1);
            mesh.Box(new Vector3(0f, 0.3f, 0f), new Vector3(5.6f, 0.6f, 5.6f), false);
            mesh.Submesh(0);
            mesh.Lathe(new[] { new Vector2(2.35f, 0.55f), new Vector2(2.08f, 8.3f) }, 14, false, 0.2f);
            StringCourse(mesh, 3f);
            StringCourse(mesh, 6f);
            mesh.Submesh(1);
            mesh.Lathe(new[] { new Vector2(2.06f, 8.1f), new Vector2(2.38f, 8.5f), new Vector2(2.38f, 8.78f), new Vector2(0f, 8.78f) }, 14, false, 0.2f);
            for (var i = 0; i < 10; i++)
            {
                if (i == 3 || i == 7)
                {
                    continue;
                }
                var angle = i * Tau / 10f + 0.15f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var height = i == 4 ? 0.55f : 0.9f;
                mesh.Place(foot + direction * 2.18f + Vector3.up * (8.78f + height * 0.5f), Quaternion.LookRotation(direction));
                mesh.Box(Vector3.zero, new Vector3(0.8f, height, 0.42f), false);
            }
            mesh.Place(foot);
            mesh.Submesh(2);
            mesh.Box(new Vector3(0f, 1.3f, -2.28f), new Vector3(1.05f, 1.9f, 0.3f), false);
            mesh.Box(new Vector3(0f, 4.6f, -2.2f), new Vector3(0.14f, 0.75f, 0.22f), false);
            mesh.Box(new Vector3(0f, 7f, -2.13f), new Vector3(0.14f, 0.75f, 0.22f), false);
            mesh.Submesh(1);
            mesh.Box(new Vector3(0f, 2.38f, -2.34f), new Vector3(1.45f, 0.28f, 0.34f), true);
            mesh.Submesh(3);
            mesh.Beam(new Vector3(0f, 8.7f, 0f), new Vector3(0f, 9.45f, 0f), 0.16f, 0.14f);
            mesh.Lathe(_basketProfile, 16, true, 0f);
            for (var i = 0; i < 9; i++)
            {
                var angle = i * Tau / 9f;
                var c = Mathf.Cos(angle);
                var s = Mathf.Sin(angle);
                mesh.Spike(new Vector3(c * 0.79f, 10.02f, s * 0.79f), new Vector3(c * 0.3f, 1f, s * 0.3f), 0.42f, 0.04f, 0f, 4, 0f, false);
            }
            kit.Piece("Watchtower", kit.StaticRoot, Vector3.zero, Quaternion.identity, mesh.ToMesh("Watchtower"), ArenaMaterials.Set(kit.Materials.Stone, kit.Materials.StoneDark, kit.Materials.StoneBlack, kit.Materials.Iron), true, true);
            kit.Obstacles.Add(foot, 2.9f);
            kit.Fires.Add(FireSpot.Create(kit, kit.DynamicRoot, foot + Vector3.up * 9.85f, 2f, kit.TowerIntensity, kit.TowerRange, false, 1.4f));
        }

        private static void StringCourse(MeshBuilder mesh, float y)
        {
            var r = Mathf.Lerp(2.35f, 2.08f, (y - 0.55f) / 7.75f);
            mesh.Lathe(new[]
            {
                new Vector2(r - 0.02f, y - 0.08f), new Vector2(r + 0.12f, y - 0.02f), new Vector2(r + 0.12f, y + 0.08f), new Vector2(r - 0.02f, y + 0.1f)
            }, 14, false, 0.2f);
        }
    }
}
