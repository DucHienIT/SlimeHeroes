using System;
using UnityEngine;

// The one entry point of a run: builds it, steps it on a fixed clock, and runs the phase machine
// Menu -> Prep -> Fight -> Reward -> ... -> Over. The meta progression lives in the managers on the UI
// root (_ui, wired on the scene instance like the old TDGameManager.ui); the run pays into them.
// Views drain Run.Feedback in LateUpdate and clear it.
public class MimicGameManager : MonoBehaviour
{
    private const float Step = 1f / 60f;
    // Longest frame the sim will catch up on (the demo clamps dt the same way).
    private const float MaxFrame = 0.05f;

    [SerializeField] private MimicDatabase _database;
    [SerializeField] private UIManager _ui;
    [SerializeField] private RunManager _run;

    private float _acc;

    public GameData Data { get; private set; }
    public UIManager UI => _ui;
    public RunManager Run => _run;
    public RunPhase Phase => Run == null ? RunPhase.Menu : Run.Phase;
    public bool IsPaused { get; private set; }
    // The Rapid Fire booster's rewarded ad is up, or its burst plays (HudHaste): the run stands still and the pause stays
    // shut (the ad sends the app to the background).
    public bool Held { get; private set; }
    // Paused, held, or the revive offer or the top star's showcase is up (RunManager.StandsStill): the run stands still.
    public bool Frozen => IsPaused || Held || (Run != null && Run.StandsStill);
    // 1 or 2 (4 and 8 too in the Editor), applied only while fighting. Above 1 only while x2 is open (SpeedLocked).
    public int Speed { get; private set; } = 1;
    // x2 is paid with a rewarded ad (the user's call, 2026-12-11; Rules.Meta.SpeedAdMinutes, HudTopBar): shut until one is
    // watched, then open for that many minutes of real time (MetaSave.SpeedUntil), in and out of runs and across launches.
    // SpeedAdMinutes 0: always open, no ad.
    public bool SpeedLocked => Data.Rules.Meta.SpeedAdMinutes > 0 && SpeedLeft <= TimeSpan.Zero;
    // Real time x2 stays open; zero when shut (or when it needs no ad).
    public TimeSpan SpeedLeft
    {
        get
        {
            long left = _ui.Save.File.Meta.SpeedUntil - Clock().Ticks;
            return Data.Rules.Meta.SpeedAdMinutes > 0 && left > 0 ? new TimeSpan(left) : TimeSpan.Zero;
        }
    }
    public Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;
    // A finger holds a belly item, its info card or drag ghost up (BellyView sets it). Those are world
    // sprites, under the HUD overlay, so the HUD's wave preview steps aside meanwhile.
    public bool ItemHeld { get; set; }
    // The field still walks into the run's tunnel out of the dark (FieldView sets it); the wave preview waits for it.
    public bool Arriving { get; set; }
    // The belly as this screen draws it (BellyView sets it): the HUD's coins fly up from a belly item (FxKind.Paid).
    public BellyFrame BellyFrame { get; set; }
    public bool HasSavedRun => _ui.Save.File.Run != null;

    // The phase changed, or the run state the overlays show did (demo: G.emit('state')).
    public event Action StateChanged;
    public event Action<bool> PauseChanged;

    private void Awake()
    {
        if (_database == null || _ui == null || _run == null)
        {
            Debug.LogError("[MimicGameManager] MimicDatabase, UIManager or RunManager not assigned");
            enabled = false;
            return;
        }
        Application.targetFrameRate = 60;
        Time.timeScale = 1f;
        Data = _database.Data;
        _run.Init(Data, _ui, new Rng());
        Run.StateChanged += RaiseStateChanged;
        Run.PersistRequested += Persist;
    }

