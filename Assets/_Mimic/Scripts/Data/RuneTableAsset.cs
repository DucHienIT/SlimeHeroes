using System;
using System.Collections.Generic;
using UnityEngine;

// The Rune feature's numbers (the user's calls, 2026-12-15: bought with coins, three of a kind and tier fuse into one of
// the next tier, six slots; 2026-12-16: the Rune tab opens after the second run, and the slots open with chapter wins
// since the account level went): the kinds of rune and their values per tier, the slots, the price, the tiers a bought
// rune comes at. RuneManager reads it.
[CreateAssetMenu(menuName = "Mimic/Rune Table", fileName = "Runes")]
public class RuneTableAsset : ScriptableObject
{
    // Tier 1 (grey) to Tier 6 (purple). A tier is 0-based in code and saves, 1-based on screen.
    public const int Tiers = 6;

    // In the page's order.
    [SerializeField] private List<RuneDef> _runes = new List<RuneDef>();
    [Header("Unlock")]
    // Runs played (won, lost or left) after which the Rune tab opens: 2, after the second run (the user's call, 2026-12-16;
    // a win of chapter 2 until then).
    [SerializeField] private int _openRuns;
    // The rune the tab's unlock gives, at Tier 1, so the first visit has one to slot.
    [SerializeField] private string _giftId;
    [Header("Slots")]
    // 1-based: the chapter whose first win (either mode, or a win of any chapter after it) opens each slot, one per slot,
    // in slot order; 0 = open from the start (ChapterManager.BeatenFrom). The account level each slot opened at until the
    // level went (2026-12-16).
    [SerializeField] private List<int> _slotChapters = new List<int>();
    [Header("Fuse")]
    // Runes of one kind and tier that fuse into one of the next tier.
    [SerializeField] private int _fuseCount;
    [Header("Buy")]
    // A rune costs _buyCost + _buyStep x the runes bought before it, at most _buyMax.
    [SerializeField] private int _buyCost;
    [SerializeField] private int _buyStep;
    [SerializeField] private int _buyMax;
    // The chance weights of the tier a bought rune comes at, Tier 1 first. Its kind is any, evenly.
    [SerializeField] private List<float> _buyTiers = new List<float>();

    private Dictionary<string, RuneDef> _map;

    public IReadOnlyList<RuneDef> Runes => _runes;
    public int OpenRuns => _openRuns;
    public string GiftId => _giftId;
    public int SlotCount => _slotChapters.Count;
    public int FuseCount => Math.Max(2, _fuseCount);
    public List<float> BuyTiers => _buyTiers;

    // The chapter that opens a slot (0: open from the start); past the table, never.
    public int SlotChapter(int slot) => slot >= 0 && slot < _slotChapters.Count ? _slotChapters[slot] : int.MaxValue;

    public int Price(int bought)
    {
        int p = _buyCost + _buyStep * Math.Max(0, bought);
        return _buyMax > 0 ? Math.Min(p, _buyMax) : p;
    }

    // Null for an id the table does not hold (a save from a later table).
    public RuneDef Find(string id)
    {
        if (_map == null || _map.Count != _runes.Count)
        {
            _map = new Dictionary<string, RuneDef>(_runes.Count);
            foreach (var r in _runes) _map[r.Id] = r;
        }
        return id != null && _map.TryGetValue(id, out var d) ? d : null;
    }

    public int IndexOf(string id)
    {
        for (int i = 0; i < _runes.Count; i++) if (_runes[i].Id == id) return i;
        return -1;
    }

    private void OnValidate() => _map = null;

#if UNITY_EDITOR
    // For the tests' own tables and the asset's first fill.
    public void Fill(List<RuneDef> runes, int openRuns, string giftId, List<int> slotChapters, int fuseCount,
        int buyCost, int buyStep, int buyMax, List<float> buyTiers)
    {
        _runes = runes;
        _openRuns = openRuns;
        _giftId = giftId;
        _slotChapters = slotChapters;
        _fuseCount = fuseCount;
        _buyCost = buyCost;
        _buyStep = buyStep;
        _buyMax = buyMax;
        _buyTiers = buyTiers;
        _map = null;
    }
#endif
}
