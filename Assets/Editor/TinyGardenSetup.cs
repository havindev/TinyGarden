using System;
using System.IO;
using System.Linq;
using TinyGarden;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

internal static class TinyGardenSetup
{
    const string SceneFolder = "Assets/Scenes";
    const string ApkPath = "Builds/Android/TinyGarden.apk";
    const string XcodePath = "Builds/iOS/TinyGarden";

    [MenuItem("Tiny Garden/Create Scenes")]
    public static void CreateScenes()
    {
        Scene original = SceneManager.GetActiveScene();
        string[] names = { "MainMenu", "ARGame", "Complete" };
        var buildScenes = new EditorBuildSettingsScene[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            string path = $"{SceneFolder}/{names[i]}.unity";
            if (!File.Exists(path))
                CreateScene(path, (GardenScreen.ScreenKind)i);
            buildScenes[i] = new EditorBuildSettingsScene(path, true);
        }

        EditorBuildSettings.scenes = buildScenes;
        PlayerSettings.productName = "Tiny Garden";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.tinygarden.ar");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.tinygarden.ar");
        PlayerSettings.iOS.targetOSVersionString = "16.0";
        PlayerSettings.iOS.cameraUsageDescription = "Tiny Garden uses the camera to place your pot on a tabletop.";

        if (original.IsValid() && original.isLoaded)
            SceneManager.SetActiveScene(original);
        AssetDatabase.SaveAssets();
    }

    static void CreateScene(string path, GardenScreen.ScreenKind screen)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var cameraRoot = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraRoot.tag = "MainCamera";
        if (screen == GardenScreen.ScreenKind.Play)
        {
            cameraRoot.name = "AR Camera";
            cameraRoot.AddComponent<Vuforia.VuforiaBehaviour>().enabled = false;
        }
        var camera = cameraRoot.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(255, 245, 223, 255);
        cameraRoot.transform.position = new Vector3(0, .68f, -1.8f);
        cameraRoot.transform.LookAt(new Vector3(0, .29f, 0));

        var lightRoot = new GameObject("Warm sunlight", typeof(Light));
        var light = lightRoot.GetComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color32(255, 238, 198, 255);
        light.intensity = 1.35f;
        light.shadows = LightShadows.Soft;
        lightRoot.transform.rotation = Quaternion.Euler(48, -30, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.69f, .72f, .63f);

        var controller = new GameObject("Tiny Garden", typeof(GardenScreen)).GetComponent<GardenScreen>();
        var settings = new SerializedObject(controller);
        settings.FindProperty("screen").enumValueIndex = (int)screen;
        settings.FindProperty("surfaceShader").objectReferenceValue = Shader.Find("Universal Render Pipeline/Lit");
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, path);
        EditorSceneManager.CloseScene(scene, true);
    }

    [MenuItem("Tiny Garden/Build Android APK")]
    public static void BuildAndroid()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before building.");

        bool previousBundleSetting = EditorUserBuildSettings.buildAppBundle;
        try
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(ApkPath, BuildTarget.Android);
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = previousBundleSetting;
        }
    }
    [MenuItem("Tiny Garden/Export iOS Xcode Project")]
    public static void ExportIos()
    {
        Build(XcodePath, BuildTarget.iOS);
    }

    static void Build(string path, BuildTarget target)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before building.");

        string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = fullPath,
            target = target
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"{target} build: {report.summary.result}");

        Debug.Log($"Tiny Garden build: {path} ({report.summary.totalSize} bytes)");
    }
}
