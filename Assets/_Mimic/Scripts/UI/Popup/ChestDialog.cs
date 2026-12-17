using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Chapter chests (demo Menu.showChests): every open chapter's chests in one scrolled list, a row per chapter (ChestRow),
// Normal or Nightmare by the tabs on top (2026-11-26, the user's call, after Route Raid's stage chest popup). Since
// 2026-12-17 (the user's call: "sửa luôn UX cho popup này") a basic popup: a chest is its own button (a ready one opens
// all the chapter's ready chests, a locked one says the wave that opens it), and "Open all" under the list opens every
// ready chest of the mode at once (grey while there is none). It opens on the Play page's mode and scrolls to its
// chapter, unless the chests waiting are elsewhere: then on the mode and the first chapter that has one. An open pays
// out, redraws the rows, and the rewards popup shows the coins over this one.
public class ChestDialog : UiDialog
{
    [Header("Mode")]
    [SerializeField] private Button _normal;
    [SerializeField] private GameObject _normalOn;
    [SerializeField] private TMP_Text _normalLabel;
    [SerializeField] private Button _nightmare;
    [SerializeField] private GameObject _nightmareOn;
    [SerializeField] private TMP_Text _nightmareLabel;
    // the skull once Nightmare is open somewhere, a lock before
    [SerializeField] private GameObject _nightmareSkull;
    [SerializeField] private GameObject _nightmareLock;
    // the red "!" on the other mode's tab while it has a chest ready
    [SerializeField] private GameObject _normalBadge;
    [SerializeField] private GameObject _nightmareBadge;
    [Header("List")]
    [SerializeField] private ScrollRect _scroll;
    // The list's height in the panel: its rows', between these. Past the ceiling the rows scroll (half a row showing
    // says so); the floor keeps one chapter a list, not a strip.
    [SerializeField] private LayoutElement _listSize;
    [SerializeField] private float _minListHeight;
    [SerializeField] private float _maxListHeight;
    [SerializeField] private ChestRow _rowTemplate;
    [Header("Open all")]
    [SerializeField] private Button _openAll;
    [SerializeField] private Image _openAllBg;
    [SerializeField] private TMP_Text _openAllLabel;
    [SerializeField] private Sprite _openAllOn;
    [SerializeField] private Sprite _openAllOff;
    [SerializeField] private string _openAllWord = "Open all";
    // A locked chest's tap: "Clear wave {0} to open".
    [SerializeField] private string _lockedWords = "Clear wave {0} to open";
    // The chests an open opens pop, _openStagger apart.
    [SerializeField] private float _openPop;
    [SerializeField] private float _openStagger;
    [Header("Look")]
    [SerializeField] private Color _modeOnLabel;
    [SerializeField] private Color _modeOnHardLabel;
    [SerializeField] private Color _modeOffLabel;

    private UiRows<ChestRow> _rows;
    // The listed chapters, in order (row i shows chapter _shown[i]).
    private readonly List<int> _shown = new List<int>();
    // The chests one OPEN is opening.
    private readonly List<int> _opening = new List<int>(3);
    private MenuScreen _menu;
    // The chapter the Play page shows.
    private int _chapter;
    private bool _hard;

    protected override void OnInit()
    {
        _rows = new UiRows<ChestRow>(_rowTemplate);
        _normal.onClick.AddListener(() => SetMode(false));
        _nightmare.onClick.AddListener(() => SetMode(true));
        _openAll.onClick.AddListener(OpenAll);
    }

    public void Show(MenuScreen menu)
    {
        _menu = menu;
        _chapter = menu.Chapter;
        _hard = menu.Hard;
        if (ReadyIn(_hard) == 0 && ReadyIn(!_hard) > 0) _hard = !_hard;
        Fill();
        Ctx.Dialogs.Open(this);
        FitList();
        ScrollTo(FocusRow());
    }

    // A chapter has a row in a mode where the Play page could show it: open, and for Nightmare, its Nightmare open
    // and shown open (not while its reveal is still to land, MenuScreen.HardHeld).
    private bool Listed(ChapterDef ch, bool hard) =>
        Ctx.Chapters.Unlocked(ch) && (!hard || (Ctx.Chapters.HardOpen(ch) && !_menu.HardHeld(ch)));

    private bool AnyListed(bool hard)
    {
        var all = Ctx.Data.Chapters;
        for (int i = 0; i < all.Count; i++) if (Listed(all[i], hard)) return true;
        return false;
    }

    private int ReadyIn(bool hard)
    {
        var all = Ctx.Data.Chapters;
        int n = 0;
        for (int i = 0; i < all.Count; i++) if (Listed(all[i], hard)) n += Ctx.Chests.ReadyCount(all[i], hard);
        return n;
    }

    private void Fill()
    {
        var all = Ctx.Data.Chapters;
        _shown.Clear();
        for (int i = 0; i < all.Count; i++) if (Listed(all[i], _hard)) _shown.Add(i);
        for (int i = 0; i < _shown.Count; i++) _rows.Get(i).Bind(Ctx, _shown[i], _hard, Tapped);
        _rows.Trim(_shown.Count);
        DrawMode();
    }

