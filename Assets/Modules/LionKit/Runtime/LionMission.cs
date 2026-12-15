using System.Collections.Generic;
using LionStudios.Suite.Analytics;
using UnityEngine;

/// <summary>
/// The names Lion's event spec validates (the AdditionalData tab, verbatim). Anything else is dropped by
/// the pipeline or fails the QA tool.
/// </summary>
public static class LionKeys
{
    // additional_data groups
    public const string GroupMission = "mission_data";
    public const string GroupGameplay = "gameplay_data";
    public const string GroupEconomy = "economy_data";

    // mission_data
    public const string StepCount = "step_count";
    public const string IsTutorial = "is_tutorial";
    public const string MissionType = "mission_type";
    public const string MissionName = "mission_name";
    public const string MissionId = "mission_id";
    public const string MissionAttempt = "mission_attempt";

    // gameplay_data
    public const string Progress = "mission_progress";
    public const string TimeInLevel = "time_in_level";
    public const string SoftFailReason = "soft_fail_reason";
    public const string ReviveSource = "revive_source";

    // economy_data
    public const string CoinBalance = "coin_balance";

    // step_name: the only three words the spec allows
    public const string StepSoftFail = "soft_fail";
    public const string StepRevive = "revive";
    public const string StepFtue = "ftue";

    /// <summary>The ftue step's own name rides at the top level of additional_data.</summary>
    public const string FtueStepName = "ftue_step_name";

    public const string ReviveRewardedAd = "rewarded_ad";
}

/// <summary>
/// One open Lion Analytics mission (a level, a chapter, a wave...): started, stepped, then completed,
/// failed or abandoned exactly once. Calls made before the SDK initialised are queued by the SDK.
/// </summary>
/// <remarks>
/// The game supplies <see cref="Data"/>, which must build a fresh dictionary per event (two events
/// must never share one). Every mission a game keeps open at once is one instance.
/// </remarks>
public class LionMission
{
    public string Type;
    public string Name;
    public int Id;
    public int Attempt;
    public bool Open { get; private set; }
    public int Steps { get; private set; }

    /// <summary>additional_data for this mission's next event; null sends none.</summary>
    public System.Func<LionMission, Dictionary<string, object>> Data;

    public LionMission(System.Func<LionMission, Dictionary<string, object>> data = null)
    {
        Data = data;
    }

    /// <summary>
    /// The attempt number for <paramref name="name"/>, counted in PlayerPrefs under
    /// <paramref name="keyPrefix"/> + name. A resumed mission keeps the attempt it had.
    /// </summary>
    public static int NextAttempt(string keyPrefix, string name, bool resumed)
    {
        string key = keyPrefix + name;
        int was = PlayerPrefs.GetInt(key, 0);
        int attempt = resumed && was > 0 ? was : was + 1;
        PlayerPrefs.SetInt(key, attempt);
        return attempt;
    }

    public void Start(string type, string name, int id, int attempt)
    {
        Type = type;
        Name = name;
        Id = id;
        Attempt = attempt;
        Open = true;
        Steps = 0;
        LionAnalytics.MissionStarted(Type, Name, Id, Attempt, Build(), true);
    }

    public void Complete()
    {
        if (!Open) return;
        Open = false;
        LionAnalytics.MissionCompleted(Type, Name, Id, Attempt, Build(), null, true);
    }

    public void Fail(string reason)
    {
        if (!Open) return;
        Open = false;
        LionAnalytics.MissionFailed(Type, Name, Id, Attempt, Build(), reason, true);
    }

    /// <summary>Completed when won, failed with <paramref name="failReason"/> otherwise.</summary>
    public void End(bool won, string failReason)
    {
        if (won) Complete();
        else Fail(failReason);
    }

    public void Abandon()
    {
        if (!Open) return;
        Open = false;
        LionAnalytics.MissionAbandoned(Type, Name, Id, Attempt, Build(), true);
    }

    /// <summary>
    /// A mission_step: step_count numbers it inside the mission, and <paramref name="key"/> =
    /// <paramref name="value"/> goes into gameplay_data (soft_fail_reason, revive_source...).
    /// </summary>
    public void Step(string stepName, string key = null, object value = null)
    {
        if (!Open) return;
        Steps++;
        var data = Build() ?? new Dictionary<string, object>();
        Group(data, LionKeys.GroupMission)[LionKeys.StepCount] = Steps;
        if (key != null) Group(data, LionKeys.GroupGameplay)[key] = value;
        LionAnalytics.MissionStep(Type, Name, Id, Attempt, data, stepName: stepName, isGamePlay: true);
    }

    public void SoftFail(string reason) => Step(LionKeys.StepSoftFail, LionKeys.SoftFailReason, reason);

    public void Revive(string source = LionKeys.ReviveRewardedAd) => Step(LionKeys.StepRevive, LionKeys.ReviveSource, source);

    /// <summary>
    /// The mission_data group for ad events (hand it to AdsManager.AdContextProvider); null before the
    /// mission was ever started.
    /// </summary>
    public Dictionary<string, object> AdContext()
    {
        if (Name == null) return null;
        var mission = new Dictionary<string, object>
        {
            [LionKeys.MissionType] = Type,
            [LionKeys.MissionName] = Name,
            [LionKeys.MissionId] = Id,
            [LionKeys.MissionAttempt] = Attempt,
        };
        return new Dictionary<string, object> { [LionKeys.GroupMission] = mission };
    }

    private Dictionary<string, object> Build() => Data != null ? Data(this) : null;

    private static Dictionary<string, object> Group(Dictionary<string, object> data, string group)
    {
        if (data.TryGetValue(group, out object g) && g is Dictionary<string, object> dict) return dict;
        dict = new Dictionary<string, object>();
        data[group] = dict;
        return dict;
    }
}

/// <summary>
/// The first-run tutorial as Lion's spec wants it: one mission (tutorial / ftue, id 1, attempt 1),
/// a mission_step "ftue" per passed step with the step's name in ftue_step_name, completed with the last.
/// </summary>
public static class LionFtue
{
    public const string Type = "tutorial";
    public const string Name = "ftue";
    private const int Id = 1;
    private const int Attempt = 1;

    public static void Begin() => LionAnalytics.MissionStarted(Type, Name, Id, Attempt, null, true);

    public static void Step(string stepName, bool last)
    {
        var data = new Dictionary<string, object>
        {
            [LionKeys.FtueStepName] = stepName,
            [LionKeys.GroupMission] = new Dictionary<string, object> { [LionKeys.IsTutorial] = true },
        };
        LionAnalytics.MissionStep(Type, Name, Id, Attempt, data, stepName: LionKeys.StepFtue, isGamePlay: true);
        if (last) LionAnalytics.MissionCompleted(Type, Name, Id, Attempt, null, null, true);
    }
}
