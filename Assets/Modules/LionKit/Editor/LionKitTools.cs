using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Menu Tools/LionKit: Doctor (checks the whole Lion setup), Export Package, Install Claude Skill.
/// The Doctor is the single source of truth for "is this project set up": people run it from the menu,
/// Claude runs <see cref="RunDoctor"/> through MCP execute_code and fixes every FAIL.
/// </summary>
public static class LionKitTools
{
    public const string ModuleRoot = "Assets/Modules/LionKit";
    public const string SkillSource = ModuleRoot + "/Claude/SKILL.md";
    public const string SkillName = "lionkit-integration";
    public const string TestedLionBundle = "2.2.0";

    private const string LionRegistry = "packages.lionstudios.cc";
    private const string AndroidDefine = "HAS_LION_APPLOVIN_SDK";

    // ───────────────────────────── Doctor ─────────────────────────────

    private enum Level { Pass, Info, Warn, Fail }

    private sealed class Report
    {
        private readonly StringBuilder _text = new StringBuilder();
        public int Fails;
        public int Warns;

        public void Section(string title) => _text.Append("\n== ").Append(title).Append('\n');

        public void Add(Level level, string what, string fix = null)
        {
            if (level == Level.Fail) Fails++;
            if (level == Level.Warn) Warns++;
            _text.Append('[').Append(level.ToString().ToUpperInvariant()).Append("] ").Append(what);
            if (!string.IsNullOrEmpty(fix) && level != Level.Pass) _text.Append("\n       fix: ").Append(fix);
            _text.Append('\n');
        }

        public void Check(bool ok, Level ifNot, string what, string fix) => Add(ok ? Level.Pass : ifNot, what, fix);

        public override string ToString() =>
            "LionKit Doctor: " + Fails + " FAIL, " + Warns + " WARN\n" + _text;
    }

    [MenuItem("Tools/LionKit/Doctor (Check Setup)", false, 0)]
    private static void DoctorMenu()
    {
        string text = RunDoctor();
        bool failed = text.Contains("[FAIL]");
        if (failed) Debug.LogError(text);
        else Debug.Log(text);
        EditorUtility.DisplayDialog("LionKit Doctor", text.Split('\n')[0] + "\n\nThe full report is in the Console.", "OK");
    }

    /// <summary>The whole setup report as text; the first line is the FAIL / WARN count.</summary>
    public static string RunDoctor()
    {
        var r = new Report();
        CheckPackages(r);
        CheckDefines(r);
        CheckLionSettings(r);
        CheckAndroid(r);
        CheckScenes(r);
        CheckGameHooks(r);
        return r.ToString();
    }

    private static void CheckPackages(Report r)
    {
        r.Section("Packages");
        string root = ProjectRoot();
        string manifest = ReadOrEmpty(Path.Combine(root, "Packages/manifest.json"));
        string locked = ReadOrEmpty(Path.Combine(root, "Packages/packages-lock.json"));

        r.Check(manifest.Contains(LionRegistry), Level.Fail, "Lion scoped registry (" + LionRegistry + ")",
            "add to Packages/manifest.json scopedRegistries: {\"name\":\"Lion Studios\",\"url\":\"http://" + LionRegistry +
            ":4873\",\"scopes\":[\"com.lionstudios.release\"]}, plus the AppLovin registry " +
            "{\"name\":\"AppLovin MAX Unity\",\"url\":\"https://unity.packages.applovin.com\",\"scopes\":[\"com.applovin.mediation.ads\",\"com.applovin.mediation.adapters\",\"com.applovin.mediation.dsp\"]}");

        string bundle = ManifestVersion(manifest, "com.lionstudios.release.bundle");
        if (bundle == null)
            r.Add(Level.Fail, "com.lionstudios.release.bundle", "add \"com.lionstudios.release.bundle\": \"" + TestedLionBundle + "\" to manifest dependencies");
        else
            r.Check(bundle == TestedLionBundle, Level.Warn, "com.lionstudios.release.bundle " + bundle,
                "LionKit was tested with " + TestedLionBundle + "; recheck AdsManager / LionMission against this version's API");

        foreach (string pkg in new[] { "com.lionstudios.release.lionads", "com.lionstudios.release.lionanalytics", "com.lionstudios.release.lionkitcore" })
            r.Check(locked.Contains("\"" + pkg + "\""), Level.Fail, pkg + " resolved",
                "comes with the Lion bundle: open Unity so the Package Manager resolves it, or run Lion's setup wizard");

        r.Check(manifest.Contains("\"com.applovin.mediation.ads\"") || locked.Contains("\"com.applovin.mediation.ads\""),
            Level.Fail, "AppLovin MAX (com.applovin.mediation.ads)", "install it through Lion's setup wizard / AppLovin Integration Manager");
        r.Check(manifest.Contains("\"com.adjust.sdk\"") || locked.Contains("\"com.adjust.sdk\"") || Directory.Exists(Path.Combine(root, "Assets/Adjust")),
            Level.Warn, "Adjust SDK", "Lion's attribution needs it: install through Lion's setup wizard");
    }

