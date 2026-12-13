using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class BlightFibres
    {
        public const int ArcSteps = 10;
        public const int TailSteps = 5;
        public const int HookSteps = 8;
        public const int MaxPoints = ArcSteps + 2 * TailSteps + 1;
        public const float Lift = 0.6f;
        public const float HookShare = 0.24f;
        public const float MaxTilt = 1.05f;
        public const float TailFlex = 0.5f;
        public const float ForkChance = 0.4f;
        public const float MinHookBend = 30f;
        public const float MaxHookBend = 95f;
        public const float BluntTip = 0.42f;
        public const float KnotSwell = 0.45f;
        public const float KinkDegrees = 26f;
        public const float TipStep = 0.3f;
        private const float Tau = Mathf.PI * 2f;
        private const float CarrierRound = 0.9f;

        private static readonly Vector3[] _points = new Vector3[MaxPoints];
        private static readonly float[] _radii = new float[MaxPoints];
        private static readonly Vector3[] _carriers = new Vector3[MaxPoints];
        private static readonly float[] _swell = new float[MaxPoints];
        private static readonly float[] _flex = new float[MaxPoints];
        private static readonly Vector3[] _forkPoints = new Vector3[TailSteps + 1];
        private static readonly float[] _forkRadii = new float[TailSteps + 1];
        private static readonly Vector3[] _forkCarriers = new Vector3[TailSteps + 1];
        private static readonly float[] _forkSwell = new float[TailSteps + 1];
        private static readonly float[] _forkFlex = new float[TailSteps + 1];
        private static readonly Vector3[] _arc = new Vector3[ArcSteps + 1];
        private static readonly float[] _reach = new float[ArcSteps + 1];
        private static readonly Vector3[] _tail = new Vector3[TailSteps + 1];

        public static void ArcFrame(float heading, float tilt, out Vector3 side, out Vector3 up, out Vector3 axis)
        {
            tilt = Mathf.Clamp(tilt, -MaxTilt, MaxTilt);
            axis = new Vector3(Mathf.Cos(heading) * Mathf.Cos(tilt), Mathf.Sin(tilt), Mathf.Sin(heading) * Mathf.Cos(tilt));
            side = Vector3.Cross(Vector3.up, axis).normalized;
            up = Vector3.Cross(axis, side);
        }

        public static Vector3 ArcDirection(Vector3 side, Vector3 up, Vector3 axis, float theta, float wander)
        {
            return (side * Mathf.Cos(theta) + up * Mathf.Sin(theta) + axis * wander).normalized;
        }

        public static void Tighten(float[] values, int count, int passes)
        {
            for (var p = 0; p < passes; p++)
            {
                for (var i = 1; i < count - 1; i++)
                {
                    var mid = (values[i - 1] + values[i + 1]) * 0.5f;
                    if (mid > values[i])
                    {
                        values[i] = mid;
                    }
                }
            }
        }

        public static float Taper(float t)
        {
            return t >= 1f ? 0f : Mathf.Pow(1f - Mathf.Clamp01(t), 0.8f);
        }

        public static float HookWeight(float t)
        {
            return 0.25f + WorldNoise.Smoothstep(0.3f, 1f, t);
        }

        public static float HookBend(float curl)
        {
            return Mathf.Clamp(Mathf.Abs(curl) * 0.35f, MinHookBend, MaxHookBend);
        }

        public static float HookTaper(float t)
        {
            return t >= 1f ? 0f : Mathf.Lerp(1f, BluntTip, Mathf.Pow(Mathf.Clamp01(t), 0.8f));
        }

        public static void Bind(MeshBuilder mesh, SeededRandom random, Vector3 center, float floor, int count, float radius, float swell, float tailLength, int sides)
        {
            if (count <= 0 || radius < 0.004f)
            {
                return;
            }
            var spin = random.Range(0f, Mathf.PI);
            for (var k = 0; k < count; k++)
            {
                var heading = spin + (k + random.Range(-0.4f, 0.4f)) * Mathf.PI / count;
                ArcFrame(heading, random.Range(-MaxTilt, MaxTilt), out var side, out var up, out var axis);
                var from = -random.Range(0.1f, 0.45f);
                var to = Mathf.PI + random.Range(0.1f, 0.45f);
                var burrow = random.Value() < 0.3f;
                var emerge = !burrow && random.Value() < 0.3f;
                if (burrow)
                {
                    to = random.Range(0.4f, 0.8f) * Mathf.PI;
                }
                if (emerge)
                {
                    from = random.Range(0.2f, 0.6f) * Mathf.PI;
                }
                var wander = random.Range(0.1f, 0.32f) * (random.Value() < 0.5f ? -1f : 1f);
                var curls = random.Range(2f, 5f);
                var phase = random.Range(0f, Tau);
                var r = radius * random.Range(0.7f, 1.3f);
                for (var i = 0; i <= ArcSteps; i++)
                {
                    var theta = Mathf.Lerp(from, to, (float)i / ArcSteps);
                    var direction = ArcDirection(side, up, axis, theta, wander * Mathf.Sin(theta * curls + phase));
                    _arc[i] = direction;
                    _reach[i] = BlightLumps.Radius(direction);
                }
                Tighten(_reach, ArcSteps + 1, 3);
                var floorY = center.y + floor + r * 0.5f;
                var length = tailLength * random.Range(0.6f, 1.25f);
                var n = 0;
                if (!emerge)
                {
                    n = AddTail(mesh, random, 0, ArcPoint(center, 0, r * Lift, floorY), Outward(_arc[0], side), length, r, floorY, true);
                }
                for (var i = 0; i <= ArcSteps; i++)
                {
                    var sink = (burrow && i == ArcSteps) || (emerge && i == 0);
                    _points[n] = ArcPoint(center, i, sink ? -r * 1.5f : r * Lift, floorY);
                    _radii[n] = sink ? 0f : r * (0.85f + 0.3f * Mathf.Abs(Mathf.Sin(i * 1.7f + phase)));
                    _carriers[n] = _arc[i];
                    _swell[n] = swell;
                    _flex[n] = 0f;
                    n++;
                }
                if (!burrow)
                {
                    n = AddTail(mesh, random, n, _points[n - 1], Outward(_arc[ArcSteps], -side), length * random.Range(0.7f, 1.1f), r, floorY, false);
                }
                EmitPath(mesh, _points, _radii, _carriers, _swell, _flex, n, sides, length / BlightShapes.TendrilSpan);
            }
        }

        public static float Hook(MeshBuilder mesh, SeededRandom random, Vector3 root, Vector3 heading, float length, float radius, float curl, int sides)
        {
            heading.y = 0f;
            if (heading.sqrMagnitude < 1e-6f)
            {
                heading = Vector3.forward;
            }
            heading.Normalize();
            length *= HookShare;
            if (length < 0.05f || radius < 0.004f)
            {
                return 0f;
            }
            var axis = Vector3.Cross(Vector3.up, heading).normalized;
            var lean = random.Range(0.35f, 0.65f);
            var direction = (Vector3.up * (1f - lean) + heading * lean).normalized;
            var bend = HookBend(curl);
            var step = length / (HookSteps - 1f + TipStep);
            var knotA = random.Range(1, HookSteps - 2);
            var knotB = random.Range(3, HookSteps - 1);
            var weightSum = 0f;
            for (var i = 0; i < HookSteps; i++)
            {
                weightSum += HookWeight((i + 0.5f) / HookSteps);
            }
            var position = root;
            var top = root.y;
            for (var i = 0; i <= HookSteps; i++)
            {
                var t = (float)i / HookSteps;
                var flare = 1f + 0.35f * (1f - WorldNoise.Smoothstep(0f, 0.25f, t));
                var knot = i == knotA || i == knotB ? KnotSwell * random.Range(0.6f, 1f) : random.Range(-0.08f, 0.08f);
                _points[i] = position;
                _radii[i] = radius * flare * HookTaper(t) * (1f + knot);
                _carriers[i] = Vector3.zero;
                _swell[i] = 0.04f;
                _flex[i] = Mathf.Pow(t, 1.6f) * 0.45f;
                top = Mathf.Max(top, position.y);
                if (i == HookSteps)
                {
                    break;
                }
                var turn = bend * HookWeight((i + 0.5f) / HookSteps) / Mathf.Max(weightSum, 1e-4f);
                var kink = Quaternion.AngleAxis(random.Range(-KinkDegrees, KinkDegrees), Vector3.up) * Quaternion.AngleAxis(random.Range(-KinkDegrees, KinkDegrees) * 0.6f, axis);
                direction = kink * Quaternion.AngleAxis(turn, axis) * direction;
                position += direction * (i == HookSteps - 1 ? step * TipStep : step);
            }
            EmitPath(mesh, _points, _radii, _carriers, _swell, _flex, HookSteps + 1, sides, length / BlightShapes.TendrilSpan);
            return top - root.y;
        }

        private static Vector3 ArcPoint(Vector3 center, int index, float lift, float floorY)
        {
            var point = center + _arc[index] * (_reach[index] + lift);
            if (point.y < floorY)
            {
                point.y = floorY;
            }
            return point;
        }

        private static Vector3 Outward(Vector3 direction, Vector3 fallback)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f)
            {
                direction = fallback;
                direction.y = 0f;
            }
            return direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.forward;
        }

        private static int AddTail(MeshBuilder mesh, SeededRandom random, int n, Vector3 start, Vector3 heading, float length, float radius, float groundY, bool reversed)
        {
            groundY = Mathf.Min(start.y, groundY - radius * 0.2f);
            var step = length / TailSteps;
            var position = start;
            _tail[0] = start;
            for (var j = 1; j <= TailSteps; j++)
            {
                heading = Quaternion.Euler(0f, random.Range(-24f, 24f), 0f) * heading;
                position += heading * step;
                position.y = Mathf.Lerp(start.y, groundY, WorldNoise.Smoothstep(0f, 2f, j));
                _tail[j] = position;
            }
            for (var s = 1; s <= TailSteps; s++)
            {
                var j = reversed ? TailSteps + 1 - s : s;
                var t = (float)j / TailSteps;
                _points[n] = _tail[j];
                _radii[n] = radius * Taper(t);
                _carriers[n] = Vector3.zero;
                _swell[n] = 0f;
                _flex[n] = Mathf.Pow(t, 1.2f) * TailFlex;
                n++;
            }
            if (random.Value() < ForkChance)
            {
                Fork(mesh, random, random.Range(2, TailSteps - 1), length, radius);
            }
            return n;
        }

        private static void Fork(MeshBuilder mesh, SeededRandom random, int at, float length, float radius)
        {
            var along = _tail[at + 1] - _tail[at - 1];
            along.y = 0f;
            if (along.sqrMagnitude < 1e-6f)
            {
                return;
            }
            var heading = Quaternion.Euler(0f, (random.Value() < 0.5f ? -1f : 1f) * random.Range(28f, 55f), 0f) * along.normalized;
            var steps = TailSteps - 2;
            var step = length * 0.5f / steps;
            var width = radius * Taper((float)at / TailSteps) * 0.75f;
            _forkPoints[0] = _tail[at];
            for (var j = 0; j <= steps; j++)
            {
                if (j > 0)
                {
                    heading = Quaternion.Euler(0f, random.Range(-20f, 20f), 0f) * heading;
                    _forkPoints[j] = _forkPoints[j - 1] + heading * step;
                }
                var t = (float)j / steps;
                _forkRadii[j] = width * Taper(t);
                _forkCarriers[j] = Vector3.zero;
                _forkSwell[j] = 0f;
                _forkFlex[j] = Mathf.Pow(t, 1.2f) * TailFlex;
            }
            EmitPath(mesh, _forkPoints, _forkRadii, _forkCarriers, _forkSwell, _forkFlex, steps + 1, 3, length * 0.5f / BlightShapes.TendrilSpan);
        }

        private static void EmitPath(MeshBuilder mesh, Vector3[] points, float[] radii, Vector3[] carriers, float[] swell, float[] flex, int count, int sides, float span)
        {
            if (count < 2)
            {
                return;
            }
            sides = Mathf.Clamp(sides, 3, 8);
            var start = mesh.VertexCount;
            var stride = sides + 1;
            var right = Vector3.zero;
            var along = 0f;
            for (var i = 0; i < count; i++)
            {
                var tangent = points[Mathf.Min(count - 1, i + 1)] - points[Mathf.Max(0, i - 1)];
                tangent = tangent.sqrMagnitude > 1e-12f ? tangent.normalized : Vector3.forward;
                if (i == 0)
                {
                    right = Vector3.Cross(Vector3.up, tangent);
                    if (right.sqrMagnitude < 1e-6f)
                    {
                        right = Vector3.right;
                    }
                }
                right -= tangent * Vector3.Dot(right, tangent);
                right = right.sqrMagnitude > 1e-8f ? right.normalized : Vector3.right;
                var up = Vector3.Cross(tangent, right);
                if (i > 0)
                {
                    along += (points[i] - points[i - 1]).magnitude;
                }
                mesh.Paint(BlightShapes.Paint(swell[i], 1f, span, 1f - flex[i]));
                var carrier = carriers[i];
                var carried = carrier.sqrMagnitude > 0.25f;
                var girth = Tau * Mathf.Max(radii[i], 0.01f);
                for (var k = 0; k <= sides; k++)
                {
                    var angle = (k == sides ? 0f : (float)k / sides) * Tau;
                    var radial = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    var normal = carried ? (carrier + radial * CarrierRound).normalized : radial;
                    mesh.Vertex(points[i] + radial * radii[i], normal, new Vector2((float)k / sides * girth, along));
                }
            }
            for (var i = 0; i < count - 1; i++)
            {
                for (var k = 0; k < sides; k++)
                {
                    var a = start + i * stride + k;
                    var c = a + stride;
                    mesh.Indices(a, a + 1, c + 1);
                    mesh.Indices(a, c + 1, c);
                }
            }
        }
    }
}
