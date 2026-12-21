using System;
using System.Linq;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARKit;
using UnityEngine.XR.Management;

public static class TinyGardenARSetup
{
    [MenuItem("Tiny Garden/Configure iPhone Spatial Tracking")]
    public static void Configure()
    {
        const string settingsPath = "Assets/Settings/TinyGarden XR Settings.asset";
        var settings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(settingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(settings, settingsPath);
        }

        EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, settings, true);
        var target = BuildTargetGroup.iOS;
        if (settings.ManagerSettingsForBuildTarget(target) == null)
            settings.CreateDefaultManagerSettingsForBuildTarget(target);

        var manager = settings.ManagerSettingsForBuildTarget(target);
        if (!manager.activeLoaders.Any(loader => loader is ARKitLoader) &&
            !XRPackageMetadataStore.AssignLoader(manager, typeof(ARKitLoader).FullName, target))
            throw new InvalidOperationException("Could not configure the ARKit loader.");

        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset");
        if (!renderer.rendererFeatures.Any(feature => feature is ARBackgroundRendererFeature))
        {
            var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
            feature.name = "AR Camera Background";
            AssetDatabase.AddObjectToAsset(feature, renderer);
            renderer.rendererFeatures.Add(feature);
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
        }

        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(manager);
        AssetDatabase.SaveAssets();
    }
}
