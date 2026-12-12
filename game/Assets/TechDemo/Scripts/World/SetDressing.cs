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

        public static void Blob(MeshBuilder mesh, Vector3 center, float sizeX, float sizeZ, float yaw)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            var x = rotation * new Vector3(sizeX * 0.5f, 0f, 0f);
            var z = rotation * new Vector3(0f, 0f, sizeZ * 0.5f);
            mesh.QuadUv(center - x - z, center - x + z, center + x + z, center + x - z, Vector2.zero, Vector2.one);
        }

        public static void Mound(MeshBuilder mesh, Vector3 center, Vector3 radii, int seed)
        {
            mesh.Place(Vector3.zero);
            mesh.Rock(center, radii, seed, 0.22f, 0.92f);
        }

        public static void Tombstone(MeshBuilder mesh, Vector3 foot, float yaw, float lean, float width, float height, bool broken)
        {
            mesh.Place(foot, Quaternion.Euler(lean, yaw, lean * 0.4f));
            var standing = broken ? height * 0.45f : height;
            mesh.Box(new Vector3(0f, standing * 0.5f - 0.15f, 0f), new Vector3(width, standing + 0.3f, 0.16f), false);
            if (!broken)
            {
                mesh.Spike(new Vector3(0f, standing - 0.15f, 0f), Vector3.up, width * 0.32f, width * 0.5f, 0f, 4, Mathf.PI * 0.25f, false);
            }
            mesh.Place(Vector3.zero);
            if (broken)
            {
                var fallen = Quaternion.Euler(0f, yaw + 12f, 0f);
                mesh.Place(foot + fallen * new Vector3(0.15f, 0.08f, -height * 0.45f), fallen * Quaternion.Euler(84f, 0f, 0f));
                mesh.Box(Vector3.zero, new Vector3(width * 0.96f, height * 0.5f, 0.15f), true);
                mesh.Place(Vector3.zero);
            }
        }

        public static void Shovel(MeshBuilder mesh, Vector3 tip, Vector3 direction, float length, int woodSubmesh, int ironSubmesh)
        {
            mesh.Place(Vector3.zero);
            direction.Normalize();
            mesh.Submesh(ironSubmesh);
            var side = Vector3.Cross(direction, Vector3.up);
            if (side.sqrMagnitude < 1e-4f)
            {
                side = Vector3.right;
            }
            side.Normalize();
            var face = Vector3.Cross(side, direction);
            var bladeTop = tip + direction * 0.32f;
            mesh.Hexa(
                tip - side * 0.12f - face * 0.015f, tip + side * 0.12f - face * 0.015f, tip + side * 0.12f + face * 0.015f, tip - side * 0.12f + face * 0.015f,
                bladeTop - side * 0.13f - face * 0.015f, bladeTop + side * 0.13f - face * 0.015f, bladeTop + side * 0.13f + face * 0.015f, bladeTop - side * 0.13f + face * 0.015f,
                true);
            mesh.Submesh(woodSubmesh);
            mesh.Beam(bladeTop - direction * 0.05f, tip + direction * length, 0.045f, 0.04f);
        }

        public static void Cart(MeshBuilder mesh, Vector3 position, float yaw, int state, int woodSubmesh, int ironSubmesh)
        {
            var heading = Quaternion.Euler(0f, yaw, 0f);
            if (state == 2)
            {
                TippedCart(mesh, position, heading, woodSubmesh, ironSubmesh);
                return;
            }
            var tilt = state == 1 ? 24f : 0f;
            var rotation = heading * Quaternion.Euler(tilt, 0f, 0f);
            var pivotLocal = new Vector3(0f, 0f, -0.78f);
            var origin = position + heading * pivotLocal - rotation * pivotLocal;
            mesh.Place(origin, rotation);
            mesh.Submesh(woodSubmesh);
            mesh.Box(new Vector3(0f, 0.76f, 0f), new Vector3(2.5f, 0.1f, 1.3f), true);
            mesh.Box(new Vector3(-0.15f, 0.98f, -0.62f), new Vector3(2.2f, 0.34f, 0.06f), true);
            mesh.Box(new Vector3(0.35f, 0.94f, 0.62f), new Vector3(1.4f, 0.26f, 0.06f), true);
            mesh.Box(new Vector3(-1.22f, 0.98f, 0f), new Vector3(0.06f, 0.34f, 1.2f), true);
            mesh.Beam(new Vector3(0f, 0.5f, -0.8f), new Vector3(0f, 0.5f, 0.8f), 0.09f, 0.09f);
            mesh.Beam(new Vector3(1.2f, 0.72f, -0.45f), new Vector3(2.9f, 0.4f, -0.55f), 0.09f, 0.07f);
            if (state == 1)
            {
                mesh.Beam(new Vector3(1.2f, 0.72f, 0.45f), new Vector3(1.9f, 0.62f, 0.5f), 0.09f, 0.08f);
                mesh.Beam(new Vector3(2.0f, 0.1f, 0.9f), new Vector3(2.9f, 0.06f, 1.25f), 0.08f, 0.07f);
            }
            else
            {
                mesh.Beam(new Vector3(1.2f, 0.72f, 0.45f), new Vector3(2.9f, 0.4f, 0.55f), 0.09f, 0.07f);
            }
            Wheel(mesh, origin + rotation * new Vector3(0f, 0.55f, -0.8f), rotation, 0.55f, 0.1f, 8, state == 1 ? 0x12 : 0, woodSubmesh, ironSubmesh);
            if (state == 1)
            {
                var loose = position + heading * new Vector3(0.5f, 0.07f, 1.9f);
                Wheel(mesh, loose, heading * Quaternion.Euler(-82f, 0f, 0f), 0.55f, 0.1f, 8, 0x41, woodSubmesh, ironSubmesh);
            }
            else
            {
                Wheel(mesh, origin + rotation * new Vector3(0f, 0.55f, 0.8f), rotation, 0.55f, 0.1f, 8, 0, woodSubmesh, ironSubmesh);
            }
            mesh.Place(Vector3.zero);
        }

        public static void Fence(MeshBuilder mesh, SeededRandom random, Vector3 from, Vector3 to, int woodSubmesh)
        {
            mesh.Place(Vector3.zero);
            mesh.Submesh(woodSubmesh);
            var delta = to - from;
            delta.y = 0f;
            var count = Mathf.Max(1, Mathf.RoundToInt(delta.magnitude / 2.1f));
            var side = new Vector3(-delta.z, 0f, delta.x).normalized;
            var previousTop = Vector3.zero;
            var previousFoot = Vector3.zero;
            for (var i = 0; i <= count; i++)
            {
                var foot = from + delta * ((float)i / count) + side * random.Range(-0.12f, 0.12f);
                var broken = random.Value() < 0.25f;
                var height = broken ? random.Range(0.4f, 0.8f) : random.Range(1.05f, 1.3f);
                var lean = new Vector3(random.Range(-0.18f, 0.18f), 1f, random.Range(-0.18f, 0.18f)).normalized;
                var top = foot + lean * height;
                mesh.Beam(foot - Vector3.up * 0.25f, top, 0.13f, 0.11f);
                if (i > 0)
                {
                    for (var r = 0; r < 2; r++)
                    {
                        if (random.Value() < 0.32f)
                        {
                            continue;
                        }
                        var y0 = r == 0 ? 0.45f : 0.9f;
                        var a = Vector3.Lerp(previousFoot, previousTop, y0 / 1.1f);
                        var b = Vector3.Lerp(foot, top, y0 / 1.1f);
                        if (random.Value() < 0.3f)
                        {
                            b = Vector3.Lerp(a, b, random.Range(0.5f, 0.9f));
                            b.y = 0.06f;
                        }
                        mesh.Beam(a, b, 0.08f, 0.07f);
                    }
                }
                previousFoot = foot;
                previousTop = top;
            }
        }

        public static void RagPole(MeshBuilder mesh, SeededRandom random, Vector3 foot, float height, int woodSubmesh, int ragSubmesh)
        {
            mesh.Place(Vector3.zero);
            mesh.Submesh(woodSubmesh);
            var lean = new Vector3(random.Range(-0.15f, 0.15f), 1f, random.Range(-0.12f, 0.12f)).normalized;
            var top = foot + lean * height;
            mesh.Beam(foot - Vector3.up * 0.3f, top, 0.13f, 0.09f);
            var yaw = random.Range(-35f, 35f);
            var bar = Quaternion.Euler(0f, yaw, random.Range(-8f, 8f)) * Vector3.right;
            var barCenter = top - lean * 0.25f;
            var barA = barCenter - bar * 0.75f;
            var barB = barCenter + bar * 0.75f;
            mesh.Beam(barA, barB, 0.07f, 0.07f);
            mesh.Submesh(ragSubmesh);
            var rags = random.Range(2, 4);
            for (var i = 0; i < rags; i++)
            {
                var t0 = random.Range(0f, 0.55f);
                var t1 = Mathf.Min(1f, t0 + random.Range(0.25f, 0.45f));
                var left = Vector3.Lerp(barA, barB, t0) - Vector3.up * 0.03f;
                var right = Vector3.Lerp(barA, barB, t1) - Vector3.up * 0.03f;
                var u0 = random.Range(0.02f, 0.18f);
                Rag(mesh, random, left, right, random.Range(0.8f, 1.5f), u0, u0 + random.Range(0.1f, 0.18f));
            }
            if (random.Value() < 0.6f)
            {
                var tieA = top - lean * 0.05f;
                var tieB = tieA + Quaternion.Euler(0f, yaw + 90f, 0f) * Vector3.right * 0.3f;
                Rag(mesh, random, tieA, tieB, random.Range(0.6f, 1f), 0.24f, 0.36f);
            }
        }

        public static void Gibbet(MeshBuilder mesh, Vector3 foot, float yaw, int woodSubmesh, int ironSubmesh)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            mesh.Place(foot, rotation);
            mesh.Submesh(woodSubmesh);
            mesh.Beam(new Vector3(0f, -0.4f, 0f), new Vector3(0f, 4.6f, 0f), 0.26f, 0.2f);
            mesh.Beam(new Vector3(-0.2f, 4.38f, 0f), new Vector3(1.85f, 4.38f, 0f), 0.2f, 0.17f);
            mesh.Beam(new Vector3(0.04f, 3.5f, 0f), new Vector3(0.95f, 4.32f, 0f), 0.11f, 0.1f);
            mesh.Beam(new Vector3(-0.55f, 0.02f, 0.4f), new Vector3(0f, 0.9f, 0f), 0.12f, 0.1f);
            mesh.Beam(new Vector3(0.5f, 0.02f, -0.45f), new Vector3(0f, 0.9f, 0f), 0.12f, 0.1f);
            mesh.Submesh(ironSubmesh);
            var hook = new Vector3(1.62f, 4.28f, 0f);
            var cageTop = new Vector3(1.66f, 3.42f, 0.04f);
            mesh.Beam(hook, cageTop + Vector3.up * 0.3f, 0.035f, 0.035f);
            var hang = Quaternion.Euler(4f, 0f, -7f);
            const float radius = 0.44f;
            const float tall = 1.72f;
            const int bars = 10;
            var bottom = cageTop - hang * (Vector3.up * tall);
            for (var i = 0; i < bars; i++)
            {
                if (i == 2 || i == 3)
                {
                    continue;
                }
                var angle = i * Tau / bars;
                var offset = hang * new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                mesh.Beam(bottom + offset, cageTop + offset, 0.035f, 0.035f);
                mesh.Beam(cageTop + offset, cageTop + hang * (Vector3.up * 0.3f), 0.03f, 0.03f);
            }
            var doorHinge = hang * new Vector3(Mathf.Cos(4 * Tau / bars) * radius, 0f, Mathf.Sin(4 * Tau / bars) * radius);
            var doorDir = hang * Quaternion.Euler(0f, -40f, 0f) * new Vector3(Mathf.Cos(2 * Tau / bars), 0f, Mathf.Sin(2 * Tau / bars)).normalized;
            for (var k = 1; k <= 2; k++)
            {
                var p = doorHinge + doorDir * (0.26f * k);
                mesh.Beam(bottom + p + Vector3.up * 0.06f, cageTop + p - Vector3.up * 0.04f, 0.03f, 0.03f);
            }
            for (var r = 0; r < 3; r++)
            {
                var ringCenter = Vector3.Lerp(bottom, cageTop, r * 0.5f);
                var previous = ringCenter + hang * new Vector3(radius, 0f, 0f);
                for (var i = 1; i <= 12; i++)
                {
                    var angle = i * Tau / 12f;
                    var point = ringCenter + hang * new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    mesh.Beam(previous, point, 0.04f, 0.04f);
                    previous = point;
                }
            }
            mesh.Beam(bottom + hang * new Vector3(-radius, 0f, 0f), bottom + hang * new Vector3(radius, 0f, 0f), 0.04f, 0.04f);
            mesh.Beam(bottom + hang * new Vector3(0f, 0f, -radius), bottom + hang * new Vector3(0f, 0f, radius), 0.04f, 0.04f);
            mesh.Place(Vector3.zero);
        }

        public static void Well(MeshBuilder mesh, Vector3 center, float yaw, int stoneSubmesh, int woodSubmesh, int ironSubmesh)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            mesh.Place(center, rotation);
            mesh.Submesh(stoneSubmesh);
            mesh.Lathe(new[]
            {
                new Vector2(0.72f, 0.15f), new Vector2(0.72f, 0.9f), new Vector2(0.72f, 0.9f), new Vector2(1.02f, 0.92f),
                new Vector2(1.02f, 0.92f), new Vector2(1.02f, -0.1f)
            }, 14, false, 0.1f);
            mesh.Submesh(woodSubmesh);
            mesh.Beam(new Vector3(-0.9f, 0.4f, 0f), new Vector3(-0.86f, 2.25f, 0f), 0.15f, 0.13f);
            mesh.Beam(new Vector3(0.9f, 0.4f, 0f), new Vector3(0.84f, 1.5f, 0.05f), 0.15f, 0.13f);
            mesh.Beam(new Vector3(-1.05f, 2.15f, 0f), new Vector3(0.3f, 1.62f, 0.02f), 0.12f, 0.12f);
            mesh.Beam(new Vector3(0.75f, 0.05f, 0.9f), new Vector3(1.9f, 0.05f, 0.6f), 0.14f, 0.12f);
            mesh.Submesh(ironSubmesh);
            mesh.Beam(new Vector3(-0.4f, 1.95f, 0f), new Vector3(-0.38f, 0.75f, 0.02f), 0.025f, 0.025f);
            mesh.Lathe(new[]
            {
                new Vector2(0f, -0.28f), new Vector2(0.15f, -0.28f), new Vector2(0.15f, -0.28f), new Vector2(0.18f, 0f), new Vector2(0.18f, 0f), new Vector2(0f, 0f)
            }, 10, false, 0f);
            mesh.Place(Vector3.zero);
        }

        private static void TippedCart(MeshBuilder mesh, Vector3 position, Quaternion heading, int woodSubmesh, int ironSubmesh)
        {
            mesh.Place(position, heading);
            mesh.Submesh(woodSubmesh);
            mesh.Box(new Vector3(0f, 0.72f, -0.28f), new Vector3(2.5f, 1.3f, 0.1f), true);
            mesh.Box(new Vector3(0f, 0.08f, -0.5f), new Vector3(2.3f, 0.06f, 0.42f), true);
            mesh.Box(new Vector3(0.3f, 1.36f, -0.48f), new Vector3(1.6f, 0.06f, 0.36f), true);
            mesh.Box(new Vector3(-1.22f, 0.72f, -0.5f), new Vector3(0.06f, 1.2f, 0.4f), true);
            mesh.Beam(new Vector3(0f, 0.05f, 0f), new Vector3(0f, 1.62f, 0f), 0.09f, 0.09f);
            mesh.Beam(new Vector3(1.2f, 0.25f, -0.3f), new Vector3(2.9f, 0.08f, -0.55f), 0.09f, 0.07f);
            mesh.Beam(new Vector3(1.2f, 1.2f, -0.3f), new Vector3(2.7f, 0.75f, -0.6f), 0.09f, 0.07f);
            Wheel(mesh, position + heading * new Vector3(0f, 0.09f, 0f), heading * Quaternion.Euler(-90f, 0f, 0f), 0.55f, 0.1f, 8, 0, woodSubmesh, ironSubmesh);
            Wheel(mesh, position + heading * new Vector3(0f, 1.6f, 0f), heading * Quaternion.Euler(-90f, 0f, 0f), 0.55f, 0.1f, 8, 0x0A, woodSubmesh, ironSubmesh);
            mesh.Place(Vector3.zero);
        }

        private static void Rag(MeshBuilder mesh, SeededRandom random, Vector3 left, Vector3 right, float length, float u0, float u1)
        {
            const int rows = 3;
            var phase = random.Range(0f, Tau);
            var drift = new Vector3(random.Range(-0.12f, 0.12f), 0f, random.Range(-0.2f, 0.2f));
            var previousLeft = left;
            var previousRight = right;
            for (var k = 1; k <= rows; k++)
            {
                var t = (float)k / rows;
                var sway = drift * t + new Vector3(Mathf.Sin(phase + t * 2.3f) * 0.05f, 0f, Mathf.Cos(phase + t * 1.7f) * 0.07f) * t;
                var narrow = Vector3.Lerp(Vector3.zero, (right - left) * 0.12f, t);
                var nextLeft = left + narrow + sway - Vector3.up * (length * t);
                var nextRight = right - narrow + sway - Vector3.up * (length * t * random.Range(0.85f, 1.05f));
                var vTop = 0.46f * (1f - (float)(k - 1) / rows);
                var vBottom = 0.46f * (1f - t);
                mesh.QuadUv(nextLeft, previousLeft, previousRight, nextRight, new Vector2(u0, vBottom), new Vector2(u1, vTop));
                previousLeft = nextLeft;
                previousRight = nextRight;
            }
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
