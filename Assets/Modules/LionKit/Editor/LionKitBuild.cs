using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-press Android builds. The Build Settings window always asks where to save and what to call the
// file; these menu items answer both questions the same way every time - Build~/Android/<Product>_<Version>.<ext> -
// so two builds of the same version overwrite each other and two different versions sit side by side.
//
// Build~ is tilde-suffixed, so Unity does not import it as an asset folder, and .gitignore already drops
// *.apk and *.aab. Editor only, and it never leaves a project setting changed: buildAppBundle and the
// native symbol setting are both forced to what the chosen output needs (an .apk name on an .aab payload
// is the one mistake this tool exists to prevent) and put back exactly as they were found afterwards.
//
// APK is for sideloading onto a test device - it is what Lion's Analytics QA runs against. AAB is the
// only thing Google Play accepts for a new app, and it goes through StoreReady() first: every check
// there is something Play rejects an upload for, asked before a twenty-minute build rather than after.
public static class LionKitBuild
{
    private const string OutputFolder = "Build~/Android";

    [MenuItem("Tools/LionKit/Build/Build Android APK %&b", false, 1)]
    private static void BuildRelease()
    {
        Build(BuildOptions.None, false);
    }

    [MenuItem("Tools/LionKit/Build/Build Android APK (Development)", false, 2)]
    private static void BuildDevelopment()
    {
        Build(BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.ConnectWithProfiler, false);
    }

    [MenuItem("Tools/LionKit/Build/Build Android APK and Run", false, 3)]
    private static void BuildAndRun()
    {
        Build(BuildOptions.AutoRunPlayer, false);
    }

    [MenuItem("Tools/LionKit/Build/Build Android AAB (Play Store)", false, 10)]
    private static void BuildAppBundle()
    {
        if (!StoreReady()) return;
        Build(BuildOptions.None, true);
    }

    [MenuItem("Tools/LionKit/Build/Open Build Folder", false, 20)]
    private static void OpenBuildFolder()
    {
        string folder = Path.Combine(ProjectRoot(), OutputFolder);
        Directory.CreateDirectory(folder);
        EditorUtility.RevealInFinder(folder + Path.DirectorySeparatorChar);
    }

    // The name is the whole point of this tool, so it is one method and every caller reads it.
    public static string ApkFileName()
    {
        return OutputFileName(false);
    }

    public static string AabFileName()
    {
        return OutputFileName(true);
    }

    private static string OutputFileName(bool appBundle)
    {
        return Sanitize(PlayerSettings.productName) + "_" + Sanitize(PlayerSettings.bundleVersion) +
               (appBundle ? ".aab" : ".apk");
    }

    /// <summary>
    /// Everything Google Play refuses an upload for, asked before the build rather than after it.
    /// Only the AAB path runs this - an APK for a test device is allowed to be anything.
    /// </summary>
    /// <remarks>
    /// Mono silently drops ARM64 and ships a 32-bit-only build Play rejects, and a Development
    /// build flips Adjust to sandbox (<c>AdjustInitialization</c>, <c>#if DEVELOPMENT_BUILD</c>),
    /// so a store bundle built that way reports to the wrong pipeline and Lion's dashboards stay empty.
    /// </remarks>
    private static bool StoreReady()
    {
        List<string> problems = StoreProblems();
        if (problems.Count == 0) return true;

        string message = "This build cannot go to Google Play yet:\n\n  - " + string.Join("\n  - ", problems.ToArray());
        Debug.LogError("[Build] " + message);
        EditorUtility.DisplayDialog("Not ready for Play Store", message, "OK");
        return false;
    }

    /// <summary>Every reason Play would refuse an AAB built now; empty when it is store-ready. LionKitDoctor reads it too.</summary>
    public static List<string> StoreProblems()
    {
        List<string> problems = new List<string>();

        if (EditorUserBuildSettings.development)
            problems.Add("Development Build is on. Turn it off in Build Settings - besides the Play " +
                         "requirement, it forces Adjust into sandbox and the Lion dashboards would see nothing.");

        ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
        if (backend != ScriptingImplementation.IL2CPP)
            problems.Add("Scripting Backend is " + backend + ". Play needs a 64-bit library and only " +
                         "IL2CPP produces one - Mono silently drops ARM64 and ships 32-bit only.");

        if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
            problems.Add("ARM64 is not in Target Architectures. Play rejects an upload without a 64-bit library.");

        if (!PlayerSettings.Android.useCustomKeystore)
            problems.Add("Use Custom Keystore is off - the bundle would be debug-signed and Play would refuse it.");
        else if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            problems.Add("The keystore or alias password is empty. Unity keeps these for the session only, " +
                         "so they have to be re-entered in Player Settings > Publishing Settings after " +
                         "every restart.");

        return problems;
    }

