using System;
using System.Collections.Generic;
using UnityEngine;

// The Rune feature's numbers (the user's calls, 2026-12-15: bought with coins, three of a kind and tier fuse into one of
// the next tier, six slots opening with the account level, the Rune tab opening with chapter 2's first win): the kinds of
// rune and their values per tier, the slots, the price, the tiers a bought rune comes at. RuneManager reads it.
[CreateAssetMenu(menuName = "Mimic/Rune Table", fileName = "Runes")]
public class RuneTableAsset : ScriptableObject
{
    // Tier 1 (grey) to Tier 6 (purple). A tier is 0-based in code and saves, 1-based on screen.
    public const int Tiers = 6;

    // In the page's order.
    [SerializeField] private List<RuneDef> _runes = new List<RuneDef>();
    [Header("Unlock")]
    // 1-based: the chapter whose first win (either mode) opens the Rune tab; a win of any later chapter opens it too.
    [SerializeField] private int _openChapter;
    // The rune the tab's unlock gives, at Tier 1, so the first visit has one to slot.
    [SerializeField] private string _giftId;
    [Header("Slots")]
    // The account level each slot opens at, one per slot, in slot order.
    [SerializeField] private List<int> _slotLevels = new List<int>();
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
    public int OpenChapter => _openChapter;
    public string GiftId => _giftId;
    public int SlotCount => _slotLevels.Count;
    public int FuseCount => Math.Max(2, _fuseCount);
    public List<float> BuyTiers => _buyTiers;

    public int SlotLevel(int slot) => slot >= 0 && slot < _slotLevels.Count ? _slotLevels[slot] : int.MaxValue;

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
    public void Fill(List<RuneDef> runes, int openChapter, string giftId, List<int> slotLevels, int fuseCount,
        int buyCost, int buyStep, int buyMax, List<float> buyTiers)
    {
        _runes = runes;
        _openChapter = openChapter;
        _giftId = giftId;
        _slotLevels = slotLevels;
        _fuseCount = fuseCount;
        _buyCost = buyCost;
        _buyStep = buyStep;
        _buyMax = buyMax;
        _buyTiers = buyTiers;
        _map = null;
    }
#endif
}
