using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Tools > Mimic > Auto Play: in Play mode the greedy bot (GreedyBot, the one the EditMode suite plays with) plays
// the real game through the calls a finger makes. Prep: it takes the shelf, merges and places the tray, then FIGHT.
// Fight: it tidies the tray every half second of game time (a tray item with no room is spat at the front foe).
// Reward: it picks a card. Over: it logs the run, and with Loop Runs back to the menu and into the same chapter
// and mode again. For soak tests, balance runs and watching a chapter play out. Nothing in the scene or the build:
// the bot drives MimicGameManager from the Editor's update. Runs pay into the real save, as a player's would.
//
// It waits while the game is paused, while a finger holds an item, and while the first-run guide's belly lessons
// are on (Tools > Mimic > Cheats > Tutorial: Skip All). Its pauses are real seconds at x1, shorter at x2..x8.
[InitializeOnLoad]
public static class MimicAutoPlay
{
    private const string Root = "Tools/Mimic/Auto Play/";
    private const string PlayPath = Root + "Play";
    private const string LoopPath = Root + "Loop Runs";
    // On survives the domain reload into Play mode, not an Editor restart; Loop Runs is kept.
    private const string OnKey = "Mimic.AutoPlay.On";
    private const string LoopKey = "Mimic.AutoPlay.Loop";

    // Real seconds at x1: before arranging the prep, before FIGHT, before a reward pick, on the game-over screen,
    // on the menu before the next run.
    private const float ArrangeWait = 0.6f;
    private const float FightWait = 1.4f;
    private const float RewardWait = 1.2f;
    private const float OverWait = 3f;
    private const float MenuWait = 1f;
    // Game seconds between two tidies in a fight (the suite's cadence).
    private const float TidyEvery = GreedyBot.Step * GreedyBot.BagEvery;

    private static MimicGameManager _game;
    private static GreedyBot _bot;
    private static RunManager _botRun;
    private static RunPhase _phase;
    private static double _phaseAt;
    private static bool _arranged;
    private static float _nextTidy;
    // Start a run from the menu: on the way into Play mode, when switched on there, and after a run it played out.
    private static bool _startFromMenu;
    private static int _lastChapter = -1;
    private static bool _lastHard;
    private static bool _warnedGuide;
    private static int _runs, _wins;
    private static readonly List<int> _lostAt = new List<int>();

