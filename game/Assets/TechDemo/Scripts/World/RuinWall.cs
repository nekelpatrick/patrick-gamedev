using UnityEngine;

namespace TechDemo
{
    public static class RuinWall
    {
        private const int MaxIntervals = 900;
        private const float ArchStep = 0.14f;
        private const float MinSolid = 0.18f;
        private const float Epsilon = 0.01f;

        private static readonly float[] _startX = new float[MaxIntervals];
        private static readonly float[] _endX = new float[MaxIntervals];
        private static readonly float[] _startBottom = new float[MaxIntervals];
        private static readonly float[] _endBottom = new float[MaxIntervals];
        private static readonly float[] _top = new float[MaxIntervals];
        private static readonly bool[] _solid = new bool[MaxIntervals];

        public static void Build(MeshBuilder mesh, in RuinWallShape shape)
        {
            var count = Collect(shape);
            if (count == 0)
            {
                return;
            }
            var h = shape.Thickness * 0.5f;
            for (var i = 0; i < count; i++)
            {
                if (!_solid[i])
                {
                    continue;
                }
                var xa = _startX[i];
                var xb = _endX[i];
                var ya = _startBottom[i];
                var yb = _endBottom[i];
                var top = _top[i];
                mesh.Quad(new Vector3(xa, ya, -h), new Vector3(xa, top, -h), new Vector3(xb, top, -h), new Vector3(xb, yb, -h));
                mesh.Quad(new Vector3(xb, yb, h), new Vector3(xb, top, h), new Vector3(xa, top, h), new Vector3(xa, ya, h));
                mesh.Quad(new Vector3(xa, top, -h), new Vector3(xa, top, h), new Vector3(xb, top, h), new Vector3(xb, top, -h));
                if (Mathf.Max(ya, yb) > shape.Base + Epsilon)
                {
                    mesh.Quad(new Vector3(xb, yb, -h), new Vector3(xb, yb, h), new Vector3(xa, ya, h), new Vector3(xa, ya, -h));
                }
            }
            for (var i = 0; i <= count; i++)
            {
                var hasLeft = i > 0 && _solid[i - 1];
                var hasRight = i < count && _solid[i];
                var l0 = hasLeft ? _endBottom[i - 1] : 0f;
                var l1 = hasLeft ? _top[i - 1] : 0f;
                var r0 = hasRight ? _startBottom[i] : 0f;
                var r1 = hasRight ? _top[i] : 0f;
                var x = i < count ? _startX[i] : _endX[count - 1];
                Boundary(mesh, x, h, hasLeft, l0, l1, hasRight, r0, r1);
            }
        }

        public static float Arch(in RuinWallShape shape, float x)
        {
            var half = shape.OpeningWidth * 0.5f;
            var left = shape.OpeningCenter - half;
            var right = shape.OpeningCenter + half;
            x = Mathf.Clamp(x, left, right);
            var radius = Mathf.Max(0.5f, shape.OpeningRadius) * shape.OpeningWidth;
            var center = x <= shape.OpeningCenter ? left + radius : right - radius;
            var dx = x - center;
            return shape.OpeningSpring + Mathf.Sqrt(Mathf.Max(0f, radius * radius - dx * dx));
        }