    private static void CheckDefines(Report r)
    {
        r.Section("Scripting defines");
        foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
        {
            string defines = PlayerSettings.GetScriptingDefineSymbols(target);
            bool has = defines.Split(';').Contains(AndroidDefine);
            r.Check(has, target == NamedBuildTarget.Android ? Level.Fail : Level.Info,
                AndroidDefine + " on " + target.TargetName,
                "without it AdsManager compiles out every LionAds call. Lion's SDK adds it once MAX is installed; " +
                "otherwise Player Settings > Other Settings > Scripting Define Symbols");
        }
        if (!LionKitFirebaseMirror.IsOn)
            r.Add(Level.Info, "Firebase Mirror off (Tools > LionKit > Firebase Mirror)");
        else
        {
            var problems = LionKitFirebaseMirror.Problems();
            r.Check(problems.Count == 0, Level.Warn, "Firebase Mirror on", string.Join("; ", problems));
        }
    }

    private static void CheckLionSettings(Report r)
    {
        r.Section("Lion settings (Lion Studios > Settings)");
        var app = Settings(r, "AppSettings_Settings");
        if (app != null) NotEmpty(r, app, "LionSdkKey", Level.Fail);

        var max = Settings(r, "MAX_Settings");
        if (max != null)
        {
            True(r, max, "EnableInitialization", Level.Fail, "off, MAX never initialises and no ad ever shows");
            NotEmpty(r, max, "MaxSdkKey", Level.Fail);
        }

        var ads = Settings(r, "LionAds_Settings");
        if (ads != null)
        {
            True(r, ads, "enableLionAds", Level.Fail, "off, LionAds never initialises");
            NotEmpty(r, ads, "standardRewardedAdUnitAndroid", Level.Fail);
            NotEmpty(r, ads, "standardInterstitialAdUnitAndroid", Level.Warn);
            NotEmpty(r, ads, "bannerAdUnitIdAndroid", Level.Info);
            NotEmpty(r, ads, "standardRewardedAdUnitIOS", Level.Info);
        }

        var adjust = Settings(r, "Adjust_Settings");
        if (adjust != null)
        {
            True(r, adjust, "EnableInitialization", Level.Warn, "off, no attribution");
            NotEmpty(r, adjust, "androidAdjustSdkKey", Level.Fail);
            var env = adjust.FindProperty("AdjustEnvironment");
            if (env != null)
            {
                string name = env.propertyType == SerializedPropertyType.Enum && env.enumValueIndex >= 0
                    ? env.enumDisplayNames[env.enumValueIndex] : env.intValue.ToString();
                r.Check(name.IndexOf("sandbox", StringComparison.OrdinalIgnoreCase) < 0, Level.Warn,
                    "AdjustEnvironment = " + name, "set Production before a store build");
            }
        }

        var fb = Settings(r, "Facebook_Settings");
        if (fb != null)
        {
            NotEmpty(r, fb, "AppId", Level.Fail);
            NotEmpty(r, fb, "ClientToken", Level.Fail);
        }
    }

