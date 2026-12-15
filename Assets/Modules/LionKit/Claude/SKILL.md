---
name: lionkit-integration
description: Set up, check or debug LionKit (Assets/Modules/LionKit), the Imba kit for Lion Studios SDK games: AdsManager on LionAds/MAX, Lion Analytics missions (LionMission, LionFtue), one-press Android APK/AAB builds and a Doctor that checks the whole Lion setup. Use when importing the LionKit .unitypackage, setting up Lion SDK / LionAds / Lion Analytics / Adjust / Facebook in a project, wiring rewarded or interstitial ads, writing the game's mission analytics, building an APK/AAB for Lion QA or Play, or when ads never show, ad events lack mission_data, or Lion QA fails mission events.
---

# LionKit integration

LionKit is plain Assembly-CSharp (no asmdef, no namespace), imported at `Assets/Modules/LionKit`.
It does **not** contain the Lion SDK: Lion, MAX and Adjust come from package registries.
The Doctor is the source of truth: **run it first, fix what it says, run it again.**

## Folder map

| Path | Content |
|---|---|
| `Runtime/AdsManager.cs` | Singleton `AdsManager.Instance` (DontDestroyOnLoad). LionAds behind `HAS_LION_APPLOVIN_SDK`. Hooks: `AdContextProvider`, `RewardWatched`, `DefaultReward` |
| `Runtime/IAdsFallback.cs` | Optional second provider (Unity Ads...) on the same GameObject |
| `Runtime/LionMission.cs` | `LionMission` (one open mission), `LionKeys` (the spec's names), `LionFtue` (tutorial) |
| `Runtime/FirebaseMirror.cs` | Optional: copies mission / FTUE / ad show events to Firebase under Lion's names, read-only on `LionAnalytics.OnLogEvent`. Needs `FIREBASE_PRESENT` + `LIONKIT_FIREBASE_MIRROR` |
| `Prefabs/AdsManager.prefab` | Drop into the first scene that loads |
| `Editor/LionKitFirebaseMirror.cs` | `Tools/LionKit/Firebase Mirror` (checkmark): toggles `LIONKIT_FIREBASE_MIRROR` on Android + iOS |
| `Editor/LionKitBuild.cs` | `Tools/LionKit/Build/...`: APK (Ctrl+Alt+B), APK dev, APK and Run, AAB with Play checks → `Build~/Android/<Product>_<Version>.apk/.aab` |
| `Editor/LionKitTools.cs` | `Tools/LionKit/Doctor (Check Setup)`, `Export Package...`, `Install Claude Skill` |

## 0. Before importing

- Search the project for classes LionKit defines: `class AdsManager`, `interface IAdsFallback`, `class LionMission`,
  `class LionKeys`, `class LionFtue`, `class LionKitBuild`, `class LionKitTools`. If the project already has an
  `AdsManager`, list its public API and callers to the user: LionKit's keeps `ShowRewardedAd(onEarned, onRefused, placement)`,
  `ShowRewardedAd()`, `ShowInterstitialAd(placement)`, `ShowBannerAd()`, `HideBannerAd()`, `RewardedReady`. Ask before deleting the old one.
- A compile error blocks everything after it, Doctor included. Fix compilation first.

## 1. Run the Doctor

Through Unity MCP `execute_code` (CodeDom / C# 6, no `using`):
```csharp
return LionKitTools.RunDoctor();
```
Or the menu `Tools/LionKit/Doctor (Check Setup)` (report in the Console). Each line is `[PASS|INFO|WARN|FAIL] what`
with a `fix:` line. Work through the sections in order: later ones depend on earlier ones.

## 2. Fixing each section

**Packages.** Edit `Packages/manifest.json`: add the Lion and AppLovin scoped registries and
`"com.lionstudios.release.bundle": "2.2.0"` (the version LionKit was tested with). Then `refresh_unity`, wait for
the Package Manager, `read_console`. Lion's own setup wizard (Lion Studios menu) installs MAX, Adjust and Facebook.

**Scripting defines.** `HAS_LION_APPLOVIN_SDK` on Android is normally added by Lion's SDK once MAX is in.
Without it, `AdsManager` silently compiles out every LionAds call (ads "never show").

**Lion settings.** `Assets/LionStudios/Resources/*_Settings.asset`, edited in `Lion Studios > Settings`.
Keys and IDs (LionSdkKey, MaxSdkKey, ad unit IDs, Adjust token, Facebook AppId / ClientToken) are **per game and
secret-ish: ask the user, never invent, never copy from another project.** Booleans (`EnableInitialization`,
`enableLionAds`) you may turn on.

**Android build.** WARN lines from `LionKitBuild.StoreProblems()` matter only for a Play AAB. Keystore passwords are
the user's to enter (Unity forgets them on restart). Gradle templates: enable them in Publishing Settings, then
`Assets > External Dependency Manager > Android Resolver > Force Resolve`.

**Scenes.** Put `Prefabs/AdsManager.prefab` in the first scene of Build Settings (edit the scene, not a script that
spawns it). `rewardWhenAdUnavailable` is a test cheat; off for shipping.

**Game code.** See step 3.

## 3. Wire the game (the part that differs per game)

### Rewarded / interstitial ads
```csharp
// Exactly one callback runs, after the ad closes. Pause the game before, unpause in BOTH callbacks.
AdsManager.Instance.ShowRewardedAd(() => GiveDouble(), () => Resume(), "RV_DoubleReward");
AdsManager.Instance.ShowInterstitialAd("IS_LevelEnd");   // no-op unless enableInterstitials
```
Placement names land in the `placement` column of Lion's ad events: one stable name per button.
`AdsManager.DefaultReward` pays a parameterless `ShowRewardedAd()` (UnityEvent buttons).

### Mission analytics (required by Lion's spec)
Write one adapter MonoBehaviour in the game's own folders (e.g. `<Game>Analytics.cs`), listening to the game's
events so gameplay code never calls the SDK. One `LionMission` per mission that can be open at once
(e.g. a level; or a chapter plus its wave):
```csharp
public class GameAnalytics : MonoBehaviour
{
    LionMission _level;

    void Awake() { _level = new LionMission(m => Data()); }
    void OnEnable() { AdsManager.AdContextProvider = _level.AdContext; /* + subscribe to game events */ }
    void OnDisable() { if (AdsManager.AdContextProvider == _level.AdContext) AdsManager.AdContextProvider = null; }

    void OnLevelStart(int level, bool resumed)
    {
        string name = "level_" + level;
        _level.Start("level", name, level, LionMission.NextAttempt("game.attempt.", name, resumed));
    }
    void OnLevelEnd(bool won) => _level.End(won, "out_of_moves");   // fail reason: one snake_case word per cause
    void OnQuitToMenu()      => _level.Abandon();
    void OnSoftFail()        => _level.SoftFail("out_of_moves");    // the revive offer opened
    void OnRevived()         => _level.Revive();                    // rewarded_ad by default

    // A FRESH dictionary every call; only LionKeys names.
    Dictionary<string, object> Data() => new Dictionary<string, object>
    {
        [LionKeys.GroupMission]  = new Dictionary<string, object> { [LionKeys.IsTutorial] = false },
        [LionKeys.GroupGameplay] = new Dictionary<string, object> { [LionKeys.Progress] = 0.5f, [LionKeys.TimeInLevel] = 42 },
        [LionKeys.GroupEconomy]  = new Dictionary<string, object> { [LionKeys.CoinBalance] = 100 },
    };
}
```
Rules: start / end / abandon exactly once per mission (LionMission ignores a second close); `step_name` only
`soft_fail`, `revive`, `ftue`; ask the user for the mission types/names if the game's spec sheet defines them.
Tutorial: `LionFtue.Begin()` on the first step, `LionFtue.Step(stepName, isLastStep)` per passed step.
Put the adapter on a scene object and wire its references in the scene.

## 4. Verify

1. Console: no compile errors. Doctor: 0 FAIL.
2. Play mode in the editor: `AdsManager` logs no errors; in editor/dev builds keys B / I / E show banner / interstitial / rewarded.
3. `Tools/LionKit/Build/Build Android APK` → install on a device → Lion's Analytics QA tool: mission_started /
   completed / failed and reward_video_* events, with mission_data on the ad events.
4. Store: `Build Android AAB (Play Store)` refuses to start until every Play blocker is fixed.

## Troubleshooting

| Symptom | Cause |
|---|---|
| Rewarded never shows, `[Ads] No rewarded ad was shown ... lionInitialised=False` | `MAX_Settings.EnableInitialization` or `LionAds_Settings.enableLionAds` off, or no MaxSdkKey |
| Nothing ad-related happens at all | `HAS_LION_APPLOVIN_SDK` missing on the target, or `enableAds` off |
| QA: ad events miss mission_data | `AdsManager.AdContextProvider` not set, or set before any mission started (returns null) |
| QA: mission events missing on a store build | Development Build on, so Adjust runs in sandbox |
| Game stuck paused after an ad | a caller unpaused only in onEarned; onRefused must unpause too |

## Updating the kit

LionKit is copied, not linked: the source project is the one with `Tools/LionKit/Export Package...`. Re-import a newer
`.unitypackage` over `Assets/Modules/LionKit`; keep game code out of that folder so re-imports never overwrite it.