        private static int Collect(in RuinWallShape shape)
        {
            var count = 0;
            var half = shape.Width * 0.5f;
            var hasOpening = shape.OpeningWidth > 0.05f;
            var o0 = shape.OpeningCenter - shape.OpeningWidth * 0.5f;
            var o1 = shape.OpeningCenter + shape.OpeningWidth * 0.5f;
            var columnWidth = Mathf.Max(0.2f, shape.ColumnWidth);
            var x = -half;
            var column = 0;
            while (x < half - 0.001f && count < MaxIntervals - 64)
            {
                var w = columnWidth * (0.7f + 0.6f * WorldNoise.Hash(column, shape.Seed));
                var x1 = Mathf.Min(half, x + w);
                if (half - x1 < columnWidth * 0.35f)
                {
                    x1 = half;
                }
                var top = ColumnTop(shape, (x + x1) * 0.5f, column);
                var a = x;
                while (a < x1 - 0.0001f && count < MaxIntervals - 1)
                {
                    var b = x1;
                    if (hasOpening)
                    {
                        if (a < o0 - 0.0001f && b > o0)
                        {
                            b = o0;
                        }
                        else if (a >= o0 - 0.0001f && a < o1 - 0.0001f)
                        {
                            b = Mathf.Min(b, Mathf.Min(o1, a + ArchStep));
                        }
                    }
                    var middle = (a + b) * 0.5f;
                    var inside = hasOpening && middle > o0 && middle < o1;
                    var ya = inside ? Arch(shape, a) : shape.Base;
                    var yb = inside ? Arch(shape, b) : shape.Base;
                    _startX[count] = a;
                    _endX[count] = b;
                    _startBottom[count] = ya;
                    _endBottom[count] = yb;
                    _top[count] = top;
                    _solid[count] = top - Mathf.Max(ya, yb) >= MinSolid;
                    count++;
                    a = b;
                }
                x = x1;
                column++;
            }
            return count;
        }

        private static float ColumnTop(in RuinWallShape shape, float x, int column)
        {
            var t = x / Mathf.Max(0.01f, shape.Width);
            var top = shape.Height + shape.Slope * t + shape.Gable * (1f - Mathf.Abs(t) * 2f);
            top += (WorldNoise.Hash(column + 101, shape.Seed) - 0.5f) * 2f * shape.Roughness;
            top += (WorldNoise.Smooth(x * 0.35f, shape.Seed + 7) - 0.5f) * shape.Roughness;
            if (shape.NotchDepth > 0f && shape.NotchWidth > 0.01f)
            {
                var d = Mathf.Abs(x - shape.NotchCenter * shape.Width) / (shape.NotchWidth * 0.5f);
                if (d < 1f)
                {
                    top -= shape.NotchDepth * (1f - d * d);
                }
            }
            var course = shape.Course > 0.05f ? shape.Course : 0.3f;
            top = shape.Base + Mathf.Round((top - shape.Base) / course) * course;
            return Mathf.Max(top, shape.Base + course);
        }

        private static void Boundary(MeshBuilder mesh, float x, float h, bool hasLeft, float l0, float l1, bool hasRight, float r0, float r1)
        {
            if (hasLeft)
            {
                if (!hasRight)
                {
                    Side(mesh, x, h, l0, l1, true);
                }
                else
                {
                    if (r0 > l0 + Epsilon)
                    {
                        Side(mesh, x, h, l0, Mathf.Min(l1, r0), true);
                    }
                    if (r1 < l1 - Epsilon)
                    {
                        Side(mesh, x, h, Mathf.Max(l0, r1), l1, true);
                    }
                }
            }
            if (hasRight)
            {
                if (!hasLeft)
                {
                    Side(mesh, x, h, r0, r1, false);
                }
                else
                {
                    if (l0 > r0 + Epsilon)
                    {
                        Side(mesh, x, h, r0, Mathf.Min(r1, l0), false);
                    }
                    if (l1 < r1 - Epsilon)
                    {
                        Side(mesh, x, h, Mathf.Max(r0, l1), r1, false);
                    }
                }
            }
        }

        private static void Side(MeshBuilder mesh, float x, float h, float y0, float y1, bool facingPositive)
        {
            if (y1 - y0 < Epsilon)
            {
                return;
            }
            if (facingPositive)
            {
                mesh.Quad(new Vector3(x, y0, -h), new Vector3(x, y1, -h), new Vector3(x, y1, h), new Vector3(x, y0, h));
            }
            else
            {
                mesh.Quad(new Vector3(x, y0, h), new Vector3(x, y1, h), new Vector3(x, y1, -h), new Vector3(x, y0, -h));
            }
        }
    }
}
