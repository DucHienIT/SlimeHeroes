using System;
using DG.Tweening;
using UnityEngine;

// The out-of-run menu (demo menu.js): top bar, the selected tab's page, the 5-tab bar (Encyclopedia = Items and
// Enemies in one page). Holds the chapter / mode the Play tab shows and the Enemies page's chapter filter. Shortly after the
// menu opens, a run an app closed mid-run left is offered (the resume popup), then queued unlock news plays one at a time
// (FeatureReveal). Opening it brings the bars in (_enter) and the page's pieces; a tab switch slides the new page in from
// the old tab's side.
public class MenuScreen : MonoBehaviour
{
    // In tab bar order, left to right (a switch slides from the old tab's side). Equipment holds the Equipment module.
    public enum Tab { Encyclopedia, Equipment, Play, Talents, Quests }

    [SerializeField] private MenuTopBar _top;
    // In Tab order.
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
    // The unlock reveal in flight ("quest", the AFK rewards' "afk", the Modes' "modes", or the first-run guide's "equipment" /
    // "encyclopedia" / "talents"), else null: its tab (the AFK and Modes buttons) keeps its old look (their locks) until the icon lands.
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

    // The AFK rewards are open but their reveal is queued or in flight: the Play page's AFK button keeps its lock and
    // the menu does not offer their popup until the icon lands.
    public bool AfkHeld => _revealing == AfkManager.NewsId || _ctx.Account.HasNews(NewsKind.Feature, AfkManager.NewsId);

    // The Modes button waits for its reveal, queued or in flight: it keeps its lock until the icon has landed on it.
    public bool ModesHeld => _revealing == NewsItem.ModesId || _ctx.Account.HasNews(NewsKind.Feature, NewsItem.ModesId);