    private void DrawMode()
    {
        bool hardOpen = AnyListed(true);
        _nightmareSkull.SetActive(hardOpen);
        _nightmareLock.SetActive(!hardOpen);
        _normalOn.SetActive(!_hard);
        _nightmareOn.SetActive(_hard);
        _normalLabel.color = _hard ? _modeOffLabel : _modeOnLabel;
        _nightmareLabel.color = _hard ? _modeOnHardLabel : _modeOffLabel;
        _normalBadge.SetActive(_hard && ReadyIn(false) > 0);
        _nightmareBadge.SetActive(!_hard && ReadyIn(true) > 0);
        int ready = ReadyIn(_hard);
        _openAll.interactable = ready > 0;
        _openAllBg.sprite = ready > 0 ? _openAllOn : _openAllOff;
        _openAllLabel.text = ready > 0 ? _openAllWord + " (" + ready + ")" : _openAllWord;
    }

    private void SetMode(bool hard)
    {
        if (hard == _hard) return;
        if (hard && !AnyListed(true))
        {
            string why = PlayPage.NightmareShut(Ctx, Ctx.Chapters.AnyHardOpen, _chapter);
            if (why == null) return;
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(why, true);
            return;
        }
        UiSfx.Play(hard ? UiSfx.Hex : UiSfx.Tap);
        _hard = hard;
        Fill();
        FitList();
        ScrollTo(FocusRow());
    }

    // The Play page's chapter when a chest of it is ready, else the first chapter with one, else the Play page's
    // chapter (the latest open one when it has no row in this mode).
    private int FocusRow()
    {
        int at = _shown.IndexOf(_chapter);
        if (at >= 0 && _rows.Get(at).Ready > 0) return at;
        for (int i = 0; i < _shown.Count; i++) if (_rows.Get(i).Ready > 0) return i;
        return at >= 0 ? at : _shown.Count - 1;
    }

    // The rows are laid out before the list is measured, and the list sized before the panel settles around it.
    private void FitList()
    {
        var content = _scroll.content;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        _listSize.preferredHeight = Mathf.Clamp(content.rect.height, _minListHeight, _maxListHeight);
        LayoutRebuilder.ForceRebuildLayoutImmediate(Panel);
    }

    // Puts the row in the middle of the list, as near as the ends allow.
    private void ScrollTo(int index)
    {
        _scroll.StopMovement();
        var content = _scroll.content;
        var view = _scroll.viewport;
        float scrollable = content.rect.height - view.rect.height;
        if (index < 0 || scrollable <= 1f)
        {
            _scroll.verticalNormalizedPosition = 1f;
            return;
        }
        var row = _rows.Get(index).Rect;
        float h = row.rect.height;
        float top = -row.anchoredPosition.y - (1f - row.pivot.y) * h;
        float fromTop = top - (view.rect.height - h) * 0.5f;
        _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(fromTop / scrollable);
    }

    // A chest's tap. Ready: every ready chest of its chapter opens (Route Raid's TryClaimAll, 2026-11-26, the user's call:
    // three taps for one chapter were too many). Locked: a toast says the wave that opens it. Opened: nothing.
    private void Tapped(ChestRow row, int chest)
    {
        var node = row.Node(chest);
        if (node.State == ChestState.Locked)
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show(string.Format(_lockedWords, node.Wave), true);
            return;
        }
        if (node.State != ChestState.Ready) return;
        int coins = Open(row);
        DrawMode();
        if (coins > 0) Ctx.Dialogs.Rewards.ShowOver(coins);
    }

    // "Open all": every ready chest of the mode, every chapter, at once; one rewards popup for all their coins.
    private void OpenAll()
    {
        int coins = 0;
        for (int i = 0; i < _shown.Count; i++)
        {
            var row = _rows.Get(i);
            if (row.Ready > 0) coins += Open(row);
        }
        DrawMode();
        if (coins > 0) Ctx.Dialogs.Rewards.ShowOver(coins);
    }

    // Opens the row's ready chests: they pay out together (ChestManager.TryOpenAll: one wallet add, one save), the row
    // redraws and the chests just opened pop in turn. The coins it paid.
    private int Open(ChestRow row)
    {
        var ch = Ctx.Data.Chapters[row.Chapter];
        // read before the open writes them: afterwards they look like chests opened long ago
        _opening.Clear();
        for (int i = 0; i < Ctx.Chests.Count; i++)
            if (Ctx.Chests.StateOf(ch, _hard, i) == ChestState.Ready) _opening.Add(i);
        int coins = Ctx.Chests.TryOpenAll(ch, _hard);
        if (coins <= 0) return 0;
        row.Bind(Ctx, row.Chapter, _hard, Tapped);
        for (int k = 0; k < _opening.Count; k++) row.PopArt(_opening[k], _openPop, k * _openStagger);
        return coins;
    }
}