    static MimicAutoPlay()
    {
        EditorApplication.update += Update;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    private static bool On
    {
        get => SessionState.GetBool(OnKey, false);
        set => SessionState.SetBool(OnKey, value);
    }

    private static bool Loop
    {
        get => EditorPrefs.GetBool(LoopKey, true);
        set => EditorPrefs.SetBool(LoopKey, value);
    }

    // ---- menu ----
    [MenuItem(PlayPath, false, 1900)]
    private static void TogglePlay()
    {
        On = !On;
        if (On)
        {
            Reset();
            Debug.Log("[Mimic] Auto Play ON" + (Loop ? " (loop runs)" : "") + (EditorApplication.isPlaying ? "" : ": it starts with Play mode"));
        }
        else Debug.Log("[Mimic] Auto Play OFF. " + Summary());
    }

    [MenuItem(PlayPath, true)]
    private static bool PlayChecked()
    {
        Menu.SetChecked(PlayPath, On);
        return true;
    }

    [MenuItem(LoopPath, false, 1901)]
    private static void ToggleLoop()
    {
        Loop = !Loop;
        Debug.Log("[Mimic] Auto Play loop runs: " + (Loop ? "ON" : "OFF"));
    }

    [MenuItem(LoopPath, true)]
    private static bool LoopChecked()
    {
        Menu.SetChecked(LoopPath, Loop);
        return true;
    }

    private static void OnPlayMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode) Reset();
        else if (change == PlayModeStateChange.ExitingPlayMode && On && _runs > 0) Debug.Log("[Mimic] Auto Play: " + Summary());
    }

    private static void Reset()
    {
        _game = null;
        _bot = null;
        _botRun = null;
        _phase = (RunPhase)(-1);
        _startFromMenu = true;
        _lastChapter = -1;
        _warnedGuide = false;
        _runs = _wins = 0;
        _lostAt.Clear();
    }

    // ---- the drive ----
    private static void Update()
    {
        if (!On || !EditorApplication.isPlaying || EditorApplication.isPaused) return;
        if (_game == null) _game = Object.FindFirstObjectByType<MimicGameManager>();
        var game = _game;
        if (game == null || !game.isActiveAndEnabled || game.Run == null || game.UI == null) return;
        var run = game.Run;
        if (_botRun != run) { _botRun = run; _bot = new GreedyBot(run); }

        var phase = run.Phase;
        double now = EditorApplication.timeSinceStartup;
        if (phase != _phase) Enter(phase, run, now);
        if (game.IsPaused || game.ItemHeld || GuideBusy(game)) return;
        // Real seconds in this phase, as at x1.
        float waited = (float)(now - _phaseAt) * Mathf.Max(1, game.Speed);

        switch (phase)
        {
            case RunPhase.Menu:
                if (_startFromMenu && waited >= MenuWait) StartRun(game);
                break;
            case RunPhase.Prep:
                if (!_arranged && waited >= ArrangeWait)
                {
                    _bot.ManageBag();
                    _bot.TakeShelf();
                    _arranged = true;
                }
                if (_arranged && waited >= FightWait && !game.Arriving)
                {
                    _bot.ManageBag();
                    game.StartWave();
                }
                break;
            case RunPhase.Fight:
                // A tutorial hold freezes the clock until the tray item it points at is spat or placed.
                if (run.Time >= _nextTidy || TutorialRuntime.IsHolding)
                {
                    _bot.ManageBag();
                    _nextTidy = run.Time + TidyEvery;
                }
                break;
            case RunPhase.Reward:
                if (waited >= RewardWait)
                {
                    _bot.PickReward();
                    UiSfx.Play(UiSfx.Merge);
                }
                break;
            case RunPhase.Over:
                if (Loop && waited >= OverWait)
                {
                    _startFromMenu = true;
                    game.QuitToMenu();
                }
                break;
        }
    }

    private static void Enter(RunPhase phase, RunManager run, double now)
    {
        // Only a fight the bot saw end is its run to log (not a game-over screen it was switched on over).
        bool ended = phase == RunPhase.Over && _phase == RunPhase.Fight;
        _phase = phase;
        _phaseAt = now;
        _arranged = false;
        if (phase == RunPhase.Fight) _nextTidy = run.Time;
        if (ended) Log(run);
        if (phase != RunPhase.Menu)
        {
            // Armed again only on its own way out of a game over (Loop Runs).
            _startFromMenu = false;
            _lastChapter = run.ChapterIndex;
            _lastHard = run.Hard;
        }
        // A run left for the menu some other way (the pause popup's Quit, the game-over Home) is not followed by another.
        else if (!_startFromMenu && _lastChapter >= 0) Debug.Log("[Mimic] Auto Play waits on the menu (switch it off and on to start a run)");
    }

    // The guided run's lessons gate its preps, its draft and a fight (TutorialRuntime.AllowsFight, the throw's hold);
    // the bot would play around the hand. The later steps (finish the run, the menu's lessons) let it play.
    private static bool GuideBusy(MimicGameManager game)
    {
        var step = new TutorialProgress(game.UI.Save).Current;
        bool busy = step != TutorialStepId.None && (int)step <= (int)TutorialStepId.ThrowItem;
        if (busy && !_warnedGuide)
        {
            _warnedGuide = true;
            Debug.LogWarning("[Mimic] Auto Play waits for the first-run guide (" + step + "): take its lessons, or Tools > Mimic > Cheats > Tutorial: Skip All");
        }
        return busy;
    }

    // As PLAY does (PlayPage.StartPressed), without the dive: a saved run goes on, else a new run of the last
    // chapter and mode played, or of the menu's.
    private static void StartRun(MimicGameManager game)
    {
        _startFromMenu = false;
        var dialogs = Object.FindFirstObjectByType<UiDialogs>(FindObjectsInactive.Include);
        if (dialogs != null && dialogs.IsOpen) dialogs.CloseSilently();
        if (game.HasSavedRun && game.ContinueRun())
        {
            Debug.Log("[Mimic] Auto Play: the saved run goes on");
            return;
        }
        int chapter = _lastChapter;
        bool hard = _lastHard;
        if (chapter < 0)
        {
            var menu = Object.FindFirstObjectByType<MenuScreen>(FindObjectsInactive.Include);
            chapter = menu != null ? menu.Chapter : 0;
            hard = menu != null && menu.Hard;
        }
        game.StartRun(chapter, hard);
        Debug.Log("[Mimic] Auto Play: new run, " + Label(chapter, hard));
    }

    // ---- the log ----
    private static void Log(RunManager run)
    {
        _runs++;
        if (run.Win) _wins++;
        else _lostAt.Add(run.Wave + 1);
        var s = run.Stats;
        Debug.Log("[Mimic] Auto Play run " + _runs + ": " + Label(run.ChapterIndex, run.Hard) + " "
            + (run.Win ? "won" : "lost at wave " + (run.Wave + 1) + "/" + run.WaveCount)
            + " in " + (run.Time / 60f).ToString("0.0") + " min of game time, kills " + s.Kills + ", merges " + s.Merges
            + ", evolves " + s.Evolves + ", spits " + s.Spits + ", +" + run.Earned.Coins + " coins. " + Summary());
    }

    private static string Summary()
    {
        if (_runs == 0) return "No run finished.";
        var sb = new StringBuilder();
        sb.Append(_wins).Append(" won of ").Append(_runs).Append(" runs");
        if (_lostAt.Count > 0)
        {
            sb.Append(", lost at waves ");
            for (int i = 0; i < _lostAt.Count; i++) sb.Append(i > 0 ? ", " : "").Append(_lostAt[i]);
        }
        return sb.Append('.').ToString();
    }

    private static string Label(int chapter, bool hard) => UiFormat.ChapterLabel(chapter) + (hard ? " Nightmare" : "");
}
