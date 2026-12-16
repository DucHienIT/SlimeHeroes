using System;
using System.Collections.Generic;
using UnityEngine;

// The runes (the user's calls, 2026-12-15, in Equipment's old place): a rune is bought with coins at a price that climbs
// with each one (a random kind, at a tier the table weighs); RuneTableAsset.FuseCount runes of one kind and tier fuse
// into one of the next tier; up to six slots, opening with the account level, hold one rune each, one of a kind. The
// runes in the open slots are what a run gets (Bonus). The Rune tab opens with chapter OpenChapter's first win; the menu
// reveals it once (MenuScreen.RevealRunes), which gives a Tier 1 GiftId rune. A player action saves and raises Changed.
public class RuneManager : MonoBehaviour
{
    // A bag stack on the page: one kind at one tier, Count of it.
    public struct Stack
    {
        public RuneDef Def;
        public int Tier;
        public int Count;
    }

    [SerializeField] private RuneTableAsset _table;
    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;
    [SerializeField] private AccountManager _account;
    [SerializeField] private ChapterManager _chapters;

    private readonly Rng _rng = new Rng();

    public event Action Changed;

    public RuneTableAsset Table => _table;
    private MetaSave P => _save.Meta;
    private static int TopTier => RuneTableAsset.Tiers - 1;

    // A rune and tier as the save keys it: "power:0".
    public static string Key(string id, int tier) => id + ":" + tier;

    public static bool Parse(string key, out string id, out int tier)
    {
        id = null;
        tier = 0;
        if (string.IsNullOrEmpty(key)) return false;
        int at = key.LastIndexOf(':');
        if (at <= 0 || !int.TryParse(key.Substring(at + 1), out tier)) return false;
        id = key.Substring(0, at);
        return true;
    }

    // ---- the tab's unlock
    // A win of chapter OpenChapter, either mode, or of any chapter after it (the loops too).
    public bool Open
    {
        get
        {
            int from = _table.OpenChapter - 1;
            if (from < 0) return true;
            var chapters = _database.Data.Chapters;
            for (int i = from; i < chapters.Count; i++)
                if (_chapters.Best(chapters[i], false).Wins > 0 || _chapters.Best(chapters[i], true).Wins > 0) return true;
            return false;
        }
    }

    // Open, and the reveal has not played yet: the tab keeps its lock until it lands.
    public bool RevealDue => Open && !P.RunesShown;

    // The reveal landed: the tab opens, with its gift in the bag.
    public void MarkShown()
    {
        if (P.RunesShown) return;
        P.RunesShown = true;
        if (_table.Find(_table.GiftId) != null) Add(_table.GiftId, 0, 1);
        _save.Write();
        Changed?.Invoke();
    }

    // ---- slots
    public int SlotCount => _table.SlotCount;
    public int SlotLevel(int slot) => _table.SlotLevel(slot);
    public bool SlotOpen(int slot) => slot >= 0 && slot < SlotCount && _account.Level >= SlotLevel(slot);

    public int OpenSlots
    {
        get
        {
            int n = 0;
            for (int i = 0; i < SlotCount; i++) if (SlotOpen(i)) n++;
            return n;
        }
    }

    // The rune in a slot; false (def null) when it is empty.
    public bool Slotted(int slot, out RuneDef def, out int tier)
    {
        def = null;
        tier = 0;
        if (slot < 0 || slot >= P.RuneSlots.Count || !Parse(P.RuneSlots[slot], out string id, out tier)) return false;
        def = _table.Find(id);
        return def != null;
    }

    // The slot holding a rune of this kind, or -1.
    public int SlotOf(string id)
    {
        for (int i = 0; i < P.RuneSlots.Count; i++)
            if (Parse(P.RuneSlots[i], out string s, out _) && s == id) return i;
        return -1;
    }

    // ---- the bag (the slotted runes are not in it)
    public int Count(string id, int tier) => P.Runes.TryGetValue(Key(id, tier), out int n) ? n : 0;

    // The bag's stacks, best tier first, then in the table's order.
    public void Stacks(List<Stack> into)
    {
        into.Clear();
        var runes = _table.Runes;
        for (int t = TopTier; t >= 0; t--)
            for (int i = 0; i < runes.Count; i++)
            {
                int n = Count(runes[i].Id, t);
                if (n > 0) into.Add(new Stack { Def = runes[i], Tier = t, Count = n });
            }
    }

    private void Add(string id, int tier, int n)
    {
        string key = Key(id, tier);
        int now = (P.Runes.TryGetValue(key, out int had) ? had : 0) + n;
        if (now > 0) P.Runes[key] = now;
        else P.Runes.Remove(key);
    }

    // ---- buy
    public int Price => _table.Price(P.RunesBought);
    public bool CanAfford => _coins.Coins >= Price;

    // Pays and saves; false (nothing bought) when the wallet is short.
    public bool TryBuy(out RuneDef def, out int tier) => TryBuy(_rng, out def, out tier);

