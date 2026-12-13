using UnityEngine;

namespace TechDemo
{
    public static class CardMeshes
    {
        public static Mesh Card(float minX, float maxX, float height, float minU, float maxU, float wrap, float upBottom, float upTop)
        {
            return Strip("Card", minX, maxX, 0f, height, 0f, minU, maxU, 0f, 1f, wrap, upBottom, upTop);
        }

        public static Mesh Band(float minX, float maxX, float bottom, float top, float originY, float minU, float maxU, float bottomV, float topV, float wrap, float upBottom, float upTop)
        {
            return Strip("Card Band", minX, maxX, bottom, top, originY, minU, maxU, bottomV, topV, wrap, upBottom, upTop);
        }

        public static Mesh Framed(float pivotU, float width, float height, float minU, float innerMinU, float innerMaxU, float maxU, float topV, float wrap, float upBottom, float upTop)
        {
            topV = Mathf.Max(1f, topV);
            var columns = new float[5];
            var sides = new float[5];
            int count = 0;
            if (minU < innerMinU - 0.001f)
            {
                columns[count] = minU;
                sides[count] = -wrap;
                count++;
            }
            float innerMinX = (innerMinU - pivotU) * width;
            float innerMaxX = (innerMaxU - pivotU) * width;
            float centerX = innerMaxX - innerMinX > 0.04f ? Mathf.Clamp(0f, innerMinX + 0.02f, innerMaxX - 0.02f) : (innerMinX + innerMaxX) * 0.5f;
            columns[count] = innerMinU;
            sides[count] = -wrap;
            count++;
            columns[count] = Mathf.Lerp(innerMinU, innerMaxU, Mathf.InverseLerp(innerMinX, innerMaxX, centerX));
            sides[count] = 0f;
            count++;
            columns[count] = innerMaxU;
            sides[count] = wrap;
            count++;
            if (maxU > innerMaxU + 0.001f)
            {
                columns[count] = maxU;
                sides[count] = wrap;
                count++;
            }
            var vertices = new Vector3[count * 2];
            var normals = new Vector3[count * 2];
            var uvs = new Vector2[count * 2];
            for (int i = 0; i < count; i++)
            {
                float x = (columns[i] - pivotU) * width;
                vertices[i] = new Vector3(x, 0f, 0f);
                vertices[count + i] = new Vector3(x, height * topV, 0f);
                uvs[i] = new Vector2(columns[i], 0f);
                uvs[count + i] = new Vector2(columns[i], topV);
                normals[i] = Bent(sides[i], upBottom);
                normals[count + i] = Bent(sides[i], upTop);
            }
            var triangles = new int[(count - 1) * 6];
            for (int i = 0; i < count - 1; i++)
            {
                int t = i * 6;
                triangles[t] = i;
                triangles[t + 1] = count + i;
                triangles[t + 2] = i + 1;
                triangles[t + 3] = count + i;
                triangles[t + 4] = count + i + 1;
                triangles[t + 5] = i + 1;
            }
            return Finish("Card Framed", vertices, normals, uvs, null, triangles);
        }

        public static Mesh Cell(Mesh source, Vector4 cell)
        {
            var uvs = source.uv;
            for (int i = 0; i < uvs.Length; i++)
            {
                uvs[i] = new Vector2(uvs[i].x * cell.x + cell.z, uvs[i].y * cell.y + cell.w);
            }
            var mesh = new Mesh();
            mesh.name = source.name + " Cell";
            mesh.vertices = source.vertices;
            mesh.normals = source.normals;
            mesh.tangents = source.tangents;
            mesh.uv = uvs;
            mesh.triangles = source.triangles;
            mesh.bounds = source.bounds;
            return mesh;
        }

        public static Mesh Quad(float minX, float maxX, float minY, float maxY, float minU, float maxU, bool addBackFaces)
        {
            int sides = addBackFaces ? 2 : 1;
            var vertices = new Vector3[4 * sides];
            var normals = new Vector3[4 * sides];
            var uvs = new Vector2[4 * sides];
            var triangles = new int[6 * sides];
            for (int side = 0; side < sides; side++)
            {
                int start = side * 4;
                var normal = side == 0 ? Vector3.back : Vector3.forward;
                vertices[start] = new Vector3(minX, minY, 0f);
                vertices[start + 1] = new Vector3(maxX, minY, 0f);
                vertices[start + 2] = new Vector3(minX, maxY, 0f);
                vertices[start + 3] = new Vector3(maxX, maxY, 0f);
                uvs[start] = new Vector2(minU, 0f);
                uvs[start + 1] = new Vector2(maxU, 0f);
                uvs[start + 2] = new Vector2(minU, 1f);
                uvs[start + 3] = new Vector2(maxU, 1f);
                for (int i = 0; i < 4; i++)
                {
                    normals[start + i] = normal;
                }
                int t = side * 6;
                if (side == 0)
                {
                    triangles[t] = start;
                    triangles[t + 1] = start + 2;
                    triangles[t + 2] = start + 1;
                    triangles[t + 3] = start + 2;
                    triangles[t + 4] = start + 3;
                    triangles[t + 5] = start + 1;
                }
                else
                {
                    triangles[t] = start;
                    triangles[t + 1] = start + 1;
                    triangles[t + 2] = start + 2;
                    triangles[t + 3] = start + 2;
                    triangles[t + 4] = start + 1;
                    triangles[t + 5] = start + 3;
                }
            }
            return Finish("Card Body", vertices, normals, uvs, null, triangles);
        }

