using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class SetDressing
    {
        private const float Tau = Mathf.PI * 2f;

        public static void DeadTree(MeshBuilder mesh, Vector3 root, float height, int seed)
        {
            var random = new SeededRandom(seed);
            mesh.Place(Vector3.zero);
            var radius = 0.055f * height;
            for (var i = 0; i < 4; i++)
            {
                var angle = i * Tau / 4f + random.Range(-0.4f, 0.4f);
                var direction = new Vector3(Mathf.Cos(angle), -0.5f, Mathf.Sin(angle));
                mesh.Spike(root + Vector3.up * 0.3f, direction, radius * 3.4f, radius * 0.75f, 0.015f, 5, angle, false);
            }
            var position = root - Vector3.up * 0.2f;
            var up = Vector3.up;
            var r = radius;
            const int segments = 4;
            for (var s = 0; s < segments; s++)
            {
                var length = height / segments * random.Range(0.85f, 1.15f);
                up = (up + new Vector3(random.Range(-0.3f, 0.3f), 0f, random.Range(-0.3f, 0.3f))).normalized;
                if (up.y < 0.6f)
                {
                    up.y = 0.6f;
                    up.Normalize();
                }
                var tip = s == segments - 1 ? 0.01f : r * 0.76f;
                mesh.Spike(position, up, length * 1.05f, r, tip, 6, random.Range(0f, Tau), false);
                position += up * length;
                if (s >= 1)
                {
                    var branches = s == segments - 1 ? 1 : 2;
                    for (var b = 0; b < branches; b++)
                    {
                        var start = position - up * (length * random.Range(0.1f, 0.55f));
                        Branch(mesh, random, start, r * 0.7f, height * random.Range(0.2f, 0.34f), 2);
                    }
                }
                r = tip;
            }
        }

        public static void Stake(MeshBuilder mesh, Vector3 foot, Vector3 direction, float length, float radius, float phase)
        {
            mesh.Place(Vector3.zero);
            direction.Normalize();
            var shaft = length * 0.82f;
            var start = foot - direction * 0.3f;
            mesh.Spike(start, direction, shaft + 0.3f, radius, radius * 0.92f, 6, phase, false);
            mesh.Spike(start + direction * (shaft + 0.29f), direction, length - shaft, radius * 0.92f, 0f, 6, phase, false);
        }

        public static void Rubble(MeshBuilder mesh, SeededRandom random, Vector3 center, float spread, int blocks, int rocks, int seed)
        {
            for (var i = 0; i < blocks; i++)
            {
                var offset = random.InsideUnitCircle() * spread;
                var size = new Vector3(random.Range(0.35f, 1.1f), random.Range(0.25f, 0.7f), random.Range(0.3f, 0.9f));
                var position = center + new Vector3(offset.x, size.y * 0.5f - random.Range(0.05f, 0.22f), offset.y);
                var rotation = Quaternion.Euler(random.Range(-18f, 18f), random.Range(0f, 360f), random.Range(-18f, 18f));
                mesh.Place(position, rotation);
                mesh.Offset(new Vector2(random.Value(), random.Value()));
                mesh.Box(Vector3.zero, size, false);
            }
            mesh.Place(Vector3.zero);
            for (var i = 0; i < rocks; i++)
            {
                var offset = random.InsideUnitCircle() * spread * 1.1f;
                var radii = new Vector3(random.Range(0.25f, 0.6f), random.Range(0.18f, 0.45f), random.Range(0.25f, 0.6f));
                mesh.Rock(center + new Vector3(offset.x, radii.y * 0.25f, offset.y), radii, seed * 13 + i, 0.3f, 0.4f);
            }
        }

        public static void Drum(MeshBuilder mesh, Vector3 center, Vector3 axis, float radius, float length, float phase)
        {
            mesh.Place(Vector3.zero);
            axis.Normalize();
            mesh.Spike(center - axis * (length * 0.5f), axis, length, radius, radius * 0.97f, 8, phase, true);
        }

        public static void Wheel(MeshBuilder mesh, Vector3 center, Quaternion rotation, float radius, float width, int spokes, int missing, int woodSubmesh, int ironSubmesh)
        {
            mesh.Place(center, rotation * Quaternion.Euler(90f, 0f, 0f));
            mesh.Submesh(woodSubmesh);
            var inner = radius * 0.8f;
            var half = width * 0.5f;
            mesh.Lathe(new[]
            {
                new Vector2(inner, -half), new Vector2(radius, -half), new Vector2(radius, -half), new Vector2(radius, half),
                new Vector2(radius, half), new Vector2(inner, half), new Vector2(inner, half), new Vector2(inner, -half)
            }, 20, false, 0f);
            var hub = radius * 0.17f;
            mesh.Lathe(new[]
            {
                new Vector2(0f, -width * 0.95f), new Vector2(hub, -width * 0.95f), new Vector2(hub, -width * 0.95f),
                new Vector2(hub, width * 0.95f), new Vector2(hub, width * 0.95f), new Vector2(0f, width * 0.95f)
            }, 10, false, 0f);
            for (var i = 0; i < spokes; i++)
            {
                if (((missing >> i) & 1) != 0)
                {
                    continue;
                }
                var angle = i * Tau / spokes;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                mesh.Beam(direction * (hub * 0.9f), direction * (inner * 1.03f), width * 0.42f, width * 0.32f);
            }
            mesh.Submesh(ironSubmesh);
            mesh.Lathe(new[]
            {
                new Vector2(radius, -half * 1.12f), new Vector2(radius * 1.05f, -half * 1.12f), new Vector2(radius * 1.05f, -half * 1.12f),
                new Vector2(radius * 1.05f, half * 1.12f), new Vector2(radius * 1.05f, half * 1.12f), new Vector2(radius, half * 1.12f)
            }, 24, false, 0f);
            mesh.Place(Vector3.zero);
        }

        public static void GraveCross(MeshBuilder mesh, Vector3 foot, float height, float lean, float yaw)
        {
            mesh.Place(foot, Quaternion.Euler(lean, yaw, lean * 0.6f));
            mesh.Box(new Vector3(0f, height * 0.5f - 0.25f, 0f), new Vector3(0.09f, height + 0.5f, 0.07f), false);
            mesh.Box(new Vector3(0f, height * 0.72f, 0f), new Vector3(0.52f, 0.08f, 0.07f), true);
            mesh.Place(Vector3.zero);
        }

        private static void Branch(MeshBuilder mesh, SeededRandom random, Vector3 start, float radius, float length, int depth)
        {
            var angle = random.Range(0f, Tau);
            var direction = new Vector3(Mathf.Cos(angle), random.Range(0.3f, 1f), Mathf.Sin(angle)).normalized;
            mesh.Spike(start, direction, length * 0.58f, radius, radius * 0.6f, 4, angle, false);
            var middle = start + direction * (length * 0.55f);
            var kink = (direction + new Vector3(random.Range(-0.6f, 0.6f), random.Range(-0.1f, 0.45f), random.Range(-0.6f, 0.6f))).normalized;
            mesh.Spike(middle, kink, length * 0.5f, radius * 0.6f, 0.006f, 4, angle, false);
            if (depth > 1)
            {
                Branch(mesh, random, middle, radius * 0.5f, length * 0.55f, depth - 1);
            }
        }
    }
}
