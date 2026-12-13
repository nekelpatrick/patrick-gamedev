using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    internal static class GroundMeshes
    {
        public static Mesh Ground(Vector3 center, float sizeX, float sizeZ, float quad)
        {
            quad = Mathf.Max(1f, quad);
            int cellsX = Mathf.Clamp(Mathf.CeilToInt(sizeX / quad), 1, 96);
            int cellsZ = Mathf.Clamp(Mathf.CeilToInt(sizeZ / quad), 1, 96);
            int sideX = cellsX + 1;
            int sideZ = cellsZ + 1;
            int count = sideX * sideZ;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var tangents = new Vector4[count];
            var uvs = new Vector2[count];
            float stepX = sizeX / cellsX;
            float stepZ = sizeZ / cellsZ;
            float startX = center.x - sizeX * 0.5f;
            float startZ = center.z - sizeZ * 0.5f;
            for (int z = 0; z < sideZ; z++)
            {
                for (int x = 0; x < sideX; x++)
                {
                    int index = z * sideX + x;
                    float wx = startX + x * stepX;
                    float wz = startZ + z * stepZ;
                    vertices[index] = new Vector3(wx, 0f, wz);
                    normals[index] = Vector3.up;
                    tangents[index] = new Vector4(1f, 0f, 0f, -1f);
                    uvs[index] = new Vector2(wx, wz);
                }
            }
            var triangles = new int[cellsX * cellsZ * 6];
            int t = 0;
            for (int z = 0; z < cellsZ; z++)
            {
                for (int x = 0; x < cellsX; x++)
                {
                    int v00 = z * sideX + x;
                    int v10 = v00 + 1;
                    int v01 = v00 + sideX;
                    int v11 = v01 + 1;
                    triangles[t++] = v00;
                    triangles[t++] = v01;
                    triangles[t++] = v10;
                    triangles[t++] = v01;
                    triangles[t++] = v11;
                    triangles[t++] = v10;
                }
            }
            var mesh = new Mesh();
            mesh.name = "RustGround";
            mesh.indexFormat = count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static Mesh Tuft(float uMin, float uMax, string name)
        {
            var mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, 0f),
                new Vector3(0.5f, 0f, 0f),
                new Vector3(-0.5f, 1f, 0f),
                new Vector3(0.5f, 1f, 0f)
            };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.tangents = new[]
            {
                new Vector4(1f, 0f, 0f, 1f),
                new Vector4(1f, 0f, 0f, 1f),
                new Vector4(1f, 0f, 0f, 1f),
                new Vector4(1f, 0f, 0f, 1f)
            };
            mesh.uv = new[]
            {
                new Vector2(uMin, 0f),
                new Vector2(uMax, 0f),
                new Vector2(uMin, 1f),
                new Vector2(uMax, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.bounds = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 0.2f));
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static Mesh Tendrils(MeshBuilder builder, int seed, string name)
        {
            var random = new SeededRandom(seed);
            builder.Begin(1);
            builder.Tile(1f);
            float turn = random.Range(0f, Mathf.PI * 2f);
            int lumps = random.Range(2, 4);
            for (int i = 0; i < lumps; i++)
            {
                float angle = turn + i * Mathf.PI * 2f / lumps + random.Range(-0.4f, 0.4f);
                float reach = i == 0 ? 0f : random.Range(0.14f, 0.26f);
                float width = i == 0 ? random.Range(0.3f, 0.4f) : random.Range(0.17f, 0.26f);
                var center = new Vector3(Mathf.Cos(angle) * reach, -0.04f, Mathf.Sin(angle) * reach);
                BlightShapes.Nodule(builder, center, new Vector3(width, width * random.Range(0.42f, 0.62f), width * random.Range(0.8f, 1f)), seed + 17 * (i + 1), 0.42f, 0.55f, 0);
            }
            int strands = random.Range(2, 5);
            for (int i = 0; i < strands; i++)
            {
                float angle = turn + (i + 0.5f) * Mathf.PI * 2f / strands + random.Range(-0.5f, 0.5f);
                var heading = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                BlightShapes.Strand(builder, random, heading * 0.22f + Vector3.up * 0.06f, heading, random.Range(0.9f, 1.9f), random.Range(0.035f, 0.055f), 5);
            }
            int count = random.Range(1, 3);
            for (int i = 0; i < count; i++)
            {
                float angle = turn + random.Range(0f, Mathf.PI * 2f);
                var heading = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var root = heading * random.Range(0.04f, 0.16f) + Vector3.down * 0.04f;
                float length = i == 0 ? random.Range(0.7f, 1.7f) : random.Range(0.35f, 0.9f);
                float radius = random.Range(0.05f, 0.085f) * (i == 0 ? 1.2f : 1f);
                BlightShapes.Tendril(builder, random, root, heading, length, radius, random.Range(40f, 320f), 6);
            }
            return builder.ToMesh(name);
        }

        public static Mesh Thorns(int seed, string name)
        {
            const int Spikes = 5;
            const int Sides = 5;
            const int Rings = 3;
            int ringVertices = Sides + 1;
            int perSpike = Rings * ringVertices + 1;
            var random = new SeededRandom(seed);
            var vertices = new Vector3[Spikes * perSpike];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[Spikes * ((Rings - 1) * Sides * 6 + Sides * 3)];
            int v = 0;
            int t = 0;
            float turn = random.Range(0f, Mathf.PI * 2f);
            for (int s = 0; s < Spikes; s++)
            {
                bool center = s == 0;
                float azimuth = turn + (s + random.Range(-0.3f, 0.3f)) * Mathf.PI * 2f / (Spikes - 1);
                var outward = new Vector3(Mathf.Cos(azimuth), 0f, Mathf.Sin(azimuth));
                float tilt = center ? random.Range(0.04f, 0.16f) : random.Range(0.3f, 0.7f);
                float height = center ? 1f : random.Range(0.42f, 0.8f);
                float radius = center ? random.Range(0.1f, 0.13f) : height * random.Range(0.1f, 0.14f);
                float bend = random.Range(0.12f, 0.3f);
                var root = outward * (center ? 0f : random.Range(0.05f, 0.15f)) - new Vector3(0f, 0.05f, 0f);
                var axis = Vector3.up * Mathf.Cos(tilt) + outward * Mathf.Sin(tilt);
                int start = v;
                for (int r = 0; r <= Rings; r++)
                {
                    float k = (float)r / Rings;
                    var point = root + axis * (height * k) + outward * (bend * height * k * k);
                    var tangent = (axis * height + outward * (2f * bend * height * k)).normalized;
                    if (r == Rings)
                    {
                        vertices[v] = point;
                        normals[v] = tangent;
                        uvs[v] = new Vector2(0.5f, 1f);
                        v++;
                        break;
                    }
                    var u = Vector3.Cross(tangent, Vector3.forward);
                    if (u.sqrMagnitude < 0.01f)
                    {
                        u = Vector3.Cross(tangent, Vector3.right);
                    }
                    u.Normalize();
                    var w = Vector3.Cross(tangent, u);
                    float ringRadius = radius * Mathf.Pow(1f - k, 0.85f);
                    for (int i = 0; i <= Sides; i++)
                    {
                        float angle = i * Mathf.PI * 2f / Sides;
                        var radial = u * Mathf.Cos(angle) + w * Mathf.Sin(angle);
                        vertices[v] = point + radial * ringRadius;
                        normals[v] = (radial + tangent * 0.3f).normalized;
                        uvs[v] = new Vector2((float)i / Sides, k);
                        v++;
                    }
                }
                int tip = start + Rings * ringVertices;
                for (int r = 0; r < Rings - 1; r++)
                {
                    for (int i = 0; i < Sides; i++)
                    {
                        int a = start + r * ringVertices + i;
                        int c = a + ringVertices;
                        triangles[t++] = a;
                        triangles[t++] = c;
                        triangles[t++] = a + 1;
                        triangles[t++] = a + 1;
                        triangles[t++] = c;
                        triangles[t++] = c + 1;
                    }
                }
                for (int i = 0; i < Sides; i++)
                {
                    int a = start + (Rings - 1) * ringVertices + i;
                    triangles[t++] = a;
                    triangles[t++] = tip;
                    triangles[t++] = a + 1;
                }
            }
            var mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