    // Unlock news the menu would play now (the first-run guide waits for them).
    public bool NewsWaiting
    {
        get
        {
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
        foreach (var p in _pages) { p.Init(ctx, this); p.gameObject.SetActive(false); }
        _top.Level.onClick.AddListener(() => { UiSfx.Play(UiSfx.Tap); _ctx.Dialogs.Level.Show(); });
        _top.Coins.onClick.AddListener(() => OnTab(Tab.Talents));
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
    // calls `next` once that closes; false = nothing to offer, the next step asks at once. The saved run first
    // (Continue leaves the menu, Abandon goes on), then the Daily Login (once a UTC day from the second app launch,
    // DailyLoginManager.ShouldGreet; the first-run guide waits for it, Greeting), then the AFK rewards (once a launch,
    // AfkManager.ShouldGreet).
    private Func<Action, bool>[] GreetSteps => new Func<Action, bool>[]
    {
        next =>
        {
            if (_ctx.Save.File.Run == null) return false;
            Play.OfferResume(next);
            return true;
        },
        next =>
        {
            // Daily Login: once a UTC day while it is open (the second app launch on) and today's claim is.
            if (!_ctx.DailyLogin.ShouldGreet) return false;
            _ctx.DailyLogin.MarkGreeted();
            _ctx.Dialogs.DailyLogin.Show(next);
            return true;
        },
        next =>
        {
            // not before its unlock reveal has played (it comes after these, with the news)
            if (!_ctx.Afk.ShouldGreet || AfkHeld) return false;
            _ctx.Afk.MarkGreeted();
            _ctx.Dialogs.Afk.Show(next);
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
            if (i != (int)t) _pages[i].gameObject.SetActive(false);
        var page = _pages[(int)t];
        page.Show(fade, Mathf.Sign((int)t - from) * (from == (int)t ? 0f : _pageSlide), _pageSlideTime);
        Refresh();
        page.Enter();
    }

    // A hidden feature (QuestManager.Shown off) keeps its tab, locked whatever the level.
    private bool Hidden(Tab t) => t == Tab.Quests && !_ctx.Quests.Shown;

    // The unlock table (2026-12-04): Equipment after the first run, Talents and the Encyclopedia after the second (shut by
    // the first-run guide until it reveals them: TutorialRuntime.EquipmentShut / TalentsShut / EncyclopediaShut), the
    // Quests after beating chapter Meta.QuestChapter (ChapterManager.QuestsOpen). Each shows its lock alone (no level).
    private bool Locked(Tab t)
    {
        switch (t)
        {
            case Tab.Quests: return Hidden(t) || !_ctx.Chapters.QuestsOpen || _revealing == RevealId(t);
            case Tab.Equipment: return TutorialRuntime.EquipmentShut || _revealing == RevealId(t);
            case Tab.Talents: return TutorialRuntime.TalentsShut || _revealing == RevealId(t);
            case Tab.Encyclopedia: return TutorialRuntime.EncyclopediaShut || _revealing == RevealId(t);
            default: return false;
        }
    }

    // What a tap on a locked tab toasts after its name.
    private string LockText(Tab t)
    {
        if (Hidden(t)) return " coming soon";
        switch (t)
        {
            case Tab.Equipment: return " opens after your first run";
            case Tab.Talents: return " open after your second run";
            case Tab.Encyclopedia: return " opens after your second run";
            case Tab.Quests: return " open after beating " + UiFormat.Hi(UiFormat.ChapterLabel(_ctx.MetaRules.QuestChapter - 1));
            default: return "";
        }
    }

    private int Badge(Tab t)
    {
        switch (t)
        {
            case Tab.Encyclopedia: return EncyclopediaPage.HasNews(_ctx) ? 1 : 0;
            case Tab.Equipment: return _ctx.Equipment.HasNews ? 1 : 0;
            case Tab.Talents: return _ctx.Talents.CanAffordNextDraw ? 1 : 0;
            case Tab.Quests: return _ctx.Quests.ReadyCount();
            default: return _ctx.Chests.ReadyCount();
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
    // The Quests fly onto their tab (it opens). The AFK rewards (2026-12-14, the user's call: an unlock like the
    // Equipment's and the Talents') fly onto the Play page's AFK button, on the Play tab only. A chapter's Nightmare (2026-11-14, the user's call) flies its skull onto
    // the Play tab's Nightmare toggle, on the Play tab only and once the first-run guide's second run is played; till
    // then it waits in the queue. Several waiting play as one, the furthest chapter's (2026-11-15, the user's call: the
    // guide's second run winning chapter 2 too showed chapter 1's reveal, then chapter 2's); the others are dropped.
    // The Enemies open with no reveal (the user's call, 2026-11-13: the first-run guide
    // reveals Equipment there instead): an older save's queued "foe" or chapter news is dropped, as a hidden Quests' is.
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
            if (n.Kind == NewsKind.Hard)
            {
                string id = _ctx.Data.Chapters[FurthestHard()].Id;
                DropHardNews();
                RevealHard(id, next);
            }
            else
            {
                account.DropNews(i);
                if (n.Id == AfkManager.NewsId) RevealAfk(next);
                else if (n.Id == NewsItem.ModesId) RevealModes(next);
                else Reveal(RevealId(Tab.Quests), Tab.Quests, _ctx.Icons.Get("ui", "tab_quest"), _tabs[(int)Tab.Quests].Name, null, next);
            }
            return;
        }
    }

    // Every Nightmare news: the one reveal played stands for them all.
    private void DropHardNews()
    {
        var account = _ctx.Account;
        for (int i = account.NewsCount - 1; i >= 0; i--)
            if (account.NewsAt(i).Kind == NewsKind.Hard) account.DropNews(i);
    }

    // Still worth playing some day: the Quests' (while the feature is shown and open: one queued at level 3 by a save
    // from before they went to chapter 3 is dropped, the chapter's win queues it again), the AFK rewards' while they are
    // open, the Modes' while they are open, an open Nightmare's.
    private bool Kept(NewsItem n)
    {
        if (n.Kind == NewsKind.Feature)
            return n.Id == AfkManager.NewsId ? _ctx.Afk.IsOpen
                : n.Id == NewsItem.ModesId ? _ctx.Tower.ModesOpen
                : n.Id == RevealId(Tab.Quests) && _ctx.Quests.Shown && _ctx.Chapters.QuestsOpen;
        if (n.Kind != NewsKind.Hard) return false;
        int i = _ctx.Data.ChapterIndex(n.Id);
        return i >= 0 && _ctx.Chapters.HardOpen(_ctx.Data.Chapters[i]);
    }

    // The ones that land on the Play page wait for its tab: the AFK rewards' and the Modes', and a Nightmare's (that one for
    // the first-run guide's second run too).
    private bool ShowsNow(NewsItem n)
    {
        if (n.Kind == NewsKind.Hard) return _tab == Tab.Play && !TutorialRuntime.HoldsNightmare;
        if (n.Kind == NewsKind.Feature && (n.Id == AfkManager.NewsId || n.Id == NewsItem.ModesId)) return _tab == Tab.Play;
        return true;
    }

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

    // The AFK rewards' unlock, as the tabs' (FeatureReveal): the button's own icon pops up with "Patrol unlocked!" (the
    // button's label, 2026-12-14) and lands on it, where the lock was; the button opens as it lands (AfkHeld till then).
    private void RevealAfk(Action onDone)
    {
        _revealing = AfkManager.NewsId;
        Refresh();
        _reveal.Play(Play.AfkIcon, Play.AfkName + " unlocked!", Play.AfkArt, Play.AfkButton,
            () =>
            {
                _revealing = null;
                Refresh();
            },
            onDone);
    }

    // The Modes button's unlock (2026-12-14, the user's call: the same effect as the tabs'): its portal icon pops up ("Modes unlocked!")
    // and lands on the button's art, which hops as the lock lifts (PlayPage.RefreshModes keeps the lock on while this is queued or in
    // flight, ModesHeld; the Nightmare toggle's skull lands on its lock the same way).
    private void RevealModes(Action onDone)
    {
        _revealing = NewsItem.ModesId;
        Refresh();
        _reveal.Play(Play.ModesSprite, "Modes unlocked!", Play.ModesIcon, Play.ModesButton,
            () =>
            {
                _revealing = null;
                Refresh();
            },
            onDone);
    }

    // The first-run guide, before its Equipment or Talents lesson (the Encyclopedia's just before the Talents'): the
    // tab's own icon flies onto it ("Equipment unlocked!"), and it opens as it lands. onLanded is where the guide records
    // it; a reveal cut short (a run started) plays again next time.
    public void RevealTab(Tab t, Action onLanded)
    {
        if (!IsOpen || _reveal.Playing) return;
        var tab = _tabs[(int)t];
        Reveal(RevealId(t), t, tab.IconSprite, tab.Name, onLanded, null);
    }

    // "equipment", "talents", "encyclopedia", "quest" (the Quests' news id, NewsItem.Id).
    private static string RevealId(Tab t)
    {
        switch (t)
        {
            case Tab.Equipment: return "equipment";
            case Tab.Talents: return "talents";
            case Tab.Encyclopedia: return "encyclopedia";
            case Tab.Quests: return "quest";
            default: return t.ToString();
        }
    }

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