        public static Mesh Polygon(Vector2[] points, int count, Vector2 center, float pivotX, float height, float aspect, bool addBackFaces)
        {
            int sides = addBackFaces ? 2 : 1;
            int ring = count + 1;
            var vertices = new Vector3[ring * sides];
            var normals = new Vector3[ring * sides];
            var uvs = new Vector2[ring * sides];
            var triangles = new int[count * 3 * sides];
            var hub = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                hub += points[i];
            }
            hub /= count;
            for (int side = 0; side < sides; side++)
            {
                int start = side * ring;
                var normal = side == 0 ? Vector3.back : Vector3.forward;
                Corner(vertices, normals, uvs, start, hub, center, pivotX, height, aspect, normal);
                for (int i = 0; i < count; i++)
                {
                    Corner(vertices, normals, uvs, start + 1 + i, points[i], center, pivotX, height, aspect, normal);
                }
                for (int i = 0; i < count; i++)
                {
                    int t = (side * count + i) * 3;
                    int a = start + 1 + i;
                    int b = start + 1 + (i + 1) % count;
                    triangles[t] = start;
                    triangles[t + 1] = side == 0 ? b : a;
                    triangles[t + 2] = side == 0 ? a : b;
                }
            }
            return Finish("Card Shard", vertices, normals, uvs, null, triangles);
        }

        public static Mesh Blob()
        {
            var vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f)
            };
            var normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            var uvs = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            var colors = new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) };
            var triangles = new[] { 0, 2, 1, 2, 3, 1 };
            return Finish("Card Blob", vertices, normals, uvs, colors, triangles);
        }

        private static Mesh Strip(string meshName, float minX, float maxX, float bottom, float top, float originY, float minU, float maxU, float bottomV, float topV, float wrap, float upBottom, float upTop)
        {
            float centerX = maxX - minX > 0.04f ? Mathf.Clamp(0f, minX + 0.02f, maxX - 0.02f) : (minX + maxX) * 0.5f;
            float centerU = Mathf.Lerp(minU, maxU, Mathf.InverseLerp(minX, maxX, centerX));
            float low = bottom - originY;
            float high = top - originY;
            var vertices = new[]
            {
                new Vector3(minX, low, 0f),
                new Vector3(centerX, low, 0f),
                new Vector3(maxX, low, 0f),
                new Vector3(minX, high, 0f),
                new Vector3(centerX, high, 0f),
                new Vector3(maxX, high, 0f)
            };
            var uvs = new[]
            {
                new Vector2(minU, bottomV),
                new Vector2(centerU, bottomV),
                new Vector2(maxU, bottomV),
                new Vector2(minU, topV),
                new Vector2(centerU, topV),
                new Vector2(maxU, topV)
            };
            var normals = new[]
            {
                Bent(-wrap, upBottom),
                Bent(0f, upBottom),
                Bent(wrap, upBottom),
                Bent(-wrap, upTop),
                Bent(0f, upTop),
                Bent(wrap, upTop)
            };
            var triangles = new[] { 0, 3, 1, 3, 4, 1, 1, 4, 2, 4, 5, 2 };
            return Finish(meshName, vertices, normals, uvs, null, triangles);
        }

        private static void Corner(Vector3[] vertices, Vector3[] normals, Vector2[] uvs, int index, Vector2 point, Vector2 center, float pivotX, float height, float aspect, Vector3 normal)
        {
            vertices[index] = new Vector3((point.x - pivotX) * height - center.x, point.y * height - center.y, 0f);
            normals[index] = normal;
            uvs[index] = new Vector2(point.x / aspect, point.y);
        }

        private static Vector3 Bent(float side, float up)
        {
            return new Vector3(side, up, -1f).normalized;
        }

        private static Mesh Finish(string meshName, Vector3[] vertices, Vector3[] normals, Vector2[] uvs, Color32[] colors, int[] triangles)
        {
            var mesh = new Mesh();
            mesh.name = meshName;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            if (colors != null)
            {
                mesh.colors32 = colors;
            }
            mesh.triangles = triangles;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