    private void Update()
    {
        // x2's time ran out (SpeedLocked): back to x1, and the button asks for the ad again.
        if (Speed > 1 && SpeedLocked) Speed = 1;
        // A tutorial hold freezes the run like a pause, but the belly's touches stay live (TutorialRuntime).
        if (Frozen || TutorialRuntime.IsHolding) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, MaxFrame);
        if (Phase == RunPhase.Fight) dt *= Speed;
        _acc += dt;
        while (_acc >= Step && !Run.StandsStill)
        {
            Run.Tick(Step);
            _acc -= Step;
        }
    }

    // Leaving the app mid-fight pauses it, as the demo does on blur.
    private void OnApplicationPause(bool paused)
    {
        if (paused && Phase == RunPhase.Fight) Pause();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && Phase == RunPhase.Fight) Pause();
    }

    // ---- run flow ----
    public void StartRun(int chapterIndex, bool hard)
    {
        SetPaused(false);
        Hold(false);
        _acc = 0f;
        Run.NewRun(chapterIndex, hard);
    }

    // The Tower: a climb from the floor the save stands on, a ticket paid. False when it is shut or there is none.
    public bool StartTowerRun()
    {
        SetPaused(false);
        Hold(false);
        _acc = 0f;
        return Run.NewTowerRun();
    }

    // On from a won floor's result to the next ("Next Battle"). False when it is not on offer or costs tickets there are none of.
    public bool TowerProceed()
    {
        _acc = 0f;
        return Run.TowerProceed();
    }

    // The Tower popup's "Next Dungeon": the living climb carries on with its build into its next floor.
    public bool ContinueTowerRun()
    {
        SetPaused(false);
        Hold(false);
        _acc = 0f;
        return Run.ContinueTowerRun();
    }

    public bool ContinueRun()
    {
        SetPaused(false);
        _acc = 0f;
        return Run.ResumeRun();
    }

    // The resume popup's Abandon: the saved run is dropped unplayed. Its coins and XP were paid as they came.
    public void AbandonSavedRun()
    {
        if (!HasSavedRun) return;
        _ui.Save.File.Run = null;
        Persist();
    }

    // The one door to a wave (the FIGHT button, the Space key): the first-run guide keeps it shut until its belly
    // lessons are taken.
    public void StartWave()
    {
        if (!TutorialRuntime.AllowsFight) return;
        Run.StartWave();
    }
    // The reward overlay's tap: an item card's item flies in from the card's picture (`from` its centre, `box` its
    // longer side, logical px).
    public void PickReward(int cardIndex, Vector2 from, float box) => Run.PickReward(cardIndex, from.x, from.y, box);
    public bool Reroll() => Run.Reroll();
    // The draft's reroll, paid once its rewarded ad was watched (RewardOverlay).
    public bool AdReroll() => Run.AdReroll();
    // GET ALL, paid once its rewarded ad was watched (RewardOverlay): card i's item flies in from (fromX[i], fromY[i]), its
    // picture fromBox[i] px on its longer side (logical px; PickReward).
    public bool AdTakeAll(float[] fromX, float[] fromY, float[] fromBox) => Run.AdTakeAll(fromX, fromY, fromBox);

    // Back to the menu; the run is dropped (RunManager.Quit).
    public void QuitToMenu()
    {
        SetPaused(false);
        Hold(false);
        Run.Quit();
    }

    // The game-over x2, paid once its rewarded ad was watched (GameOverOverlay). False when there is nothing to double.
    public bool DoubleRunCoins() => Run.DoubleCoins();

    // The revive offer's two ends: the ad was watched, or the player gave up (the X, or the countdown ran out).
    public void Revive()
    {
        _acc = 0f;
        Run.Revive();
    }
    public void DeclineRevive() => Run.DeclineRevive();

    // The Rapid Fire booster's ad was watched (HudHaste): false when the run no longer offers it.
    public bool StartHaste() => Run.StartHaste();

    // The free belly slots' ad was watched (HudWavePreview): false when this prep no longer offers them.
    public bool TakeSlotAd() => Run.TakeSlotAd();

    // HudHaste stops the run while its ad is up and its burst plays, and lets it go once the booster's icon has landed.
    public void Hold(bool on)
    {
        if (Held == on) return;
        Held = on;
        _acc = 0f;
        Time.timeScale = Frozen ? 0f : 1f;
    }

    // The top star's showcase closed (played out, or tapped): its item flies down into its place and the run goes on.
    public void CloseShowcase()
    {
        _acc = 0f;
        Run.CloseShowcase();
    }

    // The run has walked into its tunnel (HudView): a new chapter's gift shows now (RunManager.ChapterGift).
    public void ShowChapterGift() => Run.ShowChapterGift();

    public void Pause()
    {
        // The revive offer stops the run itself, and the ad it shows sends the app to the background; so does the
        // booster's (Held).
        if (Phase == RunPhase.Menu || Run.ReviveOpen || Held) return;
        SetPaused(true);
    }

    public void Resume() => SetPaused(false);

    // timeScale 0 freezes every view animation and tween at once; the sim runs on its own clock and
    // stops through IsPaused. Anything that must move while paused (the pause popup) uses SetUpdate(true).
    private void SetPaused(bool paused)
    {
        if (IsPaused == paused) return;
        IsPaused = paused;
        Time.timeScale = Frozen ? 0f : 1f;
        PauseChanged?.Invoke(paused);
    }

    // x1 / x2 in a build; the Editor also offers x4 and x8 for playtesting.
#if UNITY_EDITOR
    private const int MaxSpeed = 8;
#else
    private const int MaxSpeed = 2;
#endif
    // Nothing while x2 is shut: the button shows its ad instead (UnlockSpeed).
    public void ToggleSpeed()
    {
        if (SpeedLocked) return;
        Speed = Speed >= MaxSpeed ? 1 : Speed * 2;
    }

    // x2's rewarded ad was watched (HudTopBar): open for Rules.Meta.SpeedAdMinutes from now, and on at once.
    public void UnlockSpeed()
    {
        int minutes = Data.Rules.Meta.SpeedAdMinutes;
        if (minutes <= 0) return;
        _ui.Save.File.Meta.SpeedUntil = Clock().AddMinutes(minutes).Ticks;
        Persist();
        Speed = 2;
    }

    // The revive offer and the showcase freeze every view like a pause does (and so does a hold, Hold).
    private void RaiseStateChanged()
    {
        Time.timeScale = Frozen ? 0f : 1f;
        StateChanged?.Invoke();
    }

    private void Persist() => _ui.Save.Write();
}
