using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Tools ▸ LionKit ▸ Firebase Mirror: turns <see cref="FirebaseMirror"/> on or off for the next build by
/// adding or removing the LIONKIT_FIREBASE_MIRROR define on Android and iOS. Off, the mirror is not compiled in.
/// </summary>
public static class LionKitFirebaseMirror
{
    public const string Define = "LIONKIT_FIREBASE_MIRROR";
    private const string FirebaseDefine = "FIREBASE_PRESENT";
    private const string MenuPath = "Tools/LionKit/Firebase Mirror";

    private static readonly NamedBuildTarget[] Targets = { NamedBuildTarget.Android, NamedBuildTarget.iOS };

    public static bool IsOn => Has(NamedBuildTarget.Android, Define);

    [MenuItem(MenuPath, false, 30)]
    private static void Toggle()
    {
        bool on = !IsOn;
        foreach (var target in Targets) Set(target, Define, on);
        Debug.Log("[LionKit] Firebase Mirror " + (on ? "ON" : "OFF") + " for the next build");
        if (on)
            foreach (string problem in Problems())
                Debug.LogWarning("[LionKit] Firebase Mirror: " + problem);
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, IsOn);
        return true;
    }

    /// <summary>Why the mirror would send nothing although it is on; empty when it is ready or off.</summary>
    public static List<string> Problems()
    {
        var problems = new List<string>();
        if (!IsOn) return problems;
        if (!Has(NamedBuildTarget.Android, FirebaseDefine))
            problems.Add(FirebaseDefine + " is missing: install Firebase Analytics through Lion's Settings Manager (Firebase tab)");
        if (!Directory.GetFiles("Assets", "google-services.json", SearchOption.AllDirectories).Any())
            problems.Add("no google-services.json under Assets/: download it from the Firebase console");
        return problems;
    }

    private static bool Has(NamedBuildTarget target, string define) =>
        PlayerSettings.GetScriptingDefineSymbols(target).Split(';').Contains(define);

    private static void Set(NamedBuildTarget target, string define, bool on)
    {
        var defines = PlayerSettings.GetScriptingDefineSymbols(target).Split(';')
            .Where(d => d.Length > 0 && d != define).ToList();
        if (on) defines.Add(define);
        PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
    }
}
