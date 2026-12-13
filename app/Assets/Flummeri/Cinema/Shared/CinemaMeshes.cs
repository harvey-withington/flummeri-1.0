using System.Collections.Generic;
using UnityEngine;

namespace Flummeri.Cinema.Shared
{
    /// <summary>Simple meshes environments are built from, with the uvs their shaders expect.</summary>
    public static class CinemaMeshes
    {
        /// <summary>
        /// A flat ring in the XZ plane round the origin: uv.x goes once round
        /// (0 to 1, from +Z towards +X), uv.y from the inner edge (0) to the outer (1).
        /// </summary>
        public static Mesh Ring(float inner, float outer, int segments, int bands)
        {
            var columns = segments + 1;
            var vertices = new Vector3[columns * (bands + 1)];
            var uvs = new Vector2[vertices.Length];
            for (var band = 0; band <= bands; band++)
            {
                var across = (float)band / bands;
                var radius = Mathf.Lerp(inner, outer, across);
                for (var i = 0; i <= segments; i++)
                {
                    var round = (float)i / segments;
                    var angle = round * Mathf.PI * 2f;
                    vertices[band * columns + i] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                    uvs[band * columns + i] = new Vector2(round, across);
                }
            }

            return Build("Ring", vertices, uvs, Grid(segments, bands));
        }

        /// <summary>A disc in the XY plane facing -Z (towards a viewer it's turned to face), uv.x its centre (0) to edge (1).</summary>
        public static Mesh Disc(float radius, int segments)
        {
            var vertices = new Vector3[segments + 2];
            var uvs = new Vector2[vertices.Length];
            vertices[0] = Vector3.zero;
            uvs[0] = Vector2.zero;
            for (var i = 0; i <= segments; i++)
            {
                var angle = (float)i / segments * Mathf.PI * 2f;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                uvs[i + 1] = new Vector2(1f, (float)i / segments);
            }

            var triangles = new int[segments * 3];
            for (var i = 0; i < segments; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 2;
                triangles[i * 3 + 2] = i + 1;
            }

            return Build("Disc", vertices, uvs, triangles);
        }

        /// <summary>A square of side <paramref name="size"/> in the XY plane, uv 0 to 1 across it.</summary>
        public static Mesh Square(float size)
        {
            var h = size / 2f;
            return Build(
                "Square",
                new[] { new Vector3(-h, -h, 0f), new Vector3(-h, h, 0f), new Vector3(h, h, 0f), new Vector3(h, -h, 0f) },
                new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
                new[] { 0, 1, 2, 0, 2, 3 });
        }

        /// <summary>A round tube of <paramref name="radius"/> along <paramref name="path"/>, with normals for lighting.</summary>
        public static Mesh Tube(IReadOnlyList<Vector3> path, float radius, int sides = 8)
        {
            var vertices = new Vector3[path.Count * (sides + 1)];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var side = Vector3.zero;
            for (var i = 0; i < path.Count; i++)
            {
                var tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                // Carry the ring's orientation along the path, so the tube doesn't twist.
                side = i == 0 ? Perpendicular(tangent) : Vector3.ProjectOnPlane(side, tangent).normalized;
                var up = Vector3.Cross(tangent, side);
                for (var s = 0; s <= sides; s++)
                {
                    var angle = (float)s / sides * Mathf.PI * 2f;
                    var normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    var index = i * (sides + 1) + s;
                    vertices[index] = path[i] + normal * radius;
                    normals[index] = normal;
                    uvs[index] = new Vector2((float)s / sides, (float)i / (path.Count - 1));
                }
            }

            var mesh = Build("Tube", vertices, uvs, Grid(sides, path.Count - 1));
            mesh.normals = normals;
            return mesh;
        }

        private static Vector3 Perpendicular(Vector3 direction)
        {
            var other = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            return Vector3.Cross(direction, other).normalized;
        }

        // Two triangles per cell of a (columns x rows) grid of vertices laid out row by row.
        private static int[] Grid(int columns, int rows)
        {
            var triangles = new int[columns * rows * 6];
            var t = 0;
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var a = row * (columns + 1) + column;
                    var b = a + columns + 1;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b + 1;
                }
            }

            return triangles;
        }

        private static Mesh Build(string name, Vector3[] vertices, Vector2[] uvs, int[] triangles)
        {
            var mesh = new Mesh { name = name, vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
