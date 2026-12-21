using System;
using System.IO;
using System.Reflection;
using System.Linq;
using TinyGarden;
using UnityEditor;
using UnityEngine;

internal static class TinyGardenVinylIcons
{
    const int Cell = 256;
    const int PreviewLayer = 30;
    const string Folder = "Assets/TinyGarden/Resources/TinyGarden/";

    [MenuItem("Tiny Garden/Bake Vinyl Item Icons")]
    public static void Bake()
    {
        var type = typeof(GardenScreen).Assembly.GetType("TinyGarden.GardenArt", true);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var art = Activator.CreateInstance(type, flags, null,
            new object[] { Shader.Find("Universal Render Pipeline/Lit") }, null);
        var stage = new GameObject("Vinyl icon preview") { hideFlags = HideFlags.HideAndDontSave };
        var camera = CameraAt(stage.transform);
        LightAt(stage.transform, "Key", new Vector3(28, -155, 0), 1.5f, new Color(1f, .92f, .77f));
        LightAt(stage.transform, "Fill", new Vector3(38, 134, 0), .78f, new Color(.73f, .87f, 1f));
        var target = new RenderTexture(Cell, Cell, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;
        try
        {
            BakeSheet("ShopIcons", 5, 2, (column, row) => Product(type, art, stage.transform, column, row == 1));
            BakeSheet("ShopCollection", 5, 2, (column, row) => Product(type, art, stage.transform, 5 + column, row == 1));
            var decorate = type.GetMethod("Decoration", flags);
            for (int i = 0; i < 5; i++)
            {
                int kind = i;
                BakeSheet("DecorIcon" + kind, 1, 1, (x, y) =>
                {
                    var item = new GameObject("Decor icon").transform;
                    item.SetParent(stage.transform, false);
                    decorate.Invoke(art, new object[] { item, kind });
                    return item;
                });
            }
            string[] models = { "FertilizerModel", "BoostModel", "WaterModel", "CoinModel" };
            for (int i = 0; i < models.Length; i++)
            {
                string method = models[i];
                BakeSheet(method.Replace("Model", "Icon"), 1, 1,
                    (x, y) => (Transform)type.GetMethod(method, flags).Invoke(art, new object[] { stage.transform }));
            }

            void BakeSheet(string name, int columns, int rows, Func<int, int, Transform> model)
            {
                var sheet = new Texture2D(Cell * columns, Cell * rows, TextureFormat.RGBA32, false);
                var cell = new Texture2D(Cell, Cell, TextureFormat.RGBA32, false);
                var previous = RenderTexture.active;
                try
                {
                    for (int row = 0; row < rows; row++)
                    for (int column = 0; column < columns; column++)
                    {
                        var item = model(column, row);
                        try
                        {
                            foreach (var child in item.GetComponentsInChildren<Transform>())
                                child.gameObject.layer = PreviewLayer;
                            var bounds = item.GetComponentsInChildren<Renderer>().Select(part => part.bounds)
                                .Aggregate((a, b) => { a.Encapsulate(b); return a; });
                            camera.transform.position = bounds.center + new Vector3(-.42f, .31f, -.93f);
                            camera.transform.LookAt(bounds.center);
                            camera.orthographicSize = Mathf.Max(bounds.size.y, bounds.size.x) * .66f;
                            camera.Render();
                            RenderTexture.active = target;
                            cell.ReadPixels(new Rect(0, 0, Cell, Cell), 0, 0);
                            sheet.SetPixels(column * Cell, (rows - 1 - row) * Cell, Cell, Cell, cell.GetPixels());
                        }
                        finally { UnityEngine.Object.DestroyImmediate(item.gameObject); }
                    }
                    sheet.Apply();
                    File.WriteAllBytes(Folder + name + ".png", sheet.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = previous;
                    UnityEngine.Object.DestroyImmediate(cell);
                    UnityEngine.Object.DestroyImmediate(sheet);
                }
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(stage);
            UnityEngine.Object.DestroyImmediate(target);
            type.GetMethod("Dispose", flags).Invoke(art, null);
        }
        AssetDatabase.Refresh();
    }

    static Transform Product(Type type, object art, Transform parent, int index, bool flower)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        return flower
            ? (Transform)type.GetMethod("Plant", flags).Invoke(art, new object[] { parent, index, true })
            : (Transform)type.GetMethod("Pot", flags).Invoke(art, new object[] { parent, index });
    }

    static Camera CameraAt(Transform root)
    {
        var camera = new GameObject("Preview camera").AddComponent<Camera>();
        camera.transform.SetParent(root);
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.orthographic = true;
        camera.nearClipPlane = .02f;
        camera.farClipPlane = 3;
        camera.allowHDR = false;
        camera.cullingMask = 1 << PreviewLayer;
        return camera;
    }

    static void LightAt(Transform root, string name, Vector3 rotation, float intensity, Color color)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(root);
        light.transform.rotation = Quaternion.Euler(rotation);
        light.type = LightType.Directional;
        light.cullingMask = 1 << PreviewLayer;
        light.intensity = intensity;
        light.color = color;
    }
}
