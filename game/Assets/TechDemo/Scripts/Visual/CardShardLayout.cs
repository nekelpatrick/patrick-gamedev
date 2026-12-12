using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class CardShardLayout
    {
        private const int VirtualGrid = 48;

        public int Count { get; private set; }

        public Mesh[] Meshes { get; private set; }

        public Vector2[] Centers { get; private set; }

        public Vector3[] Sizes { get; private set; }

        public Vector2[] Seeds { get; private set; }

        public Material Material { get; set; }

        public static CardShardLayout Build(CardKindAssets assets, int pieces, SeededRandom random, bool addBackFaces, float thickness)
        {
            float aspect = assets.Aspect;
            float height = assets.Height;
            float minX = assets.MinU * aspect;
            float maxX = assets.MaxU * aspect;
            float pivotX = assets.PivotU * aspect;
            float span = maxX - minX;
            float middle = (minX + maxX) * 0.5f;
            var seeds = new Vector2[pieces];
            for (int i = 0; i < pieces; i++)
            {
                float y = (i + 0.5f + random.Range(-0.3f, 0.3f)) / pieces;
                float x = middle + random.Range(-0.28f, 0.28f) * span;
                seeds[i] = new Vector2(x, Mathf.Clamp(y, 0.05f, 0.95f));
            }
            var lower = new Vector2[pieces];
            var upper = new Vector2[pieces];
            var counts = new int[pieces];
            for (int i = 0; i < pieces; i++)
            {
                lower[i] = new Vector2(float.MaxValue, float.MaxValue);
                upper[i] = new Vector2(float.MinValue, float.MinValue);
            }
            var grid = assets.Opaque;
            int gridWidth = grid != null ? assets.GridWidth : VirtualGrid;
            int gridHeight = grid != null ? assets.GridHeight : VirtualGrid;
            int total = 0;
            for (int gy = 0; gy < gridHeight; gy++)
            {
                for (int gx = 0; gx < gridWidth; gx++)
                {
                    if (grid != null && !grid[gy * gridWidth + gx])
                    {
                        continue;
                    }
                    var point = new Vector2((gx + 0.5f) / gridWidth * aspect, (gy + 0.5f) / gridHeight);
                    if (point.x < minX || point.x > maxX)
                    {
                        continue;
                    }
                    int nearest = Nearest(seeds, point);
                    lower[nearest] = Vector2.Min(lower[nearest], point);
                    upper[nearest] = Vector2.Max(upper[nearest], point);
                    counts[nearest]++;
                    total++;
                }
            }
            var cellSize = new Vector2(aspect / gridWidth, 1f / gridHeight);
            var meshes = new Mesh[pieces];
            var centers = new Vector2[pieces];
            var sizes = new Vector3[pieces];
            var polygon = new Vector2[32];
            var scratch = new Vector2[32];
            int count = 0;
            float minimum = Mathf.Max(4f, total * 0.015f);
            for (int i = 0; i < pieces; i++)
            {
                if (counts[i] < minimum)
                {
                    continue;
                }
                int corners = Cell(seeds, i, minX, maxX, polygon, scratch);
                if (corners < 3)
                {
                    continue;
                }
                var low = lower[i] - cellSize * 0.5f;
                var high = upper[i] + cellSize * 0.5f;
                var center = new Vector2(((low.x + high.x) * 0.5f - pivotX) * height, (low.y + high.y) * 0.5f * height);
                sizes[count] = new Vector3(Mathf.Max(0.08f, (high.x - low.x) * height * 0.8f), Mathf.Max(0.08f, (high.y - low.y) * height * 0.8f), thickness);
                centers[count] = center;
                meshes[count] = CardMeshes.Polygon(polygon, corners, center, pivotX, height, aspect, addBackFaces);
                count++;
            }
            var layout = new CardShardLayout();
            layout.Count = count;
            layout.Meshes = meshes;
            layout.Centers = centers;
            layout.Sizes = sizes;
            layout.Seeds = seeds;
            return layout;
        }

        private static int Nearest(Vector2[] seeds, Vector2 point)
        {
            int nearest = 0;
            float best = float.MaxValue;
            for (int i = 0; i < seeds.Length; i++)
            {
                float distance = (seeds[i] - point).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }
            return nearest;
        }

        private static int Cell(Vector2[] seeds, int index, float minX, float maxX, Vector2[] polygon, Vector2[] scratch)
        {
            polygon[0] = new Vector2(minX, 0f);
            polygon[1] = new Vector2(maxX, 0f);
            polygon[2] = new Vector2(maxX, 1f);
            polygon[3] = new Vector2(minX, 1f);
            int count = 4;
            var seed = seeds[index];
            for (int j = 0; j < seeds.Length; j++)
            {
                if (j == index)
                {
                    continue;
                }
                var normal = seeds[j] - seed;
                if (normal.sqrMagnitude < 0.000001f)
                {
                    continue;
                }
                var middle = (seeds[j] + seed) * 0.5f;
                count = Clip(polygon, count, middle, normal, scratch);
                for (int k = 0; k < count; k++)
                {
                    polygon[k] = scratch[k];
                }
                if (count < 3)
                {
                    return count;
                }
            }
            return count;
        }

        private static int Clip(Vector2[] input, int count, Vector2 middle, Vector2 normal, Vector2[] output)
        {
            int written = 0;
            for (int i = 0; i < count && written < output.Length - 1; i++)
            {
                var a = input[i];
                var b = input[(i + 1) % count];
                float da = Vector2.Dot(a - middle, normal);
                float db = Vector2.Dot(b - middle, normal);
                bool insideA = da <= 0f;
                bool insideB = db <= 0f;
                if (insideA)
                {
                    output[written++] = a;
                }
                if (insideA != insideB)
                {
                    float t = da / (da - db);
                    output[written++] = a + (b - a) * t;
                }
            }
            return written;
        }
    }
}