    private static void CheckAndroid(Report r)
    {
        r.Section("Android build");
        foreach (string problem in LionKitBuild.StoreProblems())
            r.Add(Level.Warn, problem, "needed for a Play Store AAB only; an APK for QA builds anyway");

        string plugins = Path.Combine(ProjectRoot(), "Assets/Plugins/Android");
        r.Check(File.Exists(Path.Combine(plugins, "mainTemplate.gradle")), Level.Warn, "Custom Main Gradle Template",
            "Player Settings > Publishing Settings > Custom Main Gradle Template, then Assets > External Dependency Manager > Android Resolver > Force Resolve");
        r.Check(File.Exists(Path.Combine(plugins, "gradleTemplate.properties")), Level.Warn, "Custom Gradle Properties Template",
            "Player Settings > Publishing Settings > Custom Gradle Properties Template (AndroidX / Jetifier for MAX)");
        r.Check(PlayerSettings.Android.minSdkVersion >= AndroidSdkVersions.AndroidApiLevel23, Level.Warn,
            "Minimum API level " + (int)PlayerSettings.Android.minSdkVersion, "MAX and Lion need API 23 or higher");
        r.Check(!string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)) &&
                !PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android).StartsWith("com.DefaultCompany"),
            Level.Fail, "Package name " + PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
            "set the store package name in Player Settings (it must match the Lion / MAX / Adjust apps)");
    }

    private static void CheckScenes(Report r)
    {
        r.Section("Scenes");
        string adsScript = ModuleRoot + "/Runtime/AdsManager.cs";
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        r.Check(scenes.Length > 0, Level.Fail, scenes.Length + " enabled scene(s) in Build Settings", "add the game scene to Build Settings");
        if (scenes.Length == 0) return;

        string[] deps = AssetDatabase.GetDependencies(scenes, true);
        r.Check(deps.Contains(adsScript), Level.Fail, "AdsManager in a build scene",
            "drop " + ModuleRoot + "/Prefabs/AdsManager.prefab into the first scene that loads (it survives scene loads)");

        foreach (string prefabPath in deps.Where(d => d.EndsWith(".prefab")))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var ads = go != null ? go.GetComponentInChildren<AdsManager>(true) : null;
            if (ads == null) continue;
            string where = " (" + prefabPath + ")";
            r.Check(ads.enableAds, Level.Fail, "AdsManager.enableAds" + where, "tick enableAds on the prefab");
            r.Check(ads.usingLionAds, Level.Fail, "AdsManager.usingLionAds" + where, "tick usingLionAds on the prefab");
            r.Check(!ads.rewardWhenAdUnavailable, Level.Warn, "AdsManager.rewardWhenAdUnavailable off" + where,
                "testing cheat: every ad-gated button pays without an ad. Untick before shipping");
        }
    }

    private static void CheckGameHooks(Report r)
    {
        r.Section("Game code (outside " + ModuleRoot + ")");
        var sources = Directory.GetFiles(Path.Combine(ProjectRoot(), "Assets"), "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Replace('\\', '/').Contains("/Modules/LionKit/"))
            .Select(File.ReadAllText).ToList();
        bool Uses(string token) => sources.Any(s => s.Contains(token));

        r.Check(Uses("ShowRewardedAd("), Level.Warn, "game shows rewarded ads (AdsManager.Instance.ShowRewardedAd)",
            "call AdsManager.Instance.ShowRewardedAd(onEarned, onRefused, \"RV_<Placement>\") from each ad-gated button");
        r.Check(Uses("LionMission") || Uses("LionAnalytics.Mission"), Level.Fail, "game sends mission events (LionMission)",
            "write a game analytics adapter: one LionMission per open mission (level), Start / End / Abandon / SoftFail / Revive from the game's own events. See SKILL.md");
        r.Check(Uses("AdContextProvider"), Level.Warn, "AdsManager.AdContextProvider set",
            "set it to the current mission's AdContext(), or ad events go out without the required mission_data");
        r.Check(Uses("LionFtue"), Level.Info, "tutorial reported (LionFtue)", "if the game has a tutorial: LionFtue.Begin() and LionFtue.Step(name, last)");
    }

    private static SerializedObject Settings(Report r, string assetName)
    {
        string guid = AssetDatabase.FindAssets(assetName).FirstOrDefault(g =>
            Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == assetName);
        var asset = guid != null ? AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)) : null;
        if (asset == null)
        {
            r.Add(Level.Fail, assetName + " missing", "open Lion Studios > Settings once (it creates Assets/LionStudios/Resources/*_Settings)");
            return null;
        }
        return new SerializedObject(asset);
    }

    private static void NotEmpty(Report r, SerializedObject so, string field, Level ifEmpty)
    {
        var p = so.FindProperty(field);
        bool ok = p != null && p.propertyType == SerializedPropertyType.String && !string.IsNullOrWhiteSpace(p.stringValue);
        r.Check(ok, ifEmpty, so.targetObject.name + "." + field + (p == null ? " (field not found)" : ok ? " set" : " empty"),
            "ask the user for this game's value (from Lion / the ad network dashboard), never invent one; Lion Studios > Settings");
    }

    private static void True(Report r, SerializedObject so, string field, Level ifNot, string why)
    {
        var p = so.FindProperty(field);
        bool ok = p != null && p.propertyType == SerializedPropertyType.Boolean && p.boolValue;
        r.Check(ok, ifNot, so.targetObject.name + "." + field + (p == null ? " (field not found)" : ok ? " on" : " off"), "turn it on: " + why);
    }

    private static string ManifestVersion(string manifest, string package)
    {
        int i = manifest.IndexOf("\"" + package + "\"", StringComparison.Ordinal);
        if (i < 0) return null;
        int colon = manifest.IndexOf(':', i);
        int open = manifest.IndexOf('"', colon + 1);
        int close = manifest.IndexOf('"', open + 1);
        return open < 0 || close < 0 ? "?" : manifest.Substring(open + 1, close - open - 1);
    }

    private static string ReadOrEmpty(string path) => File.Exists(path) ? File.ReadAllText(path) : "";

    private static string ProjectRoot() => Directory.GetParent(Application.dataPath).FullName;

    // ───────────────────────────── Export / skill ─────────────────────────────

    [MenuItem("Tools/LionKit/Export Package...", false, 40)]
    private static void ExportMenu()
    {
        string target = EditorUtility.SaveFilePanel("Export LionKit", ProjectRoot(),
            "LionKit_" + DateTime.Now.ToString("yyyyMMdd"), "unitypackage");
        if (!string.IsNullOrEmpty(target)) ExportPackageTo(target);
    }

    /// <summary>Exports the module folder only. Lion / MAX / Adjust come from the package registries, never from here.</summary>
    public static string ExportPackageTo(string target)
    {
        string[] files = AssetDatabase.FindAssets("", new[] { ModuleRoot })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p)).Distinct().ToArray();

        // The module must stand alone: anything it pulls in from outside (game scripts, art) is a bug.
        var outside = AssetDatabase.GetDependencies(files, true)
            .Where(d => !d.StartsWith(ModuleRoot + "/") && !d.StartsWith("Packages/")).ToList();
        foreach (string d in outside) Debug.LogWarning("[LionKit] Module depends on an asset outside it, not exported: " + d);

        AssetDatabase.ExportPackage(files, target, ExportPackageOptions.Default);
        Debug.Log("[LionKit] Exported " + files.Length + " files -> " + target);
        return target;
    }

    [MenuItem("Tools/LionKit/Install Claude Skill", false, 41)]
    public static void InstallSkill()
    {
        string dir = Path.Combine(ProjectRoot(), ".claude", "skills", SkillName);
        Directory.CreateDirectory(dir);
        File.Copy(Path.Combine(ProjectRoot(), SkillSource), Path.Combine(dir, "SKILL.md"), true);
        Debug.Log("[LionKit] Claude skill installed -> " + dir);
    }
}
