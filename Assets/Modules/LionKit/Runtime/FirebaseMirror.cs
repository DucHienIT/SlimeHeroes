#if FIREBASE_PRESENT && LIONKIT_FIREBASE_MIRROR
using System.Collections.Generic;
using Firebase.Analytics;
using LionStudios.Suite.Analytics;
using LionStudios.Suite.Analytics.Events;
using UnityEngine;

/// <summary>
/// Copies the Lion events worth comparing (missions, FTUE, rewarded and interstitial shows) to Firebase
/// Analytics, under Lion's own event names, so the two dashboards can be checked against each other.
/// </summary>
/// <remarks>
/// Read-only listener on <see cref="LionAnalytics.OnLogEvent"/>, which Lion raises after it has sent the
/// event to Adjust: nothing here can change, delay or drop what Lion sends, and every failure is swallowed
/// so it never reaches Lion or the game. Device builds only (Lion's Editor path raises no OnLogEvent).
/// Compiled in only with FIREBASE_PRESENT (Lion adds it when Firebase is installed) and
/// LIONKIT_FIREBASE_MIRROR (Tools ▸ LionKit ▸ Firebase Mirror).
/// </remarks>
public static class FirebaseMirror
{
    // Lion's payload event names that are mirrored; anything else (loads, banners, revenue) is skipped.
    // Ad revenue already reaches Firebase as ad_impression from LionAds itself.
    private static readonly HashSet<string> Events = new HashSet<string>
    {
        "game_started",
        "mission_started", "mission_complete", "mission_fail", "mission_abandoned", "mission_step",
        "reward_video_try_show", "reward_video_show", "reward_video_show_fail", "reward_video_end",
        "interstitial_try_show", "interstitial_show", "interstitial_show_fail", "interstitial_end",
    };

    // Lion's top-level params kept, with their Firebase names.
    private static readonly KeyValuePair<string, string>[] TopParams =
    {
        new KeyValuePair<string, string>(EventParam.missionType, LionKeys.MissionType),
        new KeyValuePair<string, string>(EventParam.missionName, LionKeys.MissionName),
        new KeyValuePair<string, string>(EventParam.missionID, LionKeys.MissionId),
        new KeyValuePair<string, string>(EventParam.missionAttempt, LionKeys.MissionAttempt),
        new KeyValuePair<string, string>(EventParam.stepName, "step_name"),
        new KeyValuePair<string, string>(EventParam.failReason, "fail_reason"),
        new KeyValuePair<string, string>(EventParam.placement, "placement"),
    };

    // additional_data keys kept, wherever they sit (top level or inside a group).
    private static readonly HashSet<string> DataKeys = new HashSet<string>
    {
        LionKeys.MissionType, LionKeys.MissionName, LionKeys.MissionId, LionKeys.MissionAttempt,
        LionKeys.StepCount, LionKeys.IsTutorial,
        LionKeys.Progress, LionKeys.TimeInLevel, LionKeys.SoftFailReason, LionKeys.ReviveSource,
        LionKeys.CoinBalance, LionKeys.FtueStepName,
    };

    private const int MaxParams = 25;        // Firebase's limit per event
    private const int MaxValueLength = 100;  // Firebase's limit per string value
    private const int MaxQueued = 200;

    private enum State { Waiting, Ready, Off }

    private static volatile State _state = State.Waiting;
    private static readonly Queue<KeyValuePair<string, Parameter[]>> Queued = new Queue<KeyValuePair<string, Parameter[]>>();
    private static bool _warned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        LionAnalytics.OnLogEvent += OnLionEvent;
        Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(t =>
        {
            bool ok = !t.IsFaulted && !t.IsCanceled && t.Result == Firebase.DependencyStatus.Available;
            _state = ok ? State.Ready : State.Off;
            if (!ok) Debug.LogWarning("[FirebaseMirror] Firebase unavailable, mirror off");
        });
    }

    private static void OnLionEvent(LionGameEventBase e)
    {
        try
        {
            if (_state == State.Off || e == null) return;
            string name = e.GetAdjustPayloadEventName();
            if (name == null || !Events.Contains(name)) return;

            Parameter[] parameters = Build(e.eventParams);
            lock (Queued)
            {
                if (_state == State.Waiting)
                {
                    if (Queued.Count < MaxQueued) Queued.Enqueue(new KeyValuePair<string, Parameter[]>(name, parameters));
                    return;
                }
                while (Queued.Count > 0)
                {
                    var q = Queued.Dequeue();
                    if (_state == State.Ready) FirebaseAnalytics.LogEvent(q.Key, q.Value);
                }
            }
            if (_state == State.Ready) FirebaseAnalytics.LogEvent(name, parameters);
        }
        catch (System.Exception ex)
        {
            if (_warned) return;
            _warned = true;
            Debug.LogWarning("[FirebaseMirror] " + ex.Message);
        }
    }

    private static Parameter[] Build(IDictionary<string, object> source)
    {
        var list = new List<Parameter>();
        var seen = new HashSet<string>();
        if (source == null) return list.ToArray();

        foreach (var p in TopParams)
            if (source.TryGetValue(p.Key, out object v)) Add(list, seen, p.Value, v);

        if (source.TryGetValue(EventParam.additionalData, out object data))
            AddData(list, seen, data as IDictionary<string, object>);

        return list.ToArray();
    }

    // Walks additional_data one group deep and keeps only DataKeys.
    private static void AddData(List<Parameter> list, HashSet<string> seen, IDictionary<string, object> data)
    {
        if (data == null) return;
        foreach (var kv in data)
        {
            if (kv.Value is IDictionary<string, object> group)
            {
                foreach (var g in group)
                    if (DataKeys.Contains(g.Key)) Add(list, seen, g.Key, g.Value);
            }
            else if (DataKeys.Contains(kv.Key))
            {
                Add(list, seen, kv.Key, kv.Value);
            }
        }
    }

    private static void Add(List<Parameter> list, HashSet<string> seen, string key, object value)
    {
        if (value == null || list.Count >= MaxParams || !seen.Add(key)) return;
        switch (value)
        {
            case bool b: list.Add(new Parameter(key, b ? 1L : 0L)); break;
            case int i: list.Add(new Parameter(key, (long)i)); break;
            case long l: list.Add(new Parameter(key, l)); break;
            case float f: list.Add(new Parameter(key, (double)f)); break;
            case double d: list.Add(new Parameter(key, d)); break;
            default:
                string s = value.ToString();
                if (s.Length > MaxValueLength) s = s.Substring(0, MaxValueLength);
                list.Add(new Parameter(key, s));
                break;
        }
    }
}
#endif
