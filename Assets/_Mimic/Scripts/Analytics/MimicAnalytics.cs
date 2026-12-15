using System.Collections.Generic;
using UnityEngine;

// Lion Analytics missions, read off the phase machine and the run's Fell / Revived, so gameplay never calls the SDK.
// The SDK calls and the spec's names are LionKit's (LionMission, LionKeys, LionFtue); this maps the game onto them.
// Two missions are open at once, as the partner's funnel wants (the old ColorTD adapter's spec):
//   the chapter: mission_type "main",  mission_name main_<id>[_hard], mission_id = chapter number
//   the wave:    mission_type "level", mission_name wave_<n>[_hard],  mission_id = chapter number too
// mission_attempt is counted per chapter + mode in PlayerPrefs; a wave carries its chapter's attempt.
//   enter Prep with no chapter open  -> chapter started (a continued run keeps its attempt)
//   enter Fight                       -> wave started
//   the revive offer opens (Fell)     -> mission_step soft_fail on both (soft_fail_reason mimic_destroyed)
//   the ad revive is taken (Revived)  -> mission_step revive on both (revive_source rewarded_ad)
//   (the Phoenix Tear's own rise is an item effect, not a revive: it sends nothing)
//   enter Reward                      -> wave completed
//   enter Over                        -> wave + chapter completed (win) or failed (the Mimic died), wave first
//   back to Menu with missions open   -> both abandoned, wave first
// So per chapter and per wave: fail rate = mission_failed / mission_started, revive rate = revive / soft_fail.
// The ads (AdsManager, LionAds) fire their own reward_video_* events; AdContextProvider stamps them with the chapter
// mission (mission_data), which the spec's monetisation tab requires and validates as mission_type "main".
// step_name is validated against three words (soft_fail, revive, ftue); anything else is dropped by the pipeline.
// The SDK queues calls made before it has initialised, so nothing here waits for it.
// The first-run guide is a mission of its own (tutorial / ftue), as docs/Tutorial.png's analytics column has it:
// started as its first step shows (tutorial_begin, TutorialRuntime.Began), a mission step (step_name ftue, the step's
// name, drag_item ... talent_learn, in additional_data.ftue_step_name) for every reported step as it is passed
// (TutorialRuntime.StepPassed), completed with its last ladder step (tutorial_complete).
public class MimicAnalytics : MonoBehaviour
{
    private const string ChapterType = "main";
    private const string WaveType = "level";
    private const string ChapterPrefix = "main_";
    private const string WavePrefix = "wave_";
    private const string HardSuffix = "_hard";
    private const string AttemptKey = "mimic.attempt.";
    private const string FailReason = "mimic_destroyed";

    [SerializeField] private MimicGameManager _game;

    private LionMission _chapter;
    private LionMission _wave;
    private RunPhase _last = RunPhase.Menu;

    private void Awake()
    {
        _chapter = new LionMission(m => Data(ChapterProgress(_game.Run), _game.Run.Time));
        _wave = new LionMission(m => Data(WaveProgress(_game.Run), _game.Run.WaveT));
    }

    private void OnEnable()
    {
        _game.StateChanged += OnState;
        _game.Run.Fell += OnFell;
        _game.Run.Revived += OnRevived;
        TutorialRuntime.Began += OnTutorialBegan;
        TutorialRuntime.StepPassed += OnTutorialStep;
        AdsManager.AdContextProvider = AdContext;
    }

    private void OnDisable()
    {
        _game.StateChanged -= OnState;
        _game.Run.Fell -= OnFell;
        _game.Run.Revived -= OnRevived;
        TutorialRuntime.Began -= OnTutorialBegan;
        TutorialRuntime.StepPassed -= OnTutorialStep;
        if (AdsManager.AdContextProvider == AdContext) AdsManager.AdContextProvider = null;
    }

    private static void OnTutorialBegan() => LionFtue.Begin();

    private static void OnTutorialStep(TutorialStepId step, string name) =>
        LionFtue.Step(name, (int)step == TutorialProgress.StepCount);

    private void OnState()
    {
        var run = _game.Run;
        var phase = run.Phase;
        if (phase == _last) return;
        _last = phase;
        // The Tower (2026-12-07) sends nothing yet: its floors are not chapter or wave missions of the partner's spec, and
        // would count as attempts of chapters 1 to 4.
        if (run.IsTower) return;
        switch (phase)
        {
            case RunPhase.Prep:
                if (!_chapter.Open) OpenChapter(run);
                break;
            case RunPhase.Fight:
                OpenWave(run);
                break;
            case RunPhase.Reward:
                _wave.Complete();
                break;
            case RunPhase.Over:
                _wave.End(run.Win, FailReason);
                _chapter.End(run.Win, FailReason);
                break;
            case RunPhase.Menu:
                _wave.Abandon();
                _chapter.Abandon();
                break;
        }
    }

    private void OnFell()
    {
        if (_game.Run.IsTower) return;
        _chapter.SoftFail(FailReason);
        _wave.SoftFail(FailReason);
    }

    private void OnRevived()
    {
        if (_game.Run.IsTower) return;
        _chapter.Revive();
        _wave.Revive();
    }

    private void OpenChapter(RunManager run)
    {
        string name = ChapterPrefix + run.Chapter.Id + (run.Hard ? HardSuffix : "");
        // A run continued after the app was closed is the attempt it was, opened again for this session.
        int attempt = LionMission.NextAttempt(AttemptKey, name, run.Resumed);
        _chapter.Start(ChapterType, name, run.ChapterIndex + 1, attempt);
    }

    private void OpenWave(RunManager run)
    {
        if (!_chapter.Open) OpenChapter(run);
        _wave.Start(WaveType, WavePrefix + (run.Wave + 1) + (run.Hard ? HardSuffix : ""), _chapter.Id, _chapter.Attempt);
    }

    // The chapter mission for the ad events (the one last played when an ad shows on the menu); null before any run.
    private Dictionary<string, object> AdContext() => _chapter.AdContext();

    // Built fresh for every event: two events must never share one dictionary.
    private Dictionary<string, object> Data(float progress, float time)
    {
        var gameplay = new Dictionary<string, object>
        {
            [LionKeys.Progress] = progress,
            [LionKeys.TimeInLevel] = Mathf.RoundToInt(time),
        };
        var mission = new Dictionary<string, object> { [LionKeys.IsTutorial] = false };
        var economy = new Dictionary<string, object> { [LionKeys.CoinBalance] = _game.UI.Coins.Coins };
        return new Dictionary<string, object>
        {
            [LionKeys.GroupMission] = mission,
            [LionKeys.GroupGameplay] = gameplay,
            [LionKeys.GroupEconomy] = economy,
        };
    }

    // The share of this wave's foes that are dead (1 once it is cleared).
    private static float WaveProgress(RunManager run)
    {
        if (run.Phase == RunPhase.Reward || (run.Phase == RunPhase.Over && run.Win)) return 1f;
        int all = run.WaveFoes;
        return all <= 0 ? 0f : Mathf.Clamp01((all - run.FoesLeft) / (float)all);
    }

    // Waves cleared, plus how far into the one being fought.
    private static float ChapterProgress(RunManager run)
    {
        int n = run.WaveCount;
        if (n <= 0) return 0f;
        float cur = run.Phase == RunPhase.Fight || run.Phase == RunPhase.Over && !run.Win ? WaveProgress(run) : 0f;
        return Mathf.Clamp01((run.Wave + cur) / n);
    }
}
