using System;
using DG.Tweening;
using UnityEngine;

// The out-of-run menu (demo menu.js): top bar, the selected tab's page, the 5-tab bar (Encyclopedia = Items and
// Enemies in one page; Rune; Skill Tree; Quests coming soon). Holds the chapter / mode the Play tab shows and the Enemies
// page's chapter filter. Shortly after the menu opens, a run an app closed mid-run left is offered (the resume popup), then
// queued unlock news plays one at a time (FeatureReveal), the Skill Tree's and the Rune tab's own reveals last. Opening it
// brings the bars in (_enter) and the page's pieces; a tab switch slides the new page in from the old tab's side.
public class MenuScreen : MonoBehaviour
{
    // In tab bar order, left to right (a switch slides from the old tab's side). Rune and SkillTree hold the slots
    // Equipment and Talents had, Quests its own (the user's call, 2026-12-15, as those features went). Rune has its page
    // since the same day (RunePage), Skill Tree too (SkillTreePage); Quests none yet.
    public enum Tab { Encyclopedia, Rune, Play, SkillTree, Quests }

    [SerializeField] private MenuTopBar _top;
    // In Tab order. A tab with no page (an empty slot in _pages) is coming soon: locked, and a tap says so.
    [SerializeField] private MenuTab[] _tabs;
    [SerializeField] private MenuPage[] _pages;
    // Plays each unlock news: the feature's icon flies onto its tab.
    [SerializeField] private FeatureReveal _reveal;
    [SerializeField] private float _newsDelay;
    [SerializeField] private float _newsGap;
    [Header("Motion")]
    // The top bar and the tab bar, as the menu opens.
    [SerializeField] private UiEnter[] _enter;
    [SerializeField] private float _pageSlide;
    [SerializeField] private float _pageSlideTime;

    private UiContext _ctx;
    private Tab _tab = Tab.Play;
    // The unlock reveal in flight (the first-run guide's "encyclopedia"), else null: its tab keeps its old look (its lock)
    // until the icon lands.
    private string _revealing;
    // From Open until GreetSteps have all been asked (the news come next).
    private bool _greeting;
    // The chapter id whose Nightmare reveal is in flight (off the queue, not landed yet), else null.
    private string _hardRevealing;
    // False while the menu opens: the top bar shows its numbers as they are instead of counting to them.
    private bool _live;

    public bool IsOpen => gameObject.activeSelf;
    // An unlock reveal owns the screen.
    public bool Revealing => _reveal.Playing;
    // A saved run sits on the open menu: its resume popup is coming or up (the first-run guide waits for it).
    public bool ResumePending => IsOpen && _ctx.Save.File.Run != null;
    // The popups the menu offers as it opens (GreetSteps) are still to come or up: the first-run guide waits for them.
    public bool Greeting => IsOpen && _greeting;
    // For the first-run guide: the tab shown, and a tab's button to point at.
    public Tab CurrentTab => _tab;
    public RectTransform TabRect(Tab t) => (RectTransform)_tabs[(int)t].transform;
    public MenuData Lists { get; private set; }
    public int Chapter { get; private set; }
    public bool HardWanted { get; private set; }
    // "" = all chapters, else a chapter id (the Enemies page's chips).
    public string Filter { get; set; } = "";

    public ChapterDef CurrentChapter => _ctx.Data.Chapters[Chapter];
    // The shown chapter's Nightmare is open and shows open: not while its unlock reveal is still to land (the toggle
    // keeps its lock till then, HardHeld).
    public bool HardOpen => _ctx.Chapters.HardOpen(CurrentChapter) && !HardHeld(CurrentChapter);
    public bool Hard => ShowsHard(CurrentChapter);

    // A chapter shows Nightmare when it is wanted and open there (a chapter change keeps the mode wanted, PlayPage.Go).
    public bool ShowsHard(ChapterDef ch) => HardWanted && _ctx.Chapters.HardOpen(ch) && !HardHeld(ch);

