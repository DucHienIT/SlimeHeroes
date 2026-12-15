using System;
using System.Collections.Generic;
using UnityEngine;

// Account level and XP (demo meta.js addXp): every level pays MetaRules.LevelCoins. Also holds the unlock news queue
// the menu pops.
public class AccountManager : MonoBehaviour
{
    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;

    public event Action Changed;

    private MetaRules M => _database.Data.Rules.Meta;
    private MetaSave P => _save.Meta;

    public int Level => P.Lv;
    public int Xp => P.Xp;

    public int XpNeeded(int level) => (int)Math.Round(M.XpNeeded(level));

    // The Encyclopedia's Enemies half opens at this level, with no reveal (the user's call, 2026-11-13). The level's
    // only unlock since the Quests went to chapter 3 (the unlock table, 2026-12-04; ChapterManager.QuestsOpen).
    public int EnemiesLevel => M.UnlockFoeLevel;
    public bool EnemiesOpen => P.Lv >= EnemiesLevel;

    // Returns the levels just reached.
    public List<int> AddXp(int amount)
    {
        var ups = new List<int>();
        P.Xp += amount;
        while (P.Xp >= XpNeeded(P.Lv))
        {
            P.Xp -= XpNeeded(P.Lv);
            P.Lv++;
            _coins.Add(M.LevelCoins);
            ups.Add(P.Lv);
        }
        Changed?.Invoke();
        return ups;
    }

    public void AddNews(NewsItem item) => P.News.Add(item);

    // Unlock news still waiting on the menu, oldest first. The menu picks what it can show now (MenuScreen.NextNews): a
    // Nightmare's waits for the Play tab and the first-run guide's end, so it is not always the first one.
    public int NewsCount => P.News.Count;

    public NewsItem NewsAt(int i) => P.News[i];

    // Takes news i off the queue: shown, or dropped.
    public void DropNews(int i)
    {
        P.News.RemoveAt(i);
        _save.Write();
    }

    public bool HasNews(NewsKind kind, string id)
    {
        for (int i = 0; i < P.News.Count; i++)
            if (P.News[i].Kind == kind && P.News[i].Id == id) return true;
        return false;
    }
}
