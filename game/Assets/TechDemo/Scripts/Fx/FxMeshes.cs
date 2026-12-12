using UnityEngine;

namespace TechDemo
{
    internal static class FxMeshes
    {
        private const int CrescentRows = 3;

        public static Mesh Crescent(string name, int segments, float arcDegrees, float radius, float thickness, Vector3 center, Color inner, Color core, Color edge)
        {
            var columns = segments + 1;
            var vertices = new Vector3[columns * CrescentRows];
            var normals = new Vector3[vertices.Length];
            var colors = new Color[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[segments * (CrescentRows - 1) * 6];
            var half = arcDegrees * 0.5f * Mathf.Deg2Rad;
            var innerLinear = Linear(inner);
            var coreLinear = Linear(core);
            var edgeLinear = Linear(edge);
            for (var i = 0; i < columns; i++)
            {
                var t = (float)i / segments;
                var angle = Mathf.Lerp(-half, half, t);
                var direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                var width = thickness * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f))), 0.8f);
                var baseIndex = i * CrescentRows;
                vertices[baseIndex] = center + direction * (radius - width);
                vertices[baseIndex + 1] = center + direction * (radius - width * 0.4f);
                vertices[baseIndex + 2] = center + direction * radius;
                colors[baseIndex] = innerLinear;
                colors[baseIndex + 1] = coreLinear;
                colors[baseIndex + 2] = edgeLinear;
                uvs[baseIndex] = new Vector2(t, 0f);
                uvs[baseIndex + 1] = new Vector2(t, 0.6f);
                uvs[baseIndex + 2] = new Vector2(t, 1f);
                normals[baseIndex] = Vector3.up;
                normals[baseIndex + 1] = Vector3.up;
                normals[baseIndex + 2] = Vector3.up;
            }

            var tri = 0;
            for (var i = 0; i < segments; i++)
            {
                for (var row = 0; row < CrescentRows - 1; row++)
                {
                    var a = i * CrescentRows + row;
                    var b = a + 1;
                    var c = a + CrescentRows;
                    var d = c + 1;
                    triangles[tri++] = a;
                    triangles[tri++] = b;
                    triangles[tri++] = c;
                    triangles[tri++] = b;
                    triangles[tri++] = d;
                    triangles[tri++] = c;
                }
            }

            return Build(name, vertices, normals, colors, uvs, triangles);
        }

        public static Mesh Column(string name, int segments)
        {
            var heights = new[] { 0f, 0.1f, 0.55f, 1f };
            var alphas = new[] { 0.55f, 1f, 0.7f, 0f };
            var columns = segments + 1;
            var rings = heights.Length;
            var vertices = new Vector3[columns * rings];
            var normals = new Vector3[vertices.Length];
            var colors = new Color[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[segments * (rings - 1) * 6];
            for (var i = 0; i < columns; i++)
            {
                var t = (float)i / segments;
                var angle = t * Mathf.PI * 2f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                for (var ring = 0; ring < rings; ring++)
                {
                    var index = i * rings + ring;
                    vertices[index] = direction + Vector3.up * heights[ring];
                    normals[index] = direction;
                    colors[index] = new Color(1f, 1f, 1f, alphas[ring]);
                    uvs[index] = new Vector2(t * 2f, heights[ring]);
                }
            }

            var tri = 0;
            for (var i = 0; i < segments; i++)
            {
                for (var ring = 0; ring < rings - 1; ring++)
                {
                    var a = i * rings + ring;
                    var b = a + 1;
                    var c = a + rings;
                    var d = c + 1;
                    triangles[tri++] = a;
                    triangles[tri++] = b;
                    triangles[tri++] = c;
                    triangles[tri++] = b;
                    triangles[tri++] = d;
                    triangles[tri++] = c;
                }
            }

            return Build(name, vertices, normals, colors, uvs, triangles);
        }

        public static Color Linear(Color color)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        }

        private static Mesh Build(string name, Vector3[] vertices, Vector3[] normals, Color[] colors, Vector2[] uvs, int[] triangles)
        {
            var mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            mesh.MarkDynamic();
            return mesh;
        }
    }
}