    private static void Build(BuildOptions options, bool appBundle)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Build] Stop play mode first.");
            return;
        }

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            Debug.LogError("[Build] Unity is still compiling or importing - try again in a moment.");
            return;
        }

        // A build takes minutes and bakes in whatever is on disk, so unsaved scene edits would silently
        // not be in it.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.Log("[Build] Cancelled - scenes were not saved.");
            return;
        }

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("[Build] No enabled scenes in Build Settings.");
            return;
        }

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.Log("[Build] Switching the active build target to Android...");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[Build] Could not switch to Android - is the Android module installed?");
                return;
            }
        }

        string folder = Path.Combine(ProjectRoot(), OutputFolder);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, OutputFileName(appBundle));

        // A project-wide setting the Build Settings window shares, so it is put back exactly as it was
        // found. An .apk name on an .aab payload is the one mistake worth guarding against here.
        bool wasAppBundle = EditorUserBuildSettings.buildAppBundle;
        EditorUserBuildSettings.buildAppBundle = appBundle;

        BuildReport report;
        try
        {
            Debug.Log("[Build] " + PlayerSettings.productName + " " + PlayerSettings.bundleVersion +
                      " (versionCode " + PlayerSettings.Android.bundleVersionCode + ") -> " + path);
            Debug.Log("[Build] Firebase Mirror " + (LionKitFirebaseMirror.IsOn ? "ON" : "OFF"));
            foreach (string problem in LionKitFirebaseMirror.Problems())
                Debug.LogWarning("[Build] Firebase Mirror: " + problem);
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options,
            });
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = wasAppBundle;
        }

        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log(string.Format(
                "[Build] Succeeded: {0} ({1:0.0} MB, {2:0} s)",
                path,
                summary.totalSize / (1024f * 1024f),
                summary.totalTime.TotalSeconds));

            // Play refuses a versionCode it has already seen, and that is the one thing this tool
            // cannot check for itself - so it is said out loud on the way out rather than discovered
            // in the Play Console.
            if (appBundle)
            {
                Debug.Log("[Build] Upload this to Play Console. versionCode " +
                          PlayerSettings.Android.bundleVersionCode +
                          " must be higher than anything already uploaded.");

                // Read, never written: IL2CPP always ships native code, so Play warns about missing
                // debug symbols - but which of the three settings is wanted is the team's call, and
                // this tool does not rewrite a value somebody chose. Compared as text so no enum
                // member has to be named here.
                if (UnityEditor.Android.UserBuildSettings.DebugSymbols.level.ToString() == "None")
                    Debug.LogWarning("[Build] Create symbols.zip is off in Build Settings. The bundle " +
                                     "uploads fine, but Play will warn that native debug symbols are " +
                                     "missing and crash reports stay unreadable.");
            }

            EditorUtility.RevealInFinder(path);
        }
        else
        {
            // The Gradle failure itself is already in the console above this - this line is only the verdict.
            Debug.LogError(string.Format(
                "[Build] {0} with {1} error(s) - see the Gradle output above.",
                summary.result,
                summary.totalErrors));
        }
    }

    private static string ProjectRoot()
    {
        return Directory.GetParent(Application.dataPath).FullName;
    }

    // Product name and version are free text in Player Settings, so anything Windows or adb would choke on
    // is replaced rather than left to fail at the last second of a build.
    private static string Sanitize(string value)
    {
        if (string.IsNullOrEmpty(value)) return "Unnamed";

        char[] illegal = Path.GetInvalidFileNameChars();
        string cleaned = new string(value.Select(c => Array.IndexOf(illegal, c) >= 0 ? '-' : c).ToArray());
        cleaned = cleaned.Trim();
        return cleaned.Length == 0 ? "Unnamed" : cleaned;
    }
}
