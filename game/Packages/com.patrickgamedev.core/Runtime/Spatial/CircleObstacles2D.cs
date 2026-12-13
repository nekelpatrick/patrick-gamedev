using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class CircleObstacles2D
    {
        private const int MaxLineSteps = 100000;
        private const int PushPasses = 4;
        private const float Settled = 0.0001f;
        private const float ClearTolerance = 0.001f;
        private const float CancelShare = 0.1f;

        private Vector2[] _centers;
        private float[] _radii;
        private int _count;

        public CircleObstacles2D(int capacity = 64)
        {
            var size = Math.Max(1, capacity);
            _centers = new Vector2[size];
            _radii = new float[size];
        }

        public int Count => _count;

        public bool Add(Vector2 center, float radius)
        {
            if (!(radius > 0f) || float.IsInfinity(radius) || !float.IsFinite(center.x) || !float.IsFinite(center.y))
            {
                return false;
            }
            if (_count == _centers.Length)
            {
                Array.Resize(ref _centers, _count * 2);
                Array.Resize(ref _radii, _count * 2);
            }
            _centers[_count] = center;
            _radii[_count] = radius;
            _count++;
            return true;
        }

        public int AddLine(Vector2 from, Vector2 to, float radius, float spacing)
        {
            if (!(spacing > 0f) || float.IsInfinity(spacing))
            {
                throw new ArgumentOutOfRangeException(nameof(spacing), "Circles along a line need a finite spacing above zero.");
            }
            if (!float.IsFinite(from.x) || !float.IsFinite(from.y) || !float.IsFinite(to.x) || !float.IsFinite(to.y))
            {
                return 0;
            }
            var exact = Math.Ceiling((double)Vector2.Distance(from, to) / spacing);
            if (!(exact <= MaxLineSteps))
            {
                throw new ArgumentOutOfRangeException(nameof(spacing), "A line this long needs a wider spacing.");
            }
            var steps = (int)exact;
            var added = 0;
            for (var i = 0; i <= steps; i++)
            {
                var t = steps > 0 ? (float)i / steps : 0f;
                if (Add(Vector2.Lerp(from, to, t), radius))
                {
                    added++;
                }
            }
            return added;
        }

        public void Get(int index, out Vector2 center, out float radius)
        {
            if (index < 0 || index >= _count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
            center = _centers[index];
            radius = _radii[index];
        }

        public void Clear()
        {
            _count = 0;
        }

        public Vector2 PushOut(Vector2 position, float radius)
        {
            var velocity = Vector2.zero;
            return PushOut(position, radius, ref velocity, 0f);
        }

        public Vector2 PushOut(Vector2 position, float radius, ref Vector2 velocity, float bounce)
        {
            var body = radius > 0f ? radius : 0f;
            var reflect = 1f + (bounce > 0f ? bounce : 0f);
            var start = position;
            for (var pass = 0; pass < PushPasses; pass++)
            {
                var moved = false;
                for (var i = 0; i < _count; i++)
                {
                    var away = position - _centers[i];
                    var reach = _radii[i] + body;
                    var sqr = away.sqrMagnitude;
                    if (sqr >= reach * reach)
                    {
                        continue;
                    }
                    var distance = Mathf.Sqrt(sqr);
                    if (reach - distance > Settled)
                    {
                        moved = true;
                    }
                    var normal = distance > 0.0001f ? away / distance : Vector2.right;
                    position = _centers[i] + normal * reach;
                    var into = Vector2.Dot(velocity, normal);
                    if (into < 0f)
                    {
                        velocity -= normal * (into * reflect);
                    }
                }
                if (!moved)
                {
                    break;
                }
            }
            if (IsClear(position, body))
            {
                return position;
            }
            return Unstick(start, position, body, ref velocity, reflect);
        }

        public bool IsClear(Vector2 point, float radius)
        {
            var body = radius > 0f ? radius : 0f;
            for (var i = 0; i < _count; i++)
            {
                var inner = _radii[i] + body - ClearTolerance;
                if (inner > 0f && (point - _centers[i]).sqrMagnitude < inner * inner)
                {
                    return false;
                }
            }
            return true;
        }

        private Vector2 Unstick(Vector2 start, Vector2 fallback, float body, ref Vector2 velocity, float reflect)
        {
            var best = fallback;
            var bestSqr = float.PositiveInfinity;
            for (var i = 0; i < _count; i++)
            {
                var reachI = _radii[i] + body;
                if ((start - _centers[i]).sqrMagnitude >= reachI * reachI)
                {
                    continue;
                }
                Consider(Rim(i, start, body), start, body, ref best, ref bestSqr);
                for (var j = 0; j < _count; j++)
                {
                    if (j == i)
                    {
                        continue;
                    }
                    var reachJ = _radii[j] + body;
                    var between = _centers[j] - _centers[i];
                    var distance = between.magnitude;
                    if (distance < 0.0001f || distance >= reachI + reachJ || distance <= Mathf.Abs(reachI - reachJ))
                    {
                        continue;
                    }
                    Consider(Rim(j, start, body), start, body, ref best, ref bestSqr);
                    var axis = between / distance;
                    var along = (reachI * reachI - reachJ * reachJ + distance * distance) / (2f * distance);
                    var middle = _centers[i] + axis * along;
                    var side = new Vector2(-axis.y, axis.x) * Mathf.Sqrt(Mathf.Max(0f, reachI * reachI - along * along));
                    Consider(middle + side, start, body, ref best, ref bestSqr);
                    Consider(middle - side, start, body, ref best, ref bestSqr);
                }
            }
            if (float.IsPositiveInfinity(bestSqr))
            {
                return fallback;
            }
            for (var i = 0; i < _count; i++)
            {
                var away = best - _centers[i];
                var reach = _radii[i] + body + ClearTolerance;
                var sqr = away.sqrMagnitude;
                if (sqr > reach * reach || sqr < 0.00000001f)
                {
                    continue;
                }
                var normal = away / Mathf.Sqrt(sqr);
                var into = Vector2.Dot(velocity, normal);
                if (into < 0f)
                {
                    velocity -= normal * (into * reflect);
                }
            }
            return best;
        }

        private Vector2 Rim(int index, Vector2 point, float body)
        {
            var away = point - _centers[index];
            var distance = away.magnitude;
            var normal = distance > 0.0001f ? away / distance : Vector2.right;
            return _centers[index] + normal * (_radii[index] + body);
        }

        private void Consider(Vector2 candidate, Vector2 start, float body, ref Vector2 best, ref float bestSqr)
        {
            var sqr = (candidate - start).sqrMagnitude;
            if (sqr < bestSqr && IsClear(candidate, body))
            {
                best = candidate;
                bestSqr = sqr;
            }
        }

        public Vector2 Steer(Vector2 from, Vector2 direction, float radius, float margin, float lookAhead, float strength)
        {
            var length = direction.magnitude;
            if (length < 0.0001f)
            {
                return Vector2.zero;
            }
            var heading = direction / length;
            var look = Mathf.Max(0f, lookAhead);
            var body = radius > 0f ? radius : 0f;
            var push = Vector2.zero;
            var pushSum = 0f;
            var blocked = 0f;
            for (var i = 0; i < _count; i++)
            {
                var toCenter = _centers[i] - from;
                var reach = _radii[i] + radius + margin;
                if (reach <= 0f)
                {
                    continue;
                }
                var ahead = Vector2.Dot(toCenter, heading);
                if (ahead <= 0f || ahead > reach + look)
                {
                    continue;
                }
                var lateral = toCenter - heading * ahead;
                var lateralDistance = lateral.magnitude;
                if (lateralDistance >= reach)
                {
                    continue;
                }
                var away = lateralDistance > 0.001f ? -lateral / lateralDistance : new Vector2(-heading.y, heading.x);
                var closeness = 1f - Mathf.Clamp01((ahead - reach * 0.5f) / (reach + look));
                var weight = (1f - lateralDistance / reach) * closeness * strength;
                push += away * weight;
                pushSum += Mathf.Abs(weight);
                if (lateralDistance < _radii[i] + body)
                {
                    blocked = Mathf.Max(blocked, Mathf.Abs(weight));
                }
            }
            var cancelled = pushSum * CancelShare;
            if (blocked > 0f && push.sqrMagnitude < cancelled * cancelled)
            {
                var left = new Vector2(-heading.y, heading.x);
                push += (Vector2.Dot(push, left) < 0f ? -left : left) * blocked;
            }
            var result = heading + push;
            return result.sqrMagnitude > 0.0001f ? result.normalized : heading;
        }
    }
}
