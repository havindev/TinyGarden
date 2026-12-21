using System.Collections.Generic;
using UnityEngine;

namespace TinyGarden
{
    internal sealed partial class GardenArt
    {
        Mesh roundedBox;
        Mesh teardrop;
        readonly Dictionary<string, Mesh> moldedCurves = new();

        internal static void DestroyArt(Object asset)
        {
            if (asset == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(asset);
            else
                Object.DestroyImmediate(asset);
        }

        Transform RoundedBox(Transform parent, string name, Vector3 offset, Vector3 scale, Color color)
        {
            var node = Set(name, parent);
            node.localPosition = offset;
            node.localScale = scale;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = roundedBox ??= CreateRoundedBox();
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial = MaterialFor(color);
            return node;
        }

        static Mesh CreateRoundedBox()
        {
            const int steps = 8;
            const int width = steps + 1;
            const float core = .32f;
            var vertices = new Vector3[6 * width * width];
            var normals = new Vector3[vertices.Length];
            var indices = new int[6 * steps * steps * 6];
            Vector3[] faces = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
            int triangle = 0;
            for (int face = 0; face < faces.Length; face++)
            {
                var normal = faces[face];
                var right = Vector3.Cross(Mathf.Abs(normal.y) > .5f ? Vector3.forward : Vector3.up, normal);
                var up = Vector3.Cross(normal, right);
                for (int y = 0; y <= steps; y++)
                for (int x = 0; x <= steps; x++)
                {
                    int i = face * width * width + y * width + x;
                    Vector3 point = normal * .5f + right * (x / (float)steps - .5f) + up * (y / (float)steps - .5f);
                    Vector3 nearest = new(Mathf.Clamp(point.x, -core, core), Mathf.Clamp(point.y, -core, core),
                        Mathf.Clamp(point.z, -core, core));
                    normals[i] = (point - nearest).normalized;
                    vertices[i] = nearest + normals[i] * (.5f - core);
                    if (x == steps || y == steps)
                        continue;
                    indices[triangle++] = i;
                    indices[triangle++] = i + 1;
                    indices[triangle++] = i + width;
                    indices[triangle++] = i + 1;
                    indices[triangle++] = i + width + 1;
                    indices[triangle++] = i + width;
                }
            }

            var mesh = new Mesh { name = "Soft vinyl block", vertices = vertices, normals = normals, triangles = indices };
            mesh.RecalculateBounds();
            return mesh;
        }

        internal void MoldedCurve(Transform parent, string name, Vector3 start, Vector3 bend, Vector3 end,
            float thickness, Color color, int segments)
        {
            if (!moldedCurves.TryGetValue(name, out var mesh))
            {
                const int sides = 12;
                var vertices = new Vector3[(segments + 1) * sides];
                var normals = new Vector3[vertices.Length];
                var triangles = new int[segments * sides * 6];
                Vector3 axis = Vector3.Cross(bend - start, end - bend).normalized;
                for (int i = 0; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    Vector3 a = Vector3.Lerp(start, bend, t);
                    Vector3 b = Vector3.Lerp(bend, end, t);
                    Vector3 center = Vector3.Lerp(a, b, t);
                    Vector3 tangent = (b - a).normalized;
                    Vector3 cross = Vector3.Cross(tangent, axis).normalized;
                    float taper = Mathf.Clamp01(Mathf.Min(t, 1 - t) * segments);
                    float radius = thickness * .5f * Mathf.Max(.01f, taper);
                    for (int side = 0; side < sides; side++)
                    {
                        int vertex = i * sides + side;
                        float angle = side * (Mathf.PI * 2 / sides);
                        var normal = Mathf.Cos(angle) * axis + Mathf.Sin(angle) * cross;
                        vertices[vertex] = center + normal * radius;
                        normals[vertex] = normal;
                        if (i == segments)
                            continue;
                        int nextSide = i * sides + (side + 1) % sides;
                        int triangle = vertex * 6;
                        triangles[triangle] = vertex;
                        triangles[triangle + 1] = nextSide;
                        triangles[triangle + 2] = vertex + sides;
                        triangles[triangle + 3] = nextSide;
                        triangles[triangle + 4] = nextSide + sides;
                        triangles[triangle + 5] = vertex + sides;
                    }
                }
                mesh = new Mesh { name = name, vertices = vertices, normals = normals, triangles = triangles };
                mesh.RecalculateBounds();
                moldedCurves.Add(name, mesh);
            }
            var node = Set(name, parent);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial = MaterialFor(color);
        }

        internal Transform FertilizerModel(Transform parent) => FertilizerPouch(parent, Hex(0xD98957), Hex(0xAA5A38));
        internal Transform BoostModel(Transform parent) => FertilizerPouch(parent, Hex(0xE7B83F), Hex(0x8261AC));

        Transform FertilizerPouch(Transform parent, Color clay, Color seam)
        {
            var pouch = Set("Vinyl fertilizer pouch", parent);
            Shape(PrimitiveType.Cube, pouch, "Pouch", new(0, .049f, 0), new(.081f, .096f, .048f), clay);
            Shape(PrimitiveType.Cube, pouch, "Sealed edge", new(0, .093f, 0), new(.073f, .016f, .035f), seam);
            Shape(PrimitiveType.Cube, pouch, "Label", new(0, .049f, -.024f), new(.056f, .043f, .009f), Hex(0xFFF2D6));
            Shape(PrimitiveType.Sphere, pouch, "Leaf emblem", new(0, .049f, -.030f), new(.017f, .025f, .007f),
                Hex(0x62905F)).localRotation = Quaternion.Euler(0, 0, -33);
            return pouch;
        }

        internal Transform CoinModel(Transform parent)
        {
            var coin = Set("Vinyl coin", parent);
            var rim = Shape(PrimitiveType.Cylinder, coin, "Amber rim", new(0, .06f, 0), new(.108f, .012f, .108f), Hex(0xD9912C));
            rim.localRotation = Quaternion.Euler(90, 0, 0);
            var face = Shape(PrimitiveType.Cylinder, coin, "Honey face", new(0, .06f, -.013f), new(.087f, .003f, .087f), Hex(0xFFD162));
            face.localRotation = rim.localRotation;
            Shape(PrimitiveType.Sphere, coin, "Leaf stamp", new(0, .06f, -.018f), new(.03f, .047f, .006f), Hex(0xFFE898))
                .localRotation = Quaternion.Euler(0, 0, -28);
            return coin;
        }

        internal Transform WaterModel(Transform parent)
        {
            var drop = Set("Vinyl water drop", parent);
            var body = Shape(PrimitiveType.Sphere, drop, "Water", new(0, .06f, 0), new(.089f, .12f, .065f), Hex(0x50ACE8));
            var filter = body.GetComponent<MeshFilter>();
            if (teardrop == null)
            {
                teardrop = Object.Instantiate(filter.sharedMesh);
                teardrop.name = "Soft vinyl drop";
                var vertices = teardrop.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    float y = vertices[i].y;
                    float width = 1f - .43f * (y + .5f);
                    vertices[i] = new Vector3(vertices[i].x * width, y + .27f * Mathf.Max(0, y),
                        vertices[i].z * width);
                }
                teardrop.vertices = vertices;
                teardrop.RecalculateNormals();
                teardrop.RecalculateBounds();
            }
            filter.sharedMesh = teardrop;
            Shape(PrimitiveType.Sphere, drop, "Glint", new(-.017f, .070f, -.022f), new(.010f, .023f, .004f), Hex(0xD3F6FF))
                .localRotation = Quaternion.Euler(0, 0, -23);
            return drop;
        }
    }
}