    // The chapter's Nightmare reveal is queued or in flight. Opened by chapter 4 (ChapterManager.HardGate), Nightmare is
    // one for every chapter: any reveal holds them all, wherever the skull lands.
    public bool HardHeld(ChapterDef ch) => _ctx.Chapters.HardGate != null
        ? _hardRevealing != null || FurthestHard() >= 0
        : ch.Id == _hardRevealing || _ctx.Account.HasNews(NewsKind.Hard, ch.Id);

    // Unlock news the menu would play now (the first-run guide waits for them).
    public bool NewsWaiting
    {
        get
        {
            if (SkillRevealNow || RuneRevealNow) return true;
            var account = _ctx.Account;
            for (int i = 0; i < account.NewsCount; i++)
            {
                var n = account.NewsAt(i);
                if (Kept(n) && ShowsNow(n)) return true;
            }
            return false;
        }
    }

    public void Init(UiContext ctx)
    {
        _ctx = ctx;
        Lists = new MenuData(ctx.Data);
        for (int i = 0; i < _tabs.Length; i++)
        {
            var t = (Tab)i;
            _tabs[i].Button.onClick.AddListener(() => OnTab(t));
        }
        foreach (var p in _pages)
        {
            if (p == null) continue;
            p.Init(ctx, this);
            p.gameObject.SetActive(false);
        }
        _top.Level.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); _ctx.Dialogs.Level.Show(); });
        _top.Settings.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); _ctx.Dialogs.Settings.Show(); });
        gameObject.SetActive(false);
    }

    // ---- open / close (demo Menu.open / hide)
    public void Open()
    {
        gameObject.SetActive(true);
        var data = _ctx.Data;
        var chapters = _ctx.Chapters;
        var run = _ctx.Save.File.Run;
        if (run != null)
        {
            Chapter = data.ChapterIndex(run.Chapter);
            HardWanted = run.Hard;
        }
        else if (chapters.Selected >= 0 && chapters.Selected < data.Chapters.Count && chapters.Unlocked(data.Chapters[chapters.Selected]))
        {
            Chapter = chapters.Selected;
            HardWanted = chapters.SelectedHard;
        }
        else Chapter = LastUnlocked();
        // A Nightmare reveal about to play: the menu opens on its chapter, where the skull lands (not on the next chapter
        // a win hands the Play tab to, ChapterManager.SelectAfterWin).
        if (run == null)
        {
            int reveal = HardToReveal();
            if (reveal >= 0) Chapter = reveal;
        }
        _live = false;
        foreach (var e in _enter) e.Play();
        ShowTab(Tab.Play, false);
        _live = true;
        DOTween.Kill(this);
        _greeting = true;
        DOVirtual.DelayedCall(_newsDelay, Greet).SetId(this).SetUpdate(true).SetLink(gameObject);
    }

    // The popups the menu offers as it opens, in this order, then the news. A step opens its popup and returns true, and
    // calls `next` once that closes; false = nothing to offer, the next step asks at once. The saved run (Continue leaves
    // the menu, Abandon goes on). (The Daily Login and the AFK rewards came after it until 2026-12-15.)
    private Func<Action, bool>[] GreetSteps => new Func<Action, bool>[]
    {
        next =>
        {
            if (_ctx.Save.File.Run == null) return false;
            Play.OfferResume(next);
            return true;
        },
    };

    private void Greet() => GreetFrom(0);

    private void GreetFrom(int step)
    {
        if (!IsOpen) return;
        var steps = GreetSteps;
        for (int i = step; i < steps.Length; i++)
        {
            int after = i + 1;
            if (steps[i](() => DOVirtual.DelayedCall(_newsGap, () => GreetFrom(after)).SetId(this).SetUpdate(true).SetLink(gameObject)))
                return;
        }
        _greeting = false;
        NextNews();
    }

    private PlayPage Play => (PlayPage)_pages[(int)Tab.Play];

    public void Hide()
    {
        DOTween.Kill(this);
        _reveal.Kill();
        _revealing = null;
        _hardRevealing = null;
        _greeting = false;
        _ctx.Dialogs.CloseSilently();
        _ctx.Toast.Hide();
        gameObject.SetActive(false);
    }

    private int LastUnlocked()
    {
        int last = 0;
        for (int i = 0; i < _ctx.Data.Chapters.Count; i++) if (_ctx.Chapters.Unlocked(_ctx.Data.Chapters[i])) last = i;
        return last;
    }

    // ---- chapter and mode (demo Menu.select / go / setMode)
    public void Select(int chapter, bool hard)
    {
        Chapter = Mathf.Clamp(chapter, 0, _ctx.Data.Chapters.Count - 1);
        HardWanted = hard;
        // persists the choice; Meta.Changed is not raised, so refresh here
        _ctx.Chapters.Select(Chapter, HardWanted);
        Refresh();
    }

    // ---- tabs
    private void OnTab(Tab t)
    {
        int i = (int)t;
        if (Locked(t))
        {
            UiSfx.Play(UiSfx.Denied);
            _ctx.Toast.Show(_tabs[i].Name + LockText(t), true);
            return;
        }
        if (_tab == t) return;
        UiSfx.Play(UiSfx.Tab);
        // Back on Play from another tab, the latest open chapter shows again (2026-11-12, the user's call): an old
        // chapter browsed to does not stay. The mode wanted is kept.
        // A Nightmare reveal that waited for the Play tab (or for the guide's second run) shows its chapter instead,
        // and plays.
        if (t == Tab.Play)
        {
            int latest = LastUnlocked();
            int reveal = HardToReveal();
            if (reveal >= 0) latest = reveal;
            if (Chapter != latest)
            {
                Chapter = latest;
                _ctx.Chapters.Select(Chapter, HardWanted);
            }
        }
        ShowTab(t, true);
        if (t == Tab.Play && NewsWaiting)
            DOVirtual.DelayedCall(_newsGap, NextNews).SetId(this).SetUpdate(true).SetLink(gameObject);
    }

    // fade: the new page fades in (a tab switch), as the old menu's pages did, sliding in from the old tab's side.
    public void ShowTab(Tab t, bool fade)
    {
        int from = (int)_tab;
        _tab = t;
        for (int i = 0; i < _pages.Length; i++)
            if (i != (int)t && _pages[i] != null) _pages[i].gameObject.SetActive(false);
        var page = _pages[(int)t];
        page.Show(fade, Mathf.Sign((int)t - from) * (from == (int)t ? 0f : _pageSlide), _pageSlideTime);
        Refresh();
        page.Enter();
    }

    // A tab with no page yet (Quests): locked whatever the save.
    private bool Soon(Tab t) => _pages[(int)t] == null;

    // The unlock table (2026-12-04): the Encyclopedia after the second run (shut by the first-run guide until it reveals
    // it: TutorialRuntime.EncyclopediaShut), the Skill Tree right after it (as the Talents were), shut until its own reveal
    // lands (SkillShut). The Rune tab with chapter 2's first win (RuneTableAsset.OpenChapter), shut until its reveal lands
    // (RuneShut). They show their lock alone (no level).
    private bool Locked(Tab t) =>
        Soon(t) || t == Tab.Encyclopedia && (TutorialRuntime.EncyclopediaShut || _revealing == RevealId(t))
        || t == Tab.SkillTree && SkillShut || t == Tab.Rune && RuneShut;

    // The Encyclopedia not revealed yet, or the Skill Tree's own reveal still to land.
    private bool SkillShut => _ctx.Skills == null || TutorialRuntime.EncyclopediaShut || _ctx.Skills.RevealDue;

    // Not won its chapter yet, or won and its reveal still to land.
    private bool RuneShut => _ctx.Runes == null || !_ctx.Runes.Open || _ctx.Runes.RevealDue;

    // What a tap on a locked tab toasts after its name.
    private string LockText(Tab t)
    {
        if (Soon(t)) return " coming soon";
        if (t == Tab.Encyclopedia) return " opens after your second run";
        if (t == Tab.SkillTree)
            return _ctx.Skills != null && !TutorialRuntime.EncyclopediaShut ? " opens in a moment" : " opens after your second run";
        if (t == Tab.Rune)
            return _ctx.Runes != null && _ctx.Runes.Open ? " opens in a moment"
                : " opens after beating Chapter " + (_ctx.Runes != null ? _ctx.Runes.Table.OpenChapter : 2);
        return "";
    }

    private int Badge(Tab t)
    {
        switch (t)
        {
            case Tab.Encyclopedia: return EncyclopediaPage.HasNews(_ctx) ? 1 : 0;
            case Tab.Rune: return _ctx.Runes != null && _ctx.Runes.HasNews ? 1 : 0;
            case Tab.SkillTree: return _ctx.Skills != null && _ctx.Skills.HasNews ? 1 : 0;
            case Tab.Play: return _ctx.Chests.ReadyCount();
            default: return 0;
        }
    }

    // ---- redraw (demo Menu.render)
    public void Refresh()
    {
        if (!IsOpen) return;
        _top.Refresh(_ctx, _live);
        _pages[(int)_tab].Refresh();
        for (int i = 0; i < _tabs.Length; i++)
        {
            var t = (Tab)i;
            bool locked = Locked(t);
            _tabs[i].Set(t == _tab, locked, 0, locked ? 0 : Badge(t));
        }
    }

    // ---- unlock news (demo Menu.news): one reveal at a time, the next after this one's dim has gone.
    // A chapter's Nightmare (2026-11-14, the user's call) flies its skull onto the Play tab's Nightmare toggle, on the Play
    // tab only and once the first-run guide's second run is played; till then it waits in the queue. Several waiting play
    // as one, the furthest chapter's (2026-11-15, the user's call: the guide's second run winning chapter 2 too showed
    // chapter 1's reveal, then chapter 2's); the others are dropped. Any other news an older save queued (the Quests', the
    // AFK rewards', the Modes', a foe's or a chapter's) is dropped unshown.
    // A popup up asks again a beat later: the guide waits for the news (NewsWaiting) and would wait for ever.
    private void NextNews()
    {
        if (!IsOpen || _reveal.Playing) return;
        if (_ctx.Dialogs.IsOpen)
        {
            if (NewsWaiting) DOVirtual.DelayedCall(_newsGap, NextNews).SetId(this).SetUpdate(true).SetLink(gameObject);
            return;
        }
        var account = _ctx.Account;
        for (int i = 0; i < account.NewsCount;)
        {
            var n = account.NewsAt(i);
            if (!Kept(n)) { account.DropNews(i); continue; }
            if (!ShowsNow(n)) { i++; continue; }
            Action next = () => DOVirtual.DelayedCall(_newsGap, NextNews).SetId(this).SetUpdate(true).SetLink(gameObject);
            string id = _ctx.Data.Chapters[FurthestHard()].Id;
            DropHardNews();
            RevealHard(id, next);
            return;
        }
        if (SkillRevealNow) RevealSkills();
        else if (RuneRevealNow) RevealRunes();
    }

    // The Skill Tree's reveal is due (never shown, SkillTreeManager.RevealDue) and can play now: once the first-run guide
    // has revealed the Encyclopedia, which it follows as it lands (RevealTab); a save from before the tree has it on its
    // next menu.
    private bool SkillRevealNow =>
        _ctx.Skills != null && _ctx.Skills.RevealDue && !TutorialRuntime.EncyclopediaShut && _revealing == null;

    // The tab's icon flies onto it ("Skill Tree unlocked!"); as it lands the tab opens (SkillTreeManager.MarkShown). Cut
    // short (a run started), it plays again next time.
    private void RevealSkills()
    {
        var tab = _tabs[(int)Tab.SkillTree];
        Reveal(RevealId(Tab.SkillTree), Tab.SkillTree, tab.IconSprite, tab.Name, () => _ctx.Skills.MarkShown(),
            () => DOVirtual.DelayedCall(_newsGap, NextNews).SetId(this).SetUpdate(true).SetLink(gameObject));
    }

    // The Rune tab's reveal is due (its chapter won, RuneManager.RevealDue) and can play now: on any tab, once the
    // first-run guide has revealed the Encyclopedia (a second run winning chapter 2 has both: the guide's goes first,
    // and this one follows as it lands, RevealTab).
    private bool RuneRevealNow =>
        _ctx.Runes != null && _ctx.Runes.RevealDue && !TutorialRuntime.EncyclopediaShut && _revealing == null;

    // The tab's icon flies onto it ("Rune unlocked!"); as it lands the tab opens and the gift rune goes in the bag
    // (RuneManager.MarkShown). Cut short (a run started), it plays again next time.
    private void RevealRunes()
    {
        var tab = _tabs[(int)Tab.Rune];
        Reveal(RevealId(Tab.Rune), Tab.Rune, tab.IconSprite, tab.Name, () => _ctx.Runes.MarkShown(),
            () => DOVirtual.DelayedCall(_newsGap, NextNews).SetId(this).SetUpdate(true).SetLink(gameObject));
    }

    // Every Nightmare news: the one reveal played stands for them all.
    private void DropHardNews()
    {
        var account = _ctx.Account;
        for (int i = account.NewsCount - 1; i >= 0; i--)
            if (account.NewsAt(i).Kind == NewsKind.Hard) account.DropNews(i);
    }

    // Still worth playing some day: an open Nightmare's.
    private bool Kept(NewsItem n)
    {
        if (n.Kind != NewsKind.Hard) return false;
        int i = _ctx.Data.ChapterIndex(n.Id);
        return i >= 0 && _ctx.Chapters.HardOpen(_ctx.Data.Chapters[i]);
    }

    // A Nightmare's lands on the Play page: it waits for its tab, and for the first-run guide's second run.
    private bool ShowsNow(NewsItem n) => _tab == Tab.Play && !TutorialRuntime.HoldsNightmare;

    // The chapter of the Nightmare reveal that can play on the Play tab, or -1.
    private int HardToReveal() => TutorialRuntime.HoldsNightmare ? -1 : FurthestHard();

    // The furthest chapter with a Nightmare news worth playing, or -1: the one reveal several waiting play as.
    private int FurthestHard()
    {
        var account = _ctx.Account;
        int best = -1;
        for (int i = 0; i < account.NewsCount; i++)
        {
            var n = account.NewsAt(i);
            if (n.Kind == NewsKind.Hard && Kept(n)) best = Mathf.Max(best, _ctx.Data.ChapterIndex(n.Id));
        }
        return best;
    }

    // The skull pops up ("Nightmare unlocked!") and lands on the chapter's toggle, where the lock was; Nightmare is
    // picked as it lands. The page is on the chapter already (Open, OnTab), unless a saved run's chapter was shown.
    private void RevealHard(string chapterId, Action onDone)
    {
        _hardRevealing = chapterId;
        Chapter = _ctx.Data.ChapterIndex(chapterId);
        Refresh();
        _reveal.Play(_ctx.Icons.Get("ui", "nightmare"), "Nightmare unlocked!", Play.NightmareIcon, Play.NightmareButton,
            () =>
            {
                _hardRevealing = null;
                Select(Chapter, true);
            },
            onDone);
    }

    // The first-run guide's EncyclopediaMenu step: the tab's own icon flies onto it ("Encyclopedia unlocked!"), and it
    // opens as it lands. onLanded is where the guide records it; a reveal cut short (a run started) plays again next time.
    public void RevealTab(Tab t, Action onLanded)
    {
        if (!IsOpen || _reveal.Playing) return;
        var tab = _tabs[(int)t];
        // What waited for it (the Skill Tree's reveal, then the Rune tab's) plays next.
        Reveal(RevealId(t), t, tab.IconSprite, tab.Name, onLanded,
            () => DOVirtual.DelayedCall(_newsGap, NextNews).SetId(this).SetUpdate(true).SetLink(gameObject));
    }

    // "encyclopedia", "Rune", "SkillTree".
    private static string RevealId(Tab t) => t == Tab.Encyclopedia ? "encyclopedia" : t.ToString();

    // id stays in _revealing until the icon lands: the tab keeps its old look (lock, no badge) till then.
    private void Reveal(string id, Tab t, Sprite icon, string name, Action onLanded, Action onDone)
    {
        var tab = _tabs[(int)t];
        _revealing = id;
        Refresh();
        _reveal.Play(icon, name + " unlocked!", tab.IconRect, (RectTransform)tab.transform,
            () =>
            {
                onLanded?.Invoke();
                _revealing = null;
                Refresh();
            },
            onDone);
    }
}