    public bool TryBuy(Rng rng, out RuneDef def, out int tier)
    {
        def = null;
        tier = 0;
        var runes = _table.Runes;
        if (runes.Count == 0 || !_coins.TrySpend(Price)) return false;
        P.RunesBought++;
        tier = _table.BuyTiers.Count > 0 ? Mathf.Clamp(rng.WeightedIndex(_table.BuyTiers), 0, TopTier) : 0;
        def = runes[Mathf.Clamp((int)Math.Floor(rng.Next() * runes.Count), 0, runes.Count - 1)];
        Add(def.Id, tier, 1);
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // ---- fuse
    public int FuseCount => _table.FuseCount;

    public bool CanFuse(string id, int tier) => tier < TopTier && Count(id, tier) >= FuseCount;

    public bool AnyFuse
    {
        get
        {
            var runes = _table.Runes;
            for (int t = 0; t < TopTier; t++)
                for (int i = 0; i < runes.Count; i++)
                    if (CanFuse(runes[i].Id, t)) return true;
            return false;
        }
    }

    // FuseCount of the rune at this tier become one at the next. Saves.
    public bool Fuse(string id, int tier)
    {
        if (!CanFuse(id, tier)) return false;
        Add(id, tier, -FuseCount);
        Add(id, tier + 1, 1);
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // Every fuse there is, lowest tier first, so what one makes can fuse again. Saves once; returns the runes made, best
    // tier first, into `made` (may be null).
    public int FuseAll(List<Stack> made)
    {
        made?.Clear();
        int n = 0;
        var runes = _table.Runes;
        for (int t = 0; t < TopTier; t++)
            for (int i = 0; i < runes.Count; i++)
            {
                string id = runes[i].Id;
                int fused = Count(id, t) / FuseCount;
                if (fused <= 0) continue;
                Add(id, t, -fused * FuseCount);
                Add(id, t + 1, fused);
                n += fused;
            }
        if (n == 0) return 0;
        if (made != null)
        {
            // what the chains ended with: each kind's new top stacks
            for (int t = TopTier; t >= 1; t--)
                for (int i = 0; i < runes.Count; i++)
                {
                    int c = Count(runes[i].Id, t);
                    if (c > 0) made.Add(new Stack { Def = runes[i], Tier = t, Count = c });
                }
        }
        _save.Write();
        Changed?.Invoke();
        return n;
    }

    // ---- slotting
    // Puts one of the bag's runes in a slot: the slot holding its kind (that rune goes back to the bag), else the first
    // open empty slot. False when there is none (every open slot holds another kind) or the bag has none of it.
    public bool TryEquip(string id, int tier)
    {
        if (Count(id, tier) <= 0 || _table.Find(id) == null) return false;
        int slot = SlotOf(id);
        if (slot < 0 || !SlotOpen(slot))
        {
            slot = -1;
            for (int i = 0; i < SlotCount; i++)
                if (SlotOpen(i) && !Slotted(i, out _, out _)) { slot = i; break; }
            if (slot < 0) return false;
        }
        while (P.RuneSlots.Count <= slot) P.RuneSlots.Add("");
        if (Slotted(slot, out var old, out int oldTier)) Add(old.Id, oldTier, 1);
        Add(id, tier, -1);
        P.RuneSlots[slot] = Key(id, tier);
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // The slot's rune goes back to the bag.
    public void Unequip(int slot)
    {
        if (!Slotted(slot, out var def, out int tier)) return;
        Add(def.Id, tier, 1);
        P.RuneSlots[slot] = "";
        _save.Write();
        Changed?.Invoke();
    }

    // A free open slot, for a rune of a kind no slot holds.
    public bool HasFreeSlot
    {
        get
        {
            for (int i = 0; i < SlotCount; i++) if (SlotOpen(i) && !Slotted(i, out _, out _)) return true;
            return false;
        }
    }

    // The bag's rune is better than the slotted one of its kind (a bag cell's red "!").
    public bool Better(string id, int tier)
    {
        int slot = SlotOf(id);
        return slot >= 0 && SlotOpen(slot) && Slotted(slot, out _, out int have) && tier > have;
    }

    // Better, or its kind has none slotted and a slot is free (the tab's red dot).
    public bool Upgrade(string id, int tier) => SlotOf(id) >= 0 ? Better(id, tier) : HasFreeSlot;

    // ---- what a run gets: the runes in the open slots.
    public RuneBonus Bonus()
    {
        var b = new RuneBonus();
        for (int i = 0; i < SlotCount; i++)
            if (SlotOpen(i) && Slotted(i, out var def, out int tier)) b.Add(def.Stat, def.Value(tier));
        return b;
    }

    // ---- the tab's red dot: something to do on the page (a fuse, or a rune to slot or slot up).
    public bool HasNews
    {
        get
        {
            if (!Open || !P.RunesShown) return false;
            if (AnyFuse) return true;
            foreach (var kv in P.Runes)
                if (kv.Value > 0 && Parse(kv.Key, out string id, out int tier) && _table.Find(id) != null && Upgrade(id, tier))
                    return true;
            return false;
        }
    }
}
