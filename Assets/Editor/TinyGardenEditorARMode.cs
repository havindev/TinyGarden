#if UNITY_EDITOR_OSX
using UnityEditor;

internal static class TinyGardenEditorARMode
{
    const string MenuPath = "Tiny Garden/Use iPhone AR Tracking in Editor";
    const string Preference = "TinyGarden.EditorArTracking";

    [MenuItem(MenuPath)]
    static void Toggle() => EditorPrefs.SetBool(Preference, !EditorPrefs.GetBool(Preference));

    [MenuItem(MenuPath, true)]
    static bool Validate()
    {
        Menu.SetChecked(MenuPath, EditorPrefs.GetBool(Preference));
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
#endif
