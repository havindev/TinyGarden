using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyGarden
{
    internal sealed partial class GardenArt
    {
        static readonly Color[] PlanterColors = { Hex(0xD56D40), Hex(0x88A86C), Hex(0xF6BB48), Hex(0x73ADDD), Hex(0xAA76BD), Hex(0xEEA17B), Hex(0x4B588E), Hex(0xA9CFFF), Hex(0xF88EA9), Hex(0x7769BB) };
        static readonly Color[] Petals = { Hex(0xFFD039), Hex(0xEB8FA4), Hex(0xAA8BC9), Hex(0x829BE2), Hex(0xE87B86), Hex(0x7854A9), Hex(0xEE8D3D), Hex(0xF4F0FE), Hex(0xF35F9C), Hex(0xD3C9FA) };
        readonly Shader shader;
        readonly Dictionary<(Color color, float smoothness), Material> materials = new();
        readonly Dictionary<int, AudioClip> clips = new();
        Mesh planterMesh;

        internal GardenArt(Shader shader) => this.shader = shader;

        internal Transform Set(string name, Transform parent)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }

        internal Transform Pot(Transform parent, int index)
        {
            var pot = Set("Vinyl planter", parent);
            Color body = index == 2 ? Hex(0xF2D6A5) : PlanterColors[index];
            Color glaze = index == 2 ? Hex(0xD79937) : Color.Lerp(PlanterColors[index], Color.white, .13f);
            Shape(PrimitiveType.Sphere, pot, "Glazed saucer", new Vector3(0, .012f, 0),
                new Vector3(.183f, .027f, .183f), Color.Lerp(body, Hex(0x815745), .30f));

            if (index == 7) glaze = Hex(0xF3F6FF);
            if (index == 8) glaze = Hex(0xE54C76);
            if (index == 9) glaze = Hex(0xD7CCFF);
            if (index == 5)
                glaze = Hex(0xF5DABE);
            else if (index == 6)
                glaze = Hex(0x7082B2);

            var pottery = Set("Rounded ceramic shell", pot).gameObject;
            pottery.AddComponent<MeshFilter>().sharedMesh = planterMesh ??= CreatePlanterMesh();
            pottery.AddComponent<MeshRenderer>().sharedMaterials = new[] { MaterialFor(body), MaterialFor(glaze) };
            var soil = Shape(PrimitiveType.Cylinder, pot, "Soil", new Vector3(0, .143f, 0),
                new Vector3(.148f, .002f, .148f), Hex(0x5B4436));
            soil.GetComponent<Renderer>().sharedMaterial = MaterialFor(Hex(0x5B4436), .18f);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 2.4f;
                float distance = .038f + .006f * (i % 5);
                Shape(PrimitiveType.Sphere, pot, "Soil detail",
                    new Vector3(Mathf.Cos(angle) * distance, .145f, Mathf.Sin(angle) * distance),
                    new Vector3(.009f, .003f, .006f), Hex(i % 2 == 0 ? 0x795744 : 0x665041));
            }
            if (index >= 5)
            {
                for (int i = 0; i < 5; i++)
                {
                    float angle = i * Mathf.PI * 2 / 5;
                    var accent = Shape(index == 6 ? PrimitiveType.Cube : PrimitiveType.Sphere,
                        pot, "Ceramic detail", new Vector3(Mathf.Sin(angle) * .012f,
                            .082f + Mathf.Cos(angle) * .012f, -.075f),
                        new Vector3(.014f, .011f, .006f), Hex(0xF7DEA9));
                    accent.localRotation = Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg);
                }
                return pot;
            }

            if (index >= 7)
            {
                int details = index == 8 ? 7 : 5;
                for (int i = 0; i < details; i++)
                {
                    float angle = i * Mathf.PI * 2 / details;
                    var charm = Shape(PrimitiveType.Sphere, pot, "Glaze detail",
                        new Vector3(Mathf.Sin(angle) * .077f, .093f, Mathf.Cos(angle) * .077f),
                        index == 7 ? new Vector3(.028f, .015f, .011f) : new Vector3(.018f, .019f, .010f), glaze);
                    charm.localRotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0);
                }
            }
            Color stamp = index == 2 ? Hex(0xA66B31) : Hex(0xFFF0CB);
            Leaf(pot, new Vector3(-.009f, .083f, -.076f), -.7f, .023f, stamp);
            Leaf(pot, new Vector3(.009f, .083f, -.076f), .7f, .025f, stamp);
            Shape(PrimitiveType.Sphere, pot, "Stamp stem", new Vector3(0, .071f, -.076f),
                new Vector3(.005f, .014f, .005f), stamp);
            return pot;
        }

        static Mesh CreatePlanterMesh()
        {
            const int sides = 48;
            var profile = new[]
            {
                new Vector2(.048f, .016f), new Vector2(.057f, .019f),
                new Vector2(.064f, .032f), new Vector2(.068f, .051f),
                new Vector2(.074f, .082f), new Vector2(.079f, .111f),
                new Vector2(.081f, .127f), new Vector2(.087f, .131f),
                new Vector2(.092f, .139f), new Vector2(.092f, .150f),
                new Vector2(.087f, .158f), new Vector2(.081f, .161f),
                new Vector2(.076f, .158f), new Vector2(.073f, .150f),
                new Vector2(.070f, .137f), new Vector2(.053f, .032f)
            };
            var vertices = new Vector3[sides * profile.Length];
            var body = new List<int>();
            var rim = new List<int>();

            for (int ring = 0; ring < profile.Length; ring++)
            for (int side = 0; side < sides; side++)
            {
                float angle = side * Mathf.PI * 2 / sides;
                Vector2 point = profile[ring];
                int current = ring * sides + side;
                vertices[current] = new Vector3(Mathf.Cos(angle) * point.x, point.y, Mathf.Sin(angle) * point.x);
                if (ring + 1 == profile.Length)
                    continue;

                int adjacent = ring * sides + (side + 1) % sides;
                var triangles = ring >= 6 ? rim : body;
                triangles.Add(current);
                triangles.Add(current + sides);
                triangles.Add(adjacent);
                triangles.Add(adjacent);
                triangles.Add(current + sides);
                triangles.Add(adjacent + sides);
            }

            var mesh = new Mesh { name = "Vinyl planter shell", vertices = vertices, subMeshCount = 2 };
            mesh.SetTriangles(body, 0);
            mesh.SetTriangles(rim, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        internal Transform Seed(Transform parent)
        {
            return Shape(PrimitiveType.Sphere, parent, "Seed", new Vector3(0, .172f, 0),
                new Vector3(.027f, .022f, .018f), Hex(0xCC8F51));
        }

        internal Transform Plant(Transform parent, int variety, bool bloom)
        {
            var plant = Set(bloom ? "Flower" : "Sprout", parent);
            plant.localPosition = new Vector3(0, .161f, 0);
            float height = bloom ? .225f : .095f;
            Shape(PrimitiveType.Sphere, plant, "Stem", Vector3.up * (height * .5f),
                new Vector3(.026f, height + .022f, .026f), Hex(0x5E8F50));
            Leaf(plant, new Vector3(-.04f, height * .34f, 0), -.92f, .105f, Hex(0x87AB5E));
            Leaf(plant, new Vector3(.041f, height * .52f, .003f), 1f, .11f, Hex(0x719D58));

            if (!bloom)
            {
                Leaf(plant, new Vector3(-.018f, height, 0), -.85f, .054f, Hex(0xA2BC87));
                Leaf(plant, new Vector3(.018f, height, 0), .85f, .055f, Hex(0x89AC62));
                return plant;
            }

            var blossom = Set("Blossom", plant);
            blossom.localPosition = new Vector3(0, height, -.01f);
            blossom.localRotation = Quaternion.Euler(-11, 0, 0);
            if (variety == 2)
            {
                for (int row = 0; row < 5; row++)
                for (int side = 0; side < 2; side++)
                {
                    var floret = Shape(PrimitiveType.Sphere, blossom, "Lavender floret",
                        new Vector3((side == 0 ? -1 : 1) * (.023f - row * .003f), (row - 2) * .025f, -.013f),
                        new Vector3(.048f - row * .004f, .03f, .033f), Petals[variety]);
                    floret.localRotation = Quaternion.Euler(0, 0, side == 0 ? 28 : -28);
                }
                return plant;
            }

            if (variety == 3 || variety == 7)
            {
                for (int i = -1; i <= 1; i++)
                {
                    var bell = Set("Bluebell", blossom);
                    bell.localPosition = new Vector3(i * .043f, .031f - Mathf.Abs(i) * .024f, -.008f);
                    bell.localRotation = Quaternion.Euler(12, 0, i * 20);
                    Shape(PrimitiveType.Sphere, bell, "Bell cup", Vector3.zero,
                        new Vector3(.042f, .061f, .040f), Petals[variety]);
                    Shape(PrimitiveType.Sphere, bell, "Flared rim", Vector3.down * .025f,
                        new Vector3(.051f, .017f, .044f), variety == 7 ? Hex(0xE1EDD5) : Hex(0xAFBAF2));
                }
                return plant;
            }

            int count = variety switch { 0 => 9, 4 => 6, 5 => 5, 6 => 14, 8 => 11, 9 => 5, _ => 8 };
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2 / count;
                var petal = Shape(PrimitiveType.Sphere, blossom, "Petal",
                    new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), .03f) * (.068f + .004f * Mathf.Sin(i * 2)),
                    new Vector3(variety == 0 ? .057f : .069f, .088f, .034f),
                    Color.Lerp(Petals[variety], Hex(0xFFF0A6), variety == 5 && i >= 2 ? .55f : (i % 3) * .09f));
                petal.localRotation = Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg);
            }

            if (variety == 6 || variety == 8)
            {
                for (int i = 0; i < 10; i++)
                {
                    float angle = (i + .5f) * Mathf.PI / 5;
                    var inner = Shape(PrimitiveType.Sphere, blossom, "Inner petal",
                        new Vector3(Mathf.Sin(angle) * .042f, Mathf.Cos(angle) * .042f, -.013f),
                        new Vector3(.037f, .048f, .017f), variety == 8 ? Hex(0xFFA3C7) : Hex(0xFFAE42));
                    inner.localRotation = Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg);
                }
            }
            Color center = variety == 0 ? Hex(0x85502E) : Hex(0xE5AA4C);
            Shape(PrimitiveType.Sphere, blossom, "Flower center", new Vector3(0, 0, -.022f),
                new Vector3(.094f, .094f, .054f), center);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f;
                float r = .032f * Mathf.Sqrt(i / 9f);
                Shape(PrimitiveType.Sphere, blossom, "Pollen", new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -.042f + r * .18f),
                    Vector3.one * .009f, Color.Lerp(center, Hex(0xFFF0A6), .18f));
            }
            return plant;
        }

        void Leaf(Transform parent, Vector3 position, float angle, float size, Color color)
        {
            var leaf = Shape(PrimitiveType.Sphere, parent, "Leaf", position,
                new Vector3(size * .57f, size, size * .29f), color);
            leaf.localRotation = Quaternion.Euler(16, 0, -angle * Mathf.Rad2Deg);
        }

        internal Transform Shape(PrimitiveType type, Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            if (type == PrimitiveType.Cube)
                return RoundedBox(parent, name, position, scale, color);
            var item = GameObject.CreatePrimitive(type);
            if (!Application.isPlaying)
                Object.DestroyImmediate(item.GetComponent<Collider>());
            else
                Object.Destroy(item.GetComponent<Collider>());
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
            return item.transform;
        }

        Material MaterialFor(Color color, float smoothness = .62f)
        {
            if (!materials.TryGetValue((color, smoothness), out Material material))
            {
                material = new Material(shader) { color = color };
                material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
                materials.Add((color, smoothness), material);
            }
            return material;
        }

        internal void Decoration(Transform parent, int kind)
        {
            Color clay = Hex(0xC57950);
            Color honey = Hex(0xF2C567);
            Color wood = Hex(0x875A42);
            Color forest = Hex(0x345B46);
            Shape(PrimitiveType.Cylinder, parent, "Decor base", new Vector3(0, .009f, 0),
                new Vector3(.16f, .01f, .13f), kind == 1 ? wood : forest);
            switch (kind)
            {
                case 0:
                    Shape(PrimitiveType.Cube, parent, "Sign post", new Vector3(0, .069f, 0), new Vector3(.022f, .136f, .021f), wood);
                    Shape(PrimitiveType.Cube, parent, "Painted sign", new Vector3(0, .145f, 0), new Vector3(.16f, .066f, .016f), honey);
                    Shape(PrimitiveType.Sphere, parent, "Pressed leaf", new Vector3(0, .148f, -.012f), new Vector3(.039f, .022f, .011f), forest);
                    break;
                case 1:
                    Shape(PrimitiveType.Sphere, parent, "Cat body", new Vector3(0, .064f, 0), new Vector3(.095f, .10f, .086f), clay);
                    Shape(PrimitiveType.Sphere, parent, "Cat face", new Vector3(0, .132f, -.014f), new Vector3(.093f, .071f, .07f), clay);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var ear = Shape(PrimitiveType.Cube, parent, "Cat ear", new Vector3(side * .031f, .167f, -.014f),
                            new Vector3(.027f, .032f, .03f), clay);
                        ear.localRotation = Quaternion.Euler(0, 0, side * 30f);
                        Shape(PrimitiveType.Sphere, parent, "Cat eye", new Vector3(side * .019f, .137f, -.045f),
                            Vector3.one * .009f, wood);
                    }
                    break;
                case 3:
                    Shape(PrimitiveType.Capsule, parent, "Mushroom stem", new(0, .055f, 0), new(.064f, .046f, .063f), Hex(0xFFF0C9));
                    Shape(PrimitiveType.Sphere, parent, "Berry mushroom cap", new(0, .107f, 0), new(.158f, .07f, .144f), Hex(0xCD654F));
                    for (int i = 0; i < 5; i++)
                    {
                        float angle = i * Mathf.PI * .4f;
                        Shape(PrimitiveType.Sphere, parent, "Cream spot", new(Mathf.Sin(angle) * .044f, .134f,
                            Mathf.Cos(angle) * .041f), new(.023f, .008f, .025f), Hex(0xFFF0C9));
                    }
                    break;
                case 4:
                    Shape(PrimitiveType.Cylinder, parent, "Bath pedestal", new(0, .072f, 0), new(.067f, .06f, .067f), Hex(0x9BBAD2));
                    Shape(PrimitiveType.Sphere, parent, "Rounded basin", new(0, .128f, 0), new(.158f, .041f, .149f), Hex(0xD1E8F5));
                    Shape(PrimitiveType.Sphere, parent, "Water", new(0, .149f, 0), new(.116f, .008f, .105f), Hex(0x5AB6DC));
                    Shape(PrimitiveType.Sphere, parent, "Songbird", new(.054f, .158f, 0), new(.035f, .04f, .037f), honey);
                    break;
                default:
                    Shape(PrimitiveType.Cube, parent, "Lantern shade", new Vector3(0, .084f, 0), new Vector3(.079f, .11f, .079f), honey);
                    Shape(PrimitiveType.Cube, parent, "Lantern roof", new Vector3(0, .147f, 0), new Vector3(.099f, .021f, .099f), forest);
                    for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        Shape(PrimitiveType.Cube, parent, "Lantern frame", new Vector3(x * .041f, .088f, z * .041f),
                            new Vector3(.01f, .109f, .01f), forest);
                    break;
            }
        }

        internal Transform Reticle(Transform parent)
        {
            var ring = Set("Placement ring", parent);
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI / 12;
                Shape(PrimitiveType.Sphere, ring, "Ring dot",
                    new Vector3(Mathf.Cos(angle) * .115f, .003f, Mathf.Sin(angle) * .115f),
                    new Vector3(.017f, .005f, .017f), Hex(0xA9C978));
            }
            return ring;
        }

        internal enum Effect { Placement, Seeds, Water, Fertilizer, Harvest }

        internal IEnumerator PlayEffect(Transform parent, Effect effect, Vector3? toolTip = null)
        {
            var root = Set(effect + " VFX", parent);
            Vector3 waterSource = toolTip.HasValue ? parent.InverseTransformPoint(toolTip.Value) :
                new Vector3(-.15f, .43f, -.032f);
            bool ring = effect == Effect.Placement || effect == Effect.Seeds;
            bool water = effect == Effect.Water;
            bool fertilizer = effect == Effect.Fertilizer;
            bool harvest = effect == Effect.Harvest;
            int count = ring ? 18 : water ? 20 : 16;
            float duration = harvest ? .96f : water ? .82f : .61f;
            Color light = water ? Hex(0xAFE9FF) : harvest ? Hex(0xFFDF79) :
                effect == Effect.Seeds ? Hex(0xFFE1A2) : Hex(0xE4C598);
            Color accent = water ? Hex(0x54A9E1) : harvest ? Hex(0xF6A665) :
                effect == Effect.Seeds ? Hex(0xD4A273) : Hex(0xA46744);
            var particles = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                bool diamond = harvest && i % 3 == 0;
                particles[i] = Shape(diamond ? PrimitiveType.Cube : PrimitiveType.Sphere, root,
                    water ? "Water drop" : diamond ? "Sparkle" : "Particle",
                    Vector3.zero, Vector3.zero, i % 3 == 0 ? light : accent);
            }

            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                if (root == null)
                    yield break;
                for (int i = 0; i < count; i++)
                {
                    float delay = water ? (i % 10) * .025f : (i % 4) * .035f;
                    float t = Mathf.Clamp01((elapsed - delay) / (duration - delay));
                    float angle = i * (ring ? 2 * Mathf.PI / count : 2.399963f);
                    Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    Vector3 size;
                    Vector3 point;
                    if (ring)
                    {
                        bool ground = effect == Effect.Placement;
                        float radius = ground ? Mathf.Lerp(.09f, .225f, t) : Mathf.Lerp(.02f, .082f, t);
                        point = direction * radius;
                        point.y = (ground ? .014f : .154f) + Mathf.Sin(Mathf.PI * t) * (ground ? .046f : .035f);
                        size = new Vector3(.027f, .014f, .027f) * (1 - t);
                    }
                    else if (water)
                    {
                        if (i < 12)
                        {
                            point = Vector3.Lerp(waterSource,
                                direction * .045f + Vector3.up * .16f, t);
                            point.y += .07f * Mathf.Sin(Mathf.PI * t);
                            size = new Vector3(.016f, .041f, .016f);
                        }
                        else
                        {
                            t = Mathf.Clamp01((elapsed - .30f - delay) / (.82f - .30f - delay));
                            point = direction * Mathf.Lerp(.025f, .103f, t);
                            point.y = .158f + .061f * Mathf.Sin(Mathf.PI * t);
                            size = Vector3.one * .024f;
                        }
                        size *= Mathf.Sin(Mathf.PI * t);
                    }
                    else if (fertilizer)
                    {
                        float fall = Mathf.Clamp01((elapsed - i * .021f) / .24f);
                        point = Vector3.Lerp(waterSource, direction * .051f + Vector3.up * .158f, fall * fall);
                        size = Vector3.one * .014f * Mathf.Sin(Mathf.PI * fall);
                    }
                    else
                    {
                        point = direction * Mathf.Lerp(.046f, harvest ? .26f : .16f, t);
                        point.y = (harvest ? .395f : .235f) + .22f * Mathf.Sin(Mathf.PI * t * .8f);
                        size = Vector3.one * (i % 3 == 0 ? .041f : .025f) * Mathf.Sin(Mathf.PI * t);
                    }

                    particles[i].localPosition = point;
                    particles[i].localRotation = Quaternion.Euler(t * 145, i * 29, 45 + t * 150);
                    particles[i].localScale = elapsed <= delay ? Vector3.zero : size;
                }
                yield return null;
            }
            if (root != null)
                Object.Destroy(root.gameObject);
        }

        internal void Chime(AudioSource source, int note)
        {
            if (clips.TryGetValue(note, out AudioClip existing))
            {
                source.PlayOneShot(existing);
                return;
            }

            const int rate = 24000;
            const int length = 6500;
            var samples = new float[length];
            float hz = 330 * Mathf.Pow(2, note / 12f);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                samples[i] = Mathf.Sin(t * 2 * Mathf.PI * hz) * Mathf.Exp(-t * 16) * Mathf.Min(1, t * 180) * .24f;
            }
            var clip = AudioClip.Create("Garden chime", length, 1, rate, false);
            clip.SetData(samples, 0);
            clips.Add(note, clip);
            source.PlayOneShot(clip);
        }

        internal void Dispose()
        {
            DestroyArt(planterMesh);
            DestroyArt(roundedBox);
            DestroyArt(teardrop);
            foreach (var curve in moldedCurves.Values)
                DestroyArt(curve);
            foreach (var material in materials.Values)
                DestroyArt(material);
            foreach (var clip in clips.Values)
                Object.Destroy(clip);
        }

        internal static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
