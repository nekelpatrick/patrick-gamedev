using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class ThornShapes
    {
        private const float Tau = Mathf.PI * 2f;

        private static readonly Vector3[] _points = new Vector3[24];
        private static readonly float[] _radii = new float[24];
        private static readonly Vector3[] _forks = new Vector3[4];
        private static readonly Vector3[] _forkHeadings = new Vector3[4];
        private static readonly float[] _forkRadii = new float[4];
        private static readonly Vector3[] _path = new Vector3[24];

        public static int PathCount { get; private set; }

        public static Vector3 PathPoint(int index)
        {
            return _path[Mathf.Clamp(index, 0, _path.Length - 1)];
        }

        public static void Thorn(MeshBuilder mesh, SeededRandom random, Vector3 root, Vector3 direction, float length, float radius, float bend, int barbs)
        {
            const int steps = 5;
            if (direction.sqrMagnitude < 1e-6f || length < 0.05f)
            {
                return;
            }
            direction.Normalize();
            var axis = Quaternion.AngleAxis(random.Range(0f, 360f), direction) * Perpendicular(direction);
            var turn = Quaternion.AngleAxis(bend / steps, axis);
            var heading = direction;
            var segment = (length + 0.3f) / steps;
            var position = root - direction * 0.3f;
            for (var i = 0; i <= steps; i++)
            {
                var t = (float)i / steps;
                _points[i] = position;
                _radii[i] = i == steps ? 0f : radius * Mathf.Pow(1f - t * 0.94f, 1.15f) * (0.92f + 0.16f * random.Value());
                position += heading * segment;
                heading = turn * heading;
            }
            mesh.Tube(_points, _radii, steps + 1, 5, random.Range(0f, Tau), false);
            for (var b = 0; b < barbs; b++)
            {
                var along = random.Range(0.25f, 0.78f) * steps;
                var i0 = Mathf.Min(steps - 1, Mathf.FloorToInt(along));
                var f = along - i0;
                var p = Vector3.Lerp(_points[i0], _points[i0 + 1], f);
                var axisDir = (_points[i0 + 1] - _points[i0]).normalized;
                var r = Mathf.Lerp(_radii[i0], _radii[i0 + 1], f);
                var outward = Quaternion.AngleAxis(random.Range(0f, 360f), axisDir) * Perpendicular(axisDir);
                var barb = (outward * 0.85f + axisDir * 0.6f).normalized;
                mesh.Spike(p - barb * (r * 0.4f), barb, r + length * random.Range(0.07f, 0.15f), r * 0.55f, 0f, 4, random.Range(0f, Tau), false);
            }
        }

        public static void Bramble(MeshBuilder mesh, SeededRandom random, Vector3 from, Vector3 to, float radius, float sag, int barbs)
        {
            const int steps = 9;
            var delta = to - from;
            var length = delta.magnitude;
            if (length < 0.1f)
            {
                return;
            }
            var along = delta / length;
            var side = Perpendicular(along);
            var lift = Vector3.Cross(side, along);
            var phaseA = random.Range(0f, Tau);
            var phaseB = random.Range(0f, Tau);
            var wobble = Mathf.Min(0.35f, length * 0.06f);
            for (var i = 0; i <= steps; i++)
            {
                var t = (float)i / steps;
                var p = from + delta * t;
                p -= Vector3.up * (sag * 4f * t * (1f - t));
                p += side * (Mathf.Sin(t * 7.3f + phaseA) * wobble);
                p += lift * (Mathf.Sin(t * 9.1f + phaseB) * wobble * 0.7f);
                _points[i] = p;
                _radii[i] = i == steps ? 0f : radius * Mathf.Lerp(1f, 0.45f, t);
            }
            mesh.Tube(_points, _radii, steps + 1, 5, phaseA, false);
            for (var b = 0; b < barbs; b++)
            {
                var at = random.Range(0.08f, 0.9f) * steps;
                var i0 = Mathf.Min(steps - 1, Mathf.FloorToInt(at));
                var f = at - i0;
                var p = Vector3.Lerp(_points[i0], _points[i0 + 1], f);
                var axisDir = (_points[i0 + 1] - _points[i0]).normalized;
                var r = Mathf.Lerp(_radii[i0], _radii[i0 + 1], f);
                var outward = Quaternion.AngleAxis(random.Range(0f, 360f), axisDir) * Perpendicular(axisDir);
                var barb = (outward + axisDir * random.Range(-0.3f, 0.5f)).normalized;
                mesh.Spike(p - barb * (r * 0.3f), barb, r + random.Range(0.12f, 0.32f), r * 0.6f, 0f, 4, random.Range(0f, Tau), false);
            }
        }

        public static void Root(MeshBuilder mesh, SeededRandom random, Vector3 start, Vector3 direction, float length, float radius, float rise, int forks)
        {
            const int steps = 10;
            PathCount = 0;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-6f || length < 0.2f)
            {
                return;
            }
            direction.Normalize();
            forks = Mathf.Clamp(forks, 0, _forks.Length);
            var heading = direction;
            var position = new Vector3(start.x, 0f, start.z);
            var step = length / steps;
            var curl = random.Range(-0.22f, 0.22f);
            var forkCount = 0;
            for (var i = 0; i <= steps; i++)
            {
                var t = (float)i / steps;
                var r = i == steps ? 0f : radius * Mathf.Pow(1f - t * 0.96f, 0.9f);
                var bury = Mathf.Lerp(0.55f, 0.15f, Mathf.Clamp01(t * 3f));
                var y = rise * (1f - WorldNoise.Smoothstep(0f, 0.32f, t)) + r * bury;
                _points[i] = new Vector3(position.x, y, position.z);
                _radii[i] = r;
                if (forkCount < forks && i >= 3 && i <= 6 && random.Value() < 0.45f)
                {
                    var sign = random.Value() < 0.5f ? -1f : 1f;
                    _forks[forkCount] = _points[i];
                    _forkHeadings[forkCount] = Quaternion.Euler(0f, sign * random.Range(28f, 55f), 0f) * heading;
                    _forkRadii[forkCount] = r * 0.55f;
                    forkCount++;
                }
                heading = Quaternion.Euler(0f, (curl + random.Range(-0.35f, 0.35f)) * Mathf.Rad2Deg * 0.5f, 0f) * heading;
                position += heading * step;
            }
            mesh.Tube(_points, _radii, steps + 1, 6, random.Range(0f, Tau), false);
            for (var i = 0; i <= steps; i++)
            {
                _path[i] = _points[i];
            }
            PathCount = steps + 1;
            for (var k = 0; k < forkCount; k++)
            {
                var forkStart = _forks[k];
                var forkHeading = _forkHeadings[k];
                var forkRadius = _forkRadii[k];
                var forkLength = length * random.Range(0.3f, 0.5f);
                Twig(mesh, random, forkStart, forkHeading, forkLength, forkRadius);
            }
        }

        public static void Barbs(MeshBuilder mesh, SeededRandom random, Vector3 center, float spread, int count, float minLength, float maxLength)
        {
            for (var i = 0; i < count; i++)
            {
                var offset = random.InsideUnitCircle() * spread;
                var lean = new Vector3(random.Range(-0.6f, 0.6f), 1f, random.Range(-0.6f, 0.6f));
                var length = random.Range(minLength, maxLength);
                mesh.Spike(center + new Vector3(offset.x, -0.1f, offset.y), lean, length, length * random.Range(0.06f, 0.1f), 0f, 4, random.Range(0f, Tau), false);
            }
        }

        private static void Twig(MeshBuilder mesh, SeededRandom random, Vector3 start, Vector3 heading, float length, float radius)
        {
            const int steps = 6;
            var position = start;
            var step = length / steps;
            for (var i = 0; i <= steps; i++)
            {
                var t = (float)i / steps;
                var r = i == steps ? 0f : radius * (1f - t * 0.95f);
                _points[i] = new Vector3(position.x, Mathf.Lerp(start.y, r * 0.2f, WorldNoise.Smoothstep(0f, 0.5f, t)), position.z);
                _radii[i] = r;
                heading = Quaternion.Euler(0f, random.Range(-18f, 18f), 0f) * heading;
                position += heading * step;
            }
            mesh.Tube(_points, _radii, steps + 1, 5, random.Range(0f, Tau), false);
        }

        private static Vector3 Perpendicular(Vector3 direction)
        {
            var side = Vector3.Cross(direction, Vector3.up);
            if (side.sqrMagnitude < 1e-4f)
            {
                side = Vector3.Cross(direction, Vector3.right);
            }
            return side.normalized;
        }
    }
}
