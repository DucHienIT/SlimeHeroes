using System;
using UnityEngine;

// The Encyclopedia's records: Enemies (foes seen and killed) and Items (best star ever owned). Both pay coins once,
// collected by hand in the Encyclopedia: every foe met MetaRules.FoeCoins, every star an item reaches
// MetaRules.ItemStarCoins (found = star 1). What is not collected yet is the cards' red "!".
public class CollectionManager : MonoBehaviour
{
    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;

    public event Action Changed;

    private MetaSave P => _save.Meta;
    private int StarCoins => _database.Data.Rules.Meta.ItemStarCoins;
    public int FoeCoins => _database.Data.Rules.Meta.FoeCoins;

    // Foes met that the game still has: a save from before the roster cut (2026-12-17, 69 foes to 42) keeps the ones
    // since gone, and they count for nothing (no card, no coins).
    public int FoesMet
    {
        get
        {
            var data = _database.Data;
            int n = 0;
            foreach (var type in P.Foes.Keys) if (data.HasEnemy(type)) n++;
            return n;
        }
    }

    public bool FoeSeen(string type) => P.Foes.ContainsKey(type);
    public int FoeKills(string type) => P.Foes.TryGetValue(type, out int k) ? k : 0;

    public int TotalKills
    {
        get
        {
            int n = 0;
            foreach (var k in P.Foes.Values) n += k;
            return n;
        }
    }

    public void SeeFoe(string type)
    {
        if (P.Foes.ContainsKey(type)) return;
        P.Foes[type] = 0;
        Changed?.Invoke();
    }

    public void KillFoe(string type, int n)
    {
        SeeFoe(type);
        P.Foes[type] += n;
        Changed?.Invoke();
    }

    // 0 = never owned.
    public int ItemBest(string id) => P.Items.TryGetValue(id, out int s) ? s : 0;
    public int ItemKinds => P.Items.Count;

    public void NoteItem(string id, int star)
    {
        int best = ItemBest(id);
        if (star <= best) return;
        P.Items[id] = star;
        Changed?.Invoke();
    }

    // ---- item rewards
    // Stars reached and not paid yet (a new item at star 1 = 1; a merge up to a new best adds the stars it passed).
    public int ItemStarsUnpaid(string id) => Math.Max(0, ItemBest(id) - (P.ItemsPaid.TryGetValue(id, out int s) ? s : 0));

    public int ItemCoinsUnpaid(string id) => ItemStarsUnpaid(id) * StarCoins;

    // Items with coins waiting (the Items tab's count).
    public int UnpaidItems
    {
        get
        {
            int n = 0;
            foreach (var kv in P.Items) if (ItemStarsUnpaid(kv.Key) > 0) n++;
            return n;
        }
    }

    public int UnpaidCoins
    {
        get
        {
            int n = 0;
            foreach (var kv in P.Items) n += ItemCoinsUnpaid(kv.Key);
            return n;
        }
    }

    // Pays one item's waiting stars and saves; returns the coins (0 = nothing waiting).
    public int CollectItem(string id)
    {
        if (ItemStarsUnpaid(id) == 0) return 0;
        int coins = ItemCoinsUnpaid(id);
        P.ItemsPaid[id] = ItemBest(id);
        return Pay(coins);
    }

    // Pays every item's waiting stars and saves; returns the coins (0 = nothing waiting).
    public int CollectAllItems()
    {
        int coins = 0;
        bool any = false;
        foreach (var kv in P.Items)
        {
            if (ItemStarsUnpaid(kv.Key) == 0) continue;
            coins += ItemCoinsUnpaid(kv.Key);
            any = true;
        }
        if (!any) return 0;
        foreach (var kv in P.Items) P.ItemsPaid[kv.Key] = kv.Value;
        return Pay(coins);
    }

    // ---- foe rewards
    // Met and not paid yet (a save from before foes paid owes every foe it has met).
    public bool FoeUnpaid(string type) => P.Foes.ContainsKey(type) && !P.FoesPaid.Contains(type);

    // Foes with coins waiting (the Enemies tab's count); a foe since removed from the game waits for nothing (FoesMet).
    public int UnpaidFoes
    {
        get
        {
            var data = _database.Data;
            int n = 0;
            foreach (var kv in P.Foes) if (!P.FoesPaid.Contains(kv.Key) && data.HasEnemy(kv.Key)) n++;
            return n;
        }
    }

    public int UnpaidFoeCoins => UnpaidFoes * FoeCoins;

    // Pays one foe's coins and saves; returns them (0 = nothing waiting).
    public int CollectFoe(string type)
    {
        if (!FoeUnpaid(type)) return 0;
        P.FoesPaid.Add(type);
        return Pay(FoeCoins);
    }

    // Pays every foe's waiting coins and saves; returns them (0 = nothing waiting).
    public int CollectAllFoes()
    {
        int coins = UnpaidFoeCoins;
        if (coins == 0) return 0;
        foreach (var kv in P.Foes) P.FoesPaid.Add(kv.Key);
        return Pay(coins);
    }

    private int Pay(int coins)
    {
        _coins.Add(coins);
        _save.Write();
        Changed?.Invoke();
        return coins;
    }
}
