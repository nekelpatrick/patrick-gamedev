using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class MouthRootShapes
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
    }
}
