#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

internal static class TinyGardenMapBuild
{
    [PostProcessBuild]
    static void LinkMapKit(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS)
            return;
        string projectPath = PBXProject.GetPBXProjectPath(path);
        var project = new PBXProject();
        project.ReadFromFile(projectPath);
        string framework = project.GetUnityFrameworkTargetGuid();
        project.AddFrameworkToProject(framework, "MapKit.framework", false);
        project.AddFrameworkToProject(framework, "Network.framework", false);
        project.AddFrameworkToProject(framework, "AVFoundation.framework", false);
        project.AddFrameworkToProject(framework, "Vision.framework", false);
        project.WriteToFile(projectPath);

        string plistPath = Path.Combine(path, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        plist.root.SetString("NSLocalNetworkUsageDescription",
            "Stream camera tracking to your own Mac for Tiny Garden development.");
        plist.WriteToFile(plistPath);
    }
}
#endif
