using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Rune tab (2026-12-15, the user's calls; RuneManager): the six slots on top (open ones hold a rune or wait empty,
// closed ones show the level they open at), the bag under them (one cell per rune and tier, best first), and two buttons
// over the tab bar: BUY (a random rune for coins, at the shown price) and FUSE ALL (only while some three can fuse).
// A tap on a rune opens its popup (RuneDialog: slot it, take it out, fuse three).
public class RunePage : MenuPage
{
    [SerializeField] private RuneSlot[] _slots;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private TMP_Text _bagTitle;
    // One bag cell, inactive in the prefab: the rows are its copies (UiRows).
    [SerializeField] private RuneCell _cell;
    // "Buy runes with coins", while the bag is empty.
    [SerializeField] private GameObject _empty;
    [Header("Buttons")]
    [SerializeField] private Button _buy;
    [SerializeField] private TMP_Text _buyPrice;
    [SerializeField] private Color _priceOk;
    [SerializeField] private Color _priceShort;
    [SerializeField] private Button _fuseAll;
    // A button that comes on, and a cell just bought or fused, pop in.
    [SerializeField] private float _popTime;

    private UiRows<RuneCell> _cells;
    private readonly List<RuneManager.Stack> _stacks = new List<RuneManager.Stack>();
    private readonly List<RuneManager.Stack> _made = new List<RuneManager.Stack>();
    // Cells to pop on the next Refresh (RuneManager.Key): what was just bought or fused.
    private readonly HashSet<string> _pop = new HashSet<string>();

    protected override void OnInit()
    {
        _cells = new UiRows<RuneCell>(_cell);
        for (int i = 0; i < _slots.Length; i++)
        {
            int slot = i;
            _slots[i].Button.onClick.AddListener(() => TapSlot(slot));
        }
        _buy.onClick.AddListener(Buy);
        _fuseAll.onClick.AddListener(FuseAll);
    }

    protected override void OnShown() => _scroll.verticalNormalizedPosition = 1f;

    // The bag's first rune (the best one; the gift on a fresh tab), null with the bag empty: the first-run guide's Rune
    // lesson points at it.
    public RectTransform FirstCell => _cells != null && _stacks.Count > 0 && _cells.Count > 0 ? (RectTransform)_cells.Get(0).transform : null;

    public override void Refresh()
    {
        var runes = Ctx.Runes;
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].gameObject.SetActive(i < runes.SlotCount);
            if (i < runes.SlotCount) _slots[i].Set(Ctx, i);
        }

        runes.Stacks(_stacks);
        int total = 0;
        for (int i = 0; i < _stacks.Count; i++)
        {
            var s = _stacks[i];
            total += s.Count;
            var cell = _cells.Get(i);
            bool news = runes.CanFuse(s.Def.Id, s.Tier) || runes.Better(s.Def.Id, s.Tier);
            cell.Set(Ctx, s, news, () => TapCell(s.Def, s.Tier));
            if (_pop.Remove(RuneManager.Key(s.Def.Id, s.Tier)) && isActiveAndEnabled) UiTween.Pop(cell.transform, _popTime);
        }
        _cells.Trim(_stacks.Count);
        _pop.Clear();
        _bagTitle.text = "Your Runes " + UiFormat.Hi(total.ToString());
        _empty.SetActive(_stacks.Count == 0);

        _buyPrice.text = UiFormat.N(runes.Price);
        _buyPrice.color = runes.CanAfford ? _priceOk : _priceShort;
        bool fuse = runes.AnyFuse;
        if (fuse && !_fuseAll.gameObject.activeSelf && isActiveAndEnabled) UiTween.Pop(_fuseAll.transform, _popTime);
        _fuseAll.gameObject.SetActive(fuse);
    }

    protected override void Cascade(List<Transform> into)
    {
        foreach (var s in _slots) if (s.gameObject.activeSelf) into.Add(s.transform);
        _cells.AddShown(into);
    }

    private void TapSlot(int slot)
    {
        var runes = Ctx.Runes;
        if (!runes.SlotOpen(slot))
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show("Opens after beating " + UiFormat.Hi("Chapter " + runes.SlotChapter(slot)), true);
            return;
        }
        if (!runes.Slotted(slot, out var def, out int tier))
        {
            UiSfx.Play(UiSfx.Tap);
            Ctx.Toast.Show(_stacks.Count > 0 ? "Tap a rune below to slot it" : "Buy a rune to slot it", false);
            return;
        }
        UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.Rune.ShowSlot(slot);
    }

    private void TapCell(RuneDef def, int tier)
    {
        UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.Rune.ShowBag(def, tier, RuneDialog.Opening.Tap);
    }

    private void Buy()
    {
        var runes = Ctx.Runes;
        if (!runes.CanAfford)
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show("Not enough coins", true);
            return;
        }
        if (!runes.TryBuy(out var def, out int tier)) return;
        UiSfx.Play(UiSfx.Upgrade);
        _pop.Add(RuneManager.Key(def.Id, tier));
        Refresh();
        Ctx.Dialogs.Rune.ShowBag(def, tier, RuneDialog.Opening.Bought);
    }

    private void FuseAll()
    {
        int n = Ctx.Runes.FuseAll(_made);
        if (n <= 0) return;
        UiSfx.Play(UiSfx.Merge);
        foreach (var s in _made) _pop.Add(RuneManager.Key(s.Def.Id, s.Tier));
        Refresh();
        Ctx.Toast.Show(n == 1 ? "1 new rune fused!" : n + " new runes fused!", false);
    }
}
