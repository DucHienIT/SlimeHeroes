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
    // Paused, or the top star's showcase is up (RunManager.StandsStill): the run stands still.
    public bool Frozen => IsPaused || (Run != null && Run.StandsStill);
    // 1 or 2 (4 and 8 too in the Editor), applied only while fighting.
    public int Speed { get; private set; } = 1;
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
        if (Frozen) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, MaxFrame);
        if (Phase == RunPhase.Fight) dt *= Speed;
        _acc += dt;
        while (_acc >= Step && !Run.StandsStill)
        {
            Run.Tick(Step);
            _acc -= Step;
        }
    }

    // Sending the app to the background mid-fight pauses it. A lost focus alone (a click outside the Game
    // view, a pulled-down notification shade) pauses nothing: the user's call, 2026-12-17.
    private void OnApplicationPause(bool paused)
    {
        if (paused && Phase == RunPhase.Fight) Pause();
    }

    // ---- run flow ----
    public void StartRun(int chapterIndex, bool hard)
    {
        SetPaused(false);
        _acc = 0f;
        Run.NewRun(chapterIndex, hard);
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

    // The FIGHT button's press, before StartWave: the run's first with loot on the shelf only warns that it is sold
    // (RunManager.WarnShelf). True when it warned (the press starts nothing). The Space key does not ask.
    public bool WarnShelf() => TutorialRuntime.AllowsFight && Run.WarnShelf();
    // The reward overlay's tap: an item card's item flies in from the card's picture (`from` its centre, `box` its
    // longer side, logical px).
    public void PickReward(int cardIndex, Vector2 from, float box) => Run.PickReward(cardIndex, from.x, from.y, box);

    // Back to the menu; the run is dropped (RunManager.Quit).
    public void QuitToMenu()
    {
        SetPaused(false);
        Run.Quit();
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
        if (Phase == RunPhase.Menu) return;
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
    public void ToggleSpeed() => Speed = Speed >= MaxSpeed ? 1 : Speed * 2;

    // The showcase freezes every view like a pause does.
    private void RaiseStateChanged()
    {
        Time.timeScale = Frozen ? 0f : 1f;
        StateChanged?.Invoke();
    }

    private void Persist() => _ui.Save.Write();
}
