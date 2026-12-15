using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Play tab (demo Menu.playHTML): Normal / Nightmare over the jaws (Nightmare locked until it is open
// for the chapter), the chapter picture seen through the jaws, chapter carousel (arrows, swipe), the
// chapter chests and the AFK rewards side by side, PLAY; Daily Login on the picture's left edge. Kept short on purpose: the horde, the blurb and the reward multiplier
// live in the chapter's unlock news, the wave track in the chest popup. A run an app closed mid-run left is not a
// CONTINUE here any more: the menu offers it in a popup as it opens (OfferResume, 2026-11-11, the user's call).
// Motion: a chapter change slides the new picture in behind the teeth (the old one out, SceneOld) and pops the
// title; a light streak crosses PLAY; the lit mode plate and a chest badge pop as they come on.
public class PlayPage : MenuPage
{
    [Header("Picture")]
    [SerializeField] private Image _scene;
    // A copy of the picture a chapter change leaves, sliding out (hidden between changes).
    [SerializeField] private Image _sceneOld;
    // Slide with the new picture: the locked dim and the lock box.
    [SerializeField] private RectTransform[] _slideWith;
    [SerializeField] private GameObject _lockedDim;
    [SerializeField] private SwipeArea _swipe;
    [SerializeField] private GameObject _lockBox;
    [SerializeField] private TMP_Text _lockText;
    [Header("Mode")]
    [SerializeField] private Button _normal;
    [SerializeField] private GameObject _normalOn;
    [SerializeField] private TMP_Text _normalLabel;
    [SerializeField] private Button _nightmare;
    [SerializeField] private GameObject _nightmareOn;
    [SerializeField] private TMP_Text _nightmareLabel;
    // the skull once Nightmare is open, a lock before
    [SerializeField] private GameObject _nightmareSkull;
    [SerializeField] private GameObject _nightmareLock;
    [Header("Chapter")]
    [SerializeField] private TMP_Text _kicker;
    [SerializeField] private TMP_Text _chapterName;
    [SerializeField] private Button _prev;
    [SerializeField] private Button _next;
    [SerializeField] private CanvasGroup _prevGroup;
    [SerializeField] private CanvasGroup _nextGroup;
    // The kicker and the name: they pop again on a chapter change.
    [SerializeField] private UiEnter[] _titleEnter;
    [Header("Chests")]
    [SerializeField] private Button _chests;
    [SerializeField] private CanvasGroup _chestsGroup;
    [SerializeField] private Image _chestArt;
    [SerializeField] private UiLoop _chestBob;
    [SerializeField] private GameObject _chestBadge;
    [SerializeField] private TMP_Text _chestBadgeText;
    [SerializeField] private TMP_Text _chestInfo;
    [Header("AFK")]
    // "Patrol", left of the chests (AfkManager, AfkDialog; 2026-12-07, the user's Figma; named after the Figma
    // "Patrol (AFK Reward)" on 2026-12-14): gold and bobbing with a "!" while the
    // pile can be claimed. Always there: until the feature opens (chapter 3 beaten) it is locked (the art tinted
    // under a lock, the label muted) and a tap says how to open it.
    [SerializeField] private Button _afk;
    [SerializeField] private Image _afkArt;
    [SerializeField] private GameObject _afkLock;
    [SerializeField] private UiLoop _afkBob;
    [SerializeField] private GameObject _afkBadge;
    [SerializeField] private TMP_Text _afkInfo;
    [SerializeField] private Color _lockedArt;
    [SerializeField] private Color _lockedInfo;
    [Header("Modes")]
    // Beside PLAY (the user's call, 2026-12-09, after a reference's Modes button): opens the Modes list (ModesDialog), the
    // Tower and the modes to come. Always there, as AFK's is (the user's call, 2026-12-14): until the Modes open (the Tower's
    // gate, chapter 4 beaten) it is locked (the art tinted under a lock, the label muted) and a tap says "Unlocks after beating
    // Chapter 4" (ModesDialog.ShutText). Open: a red "!" and a bob while a mode can be played (the Tower: open, and a ticket in store or a
    // climb to carry on).
    [SerializeField] private Button _modes;
    [SerializeField] private UiLoop _modesBob;
    [SerializeField] private GameObject _modesBadge;
    [SerializeField] private TMP_Text _modesInfo;
    // The button's picture: tinted while it is locked, what flies in the unlock reveal and where it lands.
    [SerializeField] private Image _modesArt;
    [SerializeField] private GameObject _modesLock;
    [Header("Daily Login")]
    // On the picture's left edge, under the Prev arrow (DailyLoginManager, DailyLoginDialog; 2026-12-07, the user's Figma):
    // gold and bobbing with a "!" while today's claim is open; not there at all until the feature opens (the second app
    // launch; the user's call, 2026-12-04: not dimmed).
    [SerializeField] private Button _daily;
    [SerializeField] private UiLoop _dailyBob;
    [SerializeField] private GameObject _dailyBadge;
    [SerializeField] private TMP_Text _dailyInfo;
    // Under the label once today's is claimed: the time to the next day ("11h 59m").
    [SerializeField] private TMP_Text _dailyTimer;
    [Header("Start")]
    [SerializeField] private Button _start;
    [SerializeField] private Image _startBg;
    [SerializeField] private TMP_Text _startLabel;
    // The light streak across PLAY (not across LOCKED).
    [SerializeField] private UiLoop _startShine;
    // PLAY and the resume popup's Continue go into the run through it (on UIRoot, not in the page).
    [SerializeField] private DiveCurtain _dive;
    [Header("Look")]
    [SerializeField] private Sprite _chestLock;
    [SerializeField] private Sprite _chestReady;
    [SerializeField] private Sprite _chestOpen;
    [SerializeField] private Sprite _startNormal;
    [SerializeField] private Sprite _startHard;
    [SerializeField] private Sprite _startLocked;
    [SerializeField] private Color _modeOnLabel;
    [SerializeField] private Color _modeOnHardLabel;
    [SerializeField] private Color _modeOffLabel;
    [SerializeField] private Color _startLabelNormal;
    [SerializeField] private Color _startLabelHard;
    [SerializeField] private Color _chestInfoIdle;
    [SerializeField] private Color _chestInfoReady;
    [SerializeField] private float _disabledArrowAlpha;
    [SerializeField] private float _disabledAlpha;
    [Header("Motion")]
    // The pictures' travel on a chapter change (the frame's width) and its time.
    [SerializeField] private float _slide;
    [SerializeField] private float _slideTime;
    // The lit mode plate and a chest badge that come on pop in over this.
    [SerializeField] private float _popTime;

    private float _sceneX;
    private Color _afkArtOpen;
    private Color _modesArtOpen;
    private float[] _slideWithX;
    // The mode the plates showed last (null: none yet).
    private bool? _shownHard;

    protected override void OnInit()
    {
        _sceneX = _scene.rectTransform.anchoredPosition.x;
        _slideWithX = new float[_slideWith.Length];
        for (int i = 0; i < _slideWith.Length; i++) _slideWithX[i] = _slideWith[i].anchoredPosition.x;
        _sceneOld.gameObject.SetActive(false);
        _normal.onClick.AddListener(() => SetMode(false));
        _nightmare.onClick.AddListener(() => SetMode(true));
        _prev.onClick.AddListener(() => Go(-1));
        _next.onClick.AddListener(() => Go(1));
        _swipe.Swiped += Go;
        _swipe.Clicked += () =>
        {
            if (Ctx.Chapters.Unlocked(Menu.CurrentChapter)) return;
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(LockText(Menu.CurrentChapter), true);
        };
        _chests.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); Ctx.Dialogs.Chests.Show(Menu); });
        _daily.onClick.AddListener(DailyPressed);
        _afk.onClick.AddListener(AfkPressed);
        _modes.onClick.AddListener(ModesPressed);
        _afkArtOpen = _afkArt.color;
        _modesArtOpen = _modesArt.color;
        _start.onClick.AddListener(StartPressed);
    }

    // ---- input
    // Only open chapters can be shown (the user's call, 2026-11-10): an arrow or a swipe toward a locked one says
    // how to open it instead.
    private void Go(int d)
    {
        int i = Menu.Chapter + d;
        if (i < 0 || i >= Ctx.Data.Chapters.Count) return;
        var ch = Ctx.Data.Chapters[i];
        if (!Ctx.Chapters.Unlocked(ch))
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(LockText(ch), true);
            return;
        }
        UiSfx.Play(UiSfx.Tab);
        _sceneOld.sprite = _scene.sprite;
        Menu.Select(i, Menu.HardWanted);
        SlideIn(d);
    }

    // The old picture slides out to the side the finger went, the new one comes in from the other.
    private void SlideIn(int d)
    {
        var old = _sceneOld.rectTransform;
        var now = _scene.rectTransform;
        DOTween.Kill(old);
        _sceneOld.gameObject.SetActive(true);
        Move(old, _sceneX, _sceneX - d * _slide).OnComplete(() => _sceneOld.gameObject.SetActive(false));
        Move(now, _sceneX + d * _slide, _sceneX);
        for (int i = 0; i < _slideWith.Length; i++) Move(_slideWith[i], _slideWithX[i] + d * _slide, _slideWithX[i]);
        foreach (var e in _titleEnter) e.Play();
    }

    private Tween Move(RectTransform rt, float from, float to)
    {
        DOTween.Kill(rt);
        rt.anchoredPosition = new Vector2(from, rt.anchoredPosition.y);
        return rt.DOAnchorPosX(to, _slideTime).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
    }

    private void SetMode(bool hard)
    {
        var ch = Menu.CurrentChapter;
        if (hard && !Menu.HardOpen)
        {
            string why = NightmareShut(Ctx, Ctx.Chapters.HardOpen(ch), Menu.Chapter);
            if (why == null) return;
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(why, true);
            return;
        }
        if (Menu.Hard == hard) return;
        UiSfx.Play(hard ? UiSfx.Hex : UiSfx.Tap);
        Menu.Select(Menu.Chapter, hard);
    }

    private void DailyPressed()
    {
        UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.DailyLogin.Show();
    }

    private void AfkPressed()
    {
        if (!AfkShown)
        {
            // open, its unlock reveal still to land (the menu has just opened): the icon is coming, nothing to say
            if (Ctx.Afk.IsOpen) return;
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(AfkShut(), true);
            return;
        }
        UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.Afk.Show(null);
    }

    // Open and shown open: not while its unlock reveal is queued or flying (MenuScreen.AfkHeld).
    private bool AfkShown => Ctx.Afk.IsOpen && !Menu.AfkHeld;

    private string AfkShut()
    {
        var gate = Ctx.Afk.Gate;
        return gate == null ? "Coming soon"
            : "Unlocks after beating " + UiFormat.Hi(UiFormat.ChapterLabel(Ctx.Data.ChapterIndex(gate.Id)));
    }

    // Locked until the feature opens (AfkManager.IsOpen) and its unlock reveal lands, never hidden (the user's Figma,
    // 2026-12-07).
    private void RefreshAfk()
    {
        _afk.gameObject.SetActive(Ctx.Afk.Enabled);   // the feature switched off (AfkManager._enabled): no button
        if (!Ctx.Afk.Enabled) return;
        bool open = AfkShown;
        bool ready = open && Ctx.Afk.Ready;
        _afkLock.SetActive(!open);
        _afkArt.color = open ? _afkArtOpen : _lockedArt;
        _afkBob.Play(ready);
        Badge(_afkBadge, ready);
        _afkInfo.color = !open ? _lockedInfo : ready ? _chestInfoReady : _chestInfoIdle;
    }

    // A tap on the locked button says how it opens. Open, with its unlock reveal still to land (MenuScreen.ModesHeld): nothing to say.
    private void ModesPressed()
    {
        if (!Ctx.Tower.ModesOpen)
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(ModesDialog.ShutText(Ctx.Tower.Gate, Ctx.Data), true);
            return;
        }
        if (Menu.ModesHeld) return;
        UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.Modes.Show();
    }

    // Locked until the Modes open (TowerManager.ModesOpen: chapter 4 beaten) and, for the win that opened them, until the unlock
    // reveal's icon has landed on it (MenuScreen.ModesHeld), never hidden (the user's call, 2026-12-14). Lit while a mode can be played:
    // the Tower is open, with a ticket in store or a climb that lives (TowerManager).
    private void RefreshModes()
    {
        var tower = Ctx.Tower;
        _modes.gameObject.SetActive(tower.Enabled);   // the Modes switched off (TowerManager._enabled): no button
        if (!tower.Enabled) return;
        bool open = tower.ModesOpen && !Menu.ModesHeld;
        bool ready = open && (tower.HasClimb || tower.HasTicket);
        _modesLock.SetActive(!open);
        _modesArt.color = open ? _modesArtOpen : _lockedArt;
        _modesBob.Play(ready);
        Badge(_modesBadge, ready);
        _modesInfo.color = !open ? _lockedInfo : ready ? _chestInfoReady : _chestInfoIdle;
    }

    // Off until the feature opens (DailyLoginManager.IsOpen); it sits on the picture, out of any layout.
    private void RefreshDaily()
    {
        bool open = Ctx.DailyLogin.IsOpen;
        _daily.gameObject.SetActive(open);
        if (!open) return;
        bool ready = Ctx.DailyLogin.CanClaim;
        _dailyBob.Play(ready);
        Badge(_dailyBadge, ready);
        _dailyInfo.color = ready ? _chestInfoReady : _chestInfoIdle;
        _dailyTimer.gameObject.SetActive(!ready);
        TickDaily();
    }

    // The countdown under the button (a check a second, from Update); at 0 the day turns and the manager redraws the menu.
    private void TickDaily()
    {
        if (!_dailyTimer.gameObject.activeSelf) return;
        _dailyTimer.text = DailyLoginDialog.Countdown(Ctx.DailyLogin.UntilNext);
    }

    // A check a second while the page is up: the Daily Login countdown, and the AFK pile coming ready (it grows with
    // the clock, no event says so). The AFK popup still opens by itself once a launch too (MenuScreen.GreetSteps).
    private float _tick;

    private void Update()
    {
        _tick -= Time.unscaledDeltaTime;
        if (_tick > 0f) return;
        _tick = 1f;
        if (Ctx == null) return;
        TickDaily();
        RefreshAfk();
        RefreshModes();
    }

    // PLAY, for the first-run guide's hand.
    public RectTransform StartButton => (RectTransform)_start.transform;

    // The Modes reveal: the picture that flies, where it lands (the button's art, under the lock until it has) and the button that hops.
    public Sprite ModesSprite => _modesArt.sprite;
    public RectTransform ModesIcon => _modesArt.rectTransform;
    public RectTransform ModesButton => (RectTransform)_modes.transform;

    // Where the Nightmare reveal's skull lands (the lock while it is held, the skull after) and the toggle half that hops.
    public RectTransform NightmareIcon => (RectTransform)(_nightmareSkull.activeSelf ? _nightmareSkull : _nightmareLock).transform;
    public RectTransform NightmareButton => (RectTransform)_nightmare.transform;

    // The AFK rewards' unlock reveal (MenuScreen.RevealAfk): the button's icon and name, where the icon lands (the art,
    // under the lock till then) and the button that hops.
    public Sprite AfkIcon => _afkArt.sprite;
    public string AfkName => _afkInfo.text;
    public RectTransform AfkArt => _afkArt.rectTransform;
    public RectTransform AfkButton => (RectTransform)_afk.transform;

    private RunSave SavedRun => Ctx.Save.File.Run;

    // demo Menu.start. A saved run is never written over: PLAY pressed before the menu offered it offers it now.
    private void StartPressed()
    {
        var ch = Menu.CurrentChapter;
        if (!Ctx.Chapters.Unlocked(ch) || _dive.Playing) return;
        UiSfx.Play(UiSfx.Tap);
        if (SavedRun != null)
        {
            OfferResume(null);
            return;
        }
        int chapter = Menu.Chapter;
        bool hard = Menu.Hard;
        Dive(ch, () => Ctx.Game.StartRun(chapter, hard));
    }

    // The resume popup for the run an app closed mid-run left. Continue bites back into it, on its chapter and mode
    // (the menu opens on them, MenuScreen.Open; a swipe meanwhile is undone); Abandon drops it, then onAbandoned runs
    // and the menu stays as it is, with PLAY.
    public void OfferResume(System.Action onAbandoned)
    {
        var run = SavedRun;
        if (run == null || _dive.Playing) return;
        Ctx.Dialogs.Resume.Show(run,
            () =>
            {
                int chapter = Ctx.Data.ChapterIndex(run.Chapter);
                if (Menu.Chapter != chapter || Menu.Hard != run.Hard) Menu.Select(chapter, run.Hard);
                Dive(Menu.CurrentChapter, () => { if (!Ctx.Game.ContinueRun()) Ctx.Toast.Show("The saved run could not be loaded", true); });
            },
            () =>
            {
                Ctx.Game.AbandonSavedRun();
                onAbandoned?.Invoke();
            });
    }

    // Into the run with a bite on the chapter's heroes; the run starts once the screen is dark.
    private void Dive(ChapterDef ch, System.Action start) => _dive.Play(Ctx.Art.Scene(ch.ArtId), start);

    // Why Nightmare cannot be picked yet, for this toggle and the chest popup's tab: beating chapter 4 opens it
    // (ChapterManager.HardGate), else winning the chapter on Normal. Null when it is open and only its reveal is still to
    // play (MenuScreen.HardHeld) as the menu has just opened: nothing to say. Held for the first-run guide's second run,
    // it says so.
    public static string NightmareShut(UiContext ctx, bool opened, int chapter)
    {
        if (opened) return TutorialRuntime.HoldsNightmare ? "Nightmare opens after your second run" : null;
        var gate = ctx.Chapters.HardGate;
        return gate != null
            ? "Nightmare unlocks after beating " + UiFormat.Hi(UiFormat.ChapterLabel(ctx.Data.ChapterIndex(gate.Id)))
            : "Win " + UiFormat.Hi(UiFormat.ChapterLabel(chapter)) + " on Normal to open Nightmare";
    }

    private string LockText(ChapterDef ch) =>
        "Clear wave " + ch.UnlockWave + " of " + UiFormat.Hi(UiFormat.ChapterLabel(Ctx.Data.ChapterIndex(ch.UnlockChapter)));

    // ---- redraw
    public override void Refresh()
    {
        var data = Ctx.Data;
        var chapters = Ctx.Chapters;
        var ch = Menu.CurrentChapter;
        int idx = Menu.Chapter;
        bool open = chapters.Unlocked(ch), hardOpen = Menu.HardOpen, hard = Menu.Hard;
        var at = Ctx.MetaRules.ChestAt;

        // picture
        _scene.sprite = Ctx.Art.Stage(ch.ArtId);
        _lockedDim.SetActive(!open);
        _lockBox.SetActive(!open);
        if (!open) _lockText.text = LockText(ch);

        // mode: Nightmare shows locked until it is open and its reveal has landed (a tap on it says how to open it)
        _nightmareSkull.SetActive(hardOpen);
        _nightmareLock.SetActive(!hardOpen);
        _normalOn.SetActive(!hard);
        _nightmareOn.SetActive(hard);
        if (_shownHard.HasValue && _shownHard.Value != hard)
            UiTween.Pop((hard ? _nightmareOn : _normalOn).transform, _popTime, 0f, 0.8f);
        _shownHard = hard;
        _normalLabel.color = hard ? _modeOffLabel : _modeOnLabel;
        _nightmareLabel.color = hard ? _modeOnHardLabel : _modeOffLabel;

        // chapter header + carousel: no arrow where no chapter is, a dim one toward a locked chapter (a tap says how
        // to open it)
        _kicker.text = "CHAPTER " + (idx + 1);
        _chapterName.text = ch.Name;
        Arrow(_prev, _prevGroup, idx, -1);
        Arrow(_next, _nextGroup, idx, 1);

        // chests: the chest and its name, gold while one is ready in any open chapter, either mode (the popup lists
        // them all; the badge counts them, as the Play tab's does); open once this chapter's are all opened
        int ready = open ? Ctx.Chests.ReadyCount() : 0, opened = 0;
        for (int i = 0; i < at.Count; i++)
            if (Ctx.Chests.StateOf(ch, hard, i) == ChestState.Opened) opened++;
        _chests.interactable = open;
        _chestsGroup.alpha = open ? 1f : _disabledAlpha;
        _chestArt.sprite = ready > 0 ? _chestReady : opened == at.Count ? _chestOpen : _chestLock;
        _chestBob.Play(ready > 0);
        Badge(_chestBadge, ready > 0);
        if (ready > 0) _chestBadgeText.text = ready.ToString();
        _chestInfo.color = ready > 0 ? _chestInfoReady : _chestInfoIdle;
        RefreshDaily();
        RefreshAfk();
        RefreshModes();

        // start
        _start.interactable = open;
        _startShine.Play(open);
        _startBg.sprite = !open ? _startLocked : hard ? _startHard : _startNormal;
        _startLabel.color = hard ? _startLabelHard : _startLabelNormal;
        _startLabel.text = open ? "PLAY" : "LOCKED";
    }

    // A badge pops as it comes on.
    private void Badge(GameObject badge, bool on)
    {
        if (on && !badge.activeSelf && isActiveAndEnabled) UiTween.Pop(badge.transform, _popTime);
        badge.SetActive(on);
    }

    // The arrow from chapter `from` toward `step`: none where no chapter is, dim toward a locked one. No chest "!" on
    // the arrows or the mode toggle since 2026-11-26 (the user's call): the chest popup lists every chapter and both
    // modes, so the Chests button's badge alone leads to them.
    private void Arrow(Button arrow, CanvasGroup group, int from, int step)
    {
        var all = Ctx.Data.Chapters;
        int chapter = from + step;
        bool there = chapter >= 0 && chapter < all.Count;
        arrow.gameObject.SetActive(there);
        if (!there) return;
        group.alpha = Ctx.Chapters.Unlocked(all[chapter]) ? 1f : _disabledArrowAlpha;
    }
}
