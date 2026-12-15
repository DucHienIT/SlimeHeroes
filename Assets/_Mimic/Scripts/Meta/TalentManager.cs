using System;
using System.Collections.Generic;
using UnityEngine;

// Talents, drawn one card at a time along the fixed GameData.TalentPath (the old menu's DRAW, replacing
// the demo's buy-any-talent). The next draw is the first step the saved levels have not reached, so the
// path needs no save of its own and any set of levels reads correctly. A step's price grows with its place
// on the path (MetaRules.TalentCost), whatever talent or level it gives. DRAW X10 buys the next ten steps
// at once, at the sum of their prices.
public class TalentManager : MonoBehaviour
{
    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;

    // NextDraws' per-talent step counter, reused.
    private int[] _pathCounts;
    // NextDraw's one-step list, reused.
    private readonly List<TalentDraw> _next = new List<TalentDraw>(1);

    public event Action Changed;

    private GameData Data => _database.Data;

    public int LevelOf(string id) => _save.Meta.Talents.TryGetValue(id, out int lv) ? lv : 0;

    // Invalid once the path is used up.
    public TalentDraw NextDraw()
    {
        NextDraws(1, _next);
        return _next.Count > 0 ? _next[0] : default;
    }

    // The next count steps the saved levels have not reached, in path order (fewer once the path runs out).
    // These are the draws count DRAWs would make one after another: a step only raises its talent to the
    // level it gives, and every later step of that talent gives a higher one, so none of them is reached by it.
    public void NextDraws(int count, List<TalentDraw> into)
    {
        into.Clear();
        var talents = Data.Talents;
        var meta = Data.Rules.Meta;
        if (_pathCounts == null || _pathCounts.Length != talents.Count) _pathCounts = new int[talents.Count];
        Array.Clear(_pathCounts, 0, _pathCounts.Length);
        var path = Data.TalentPath;
        for (int step = 0; step < path.Count && into.Count < count; step++)
        {
            int t = Data.TalentIndex(path[step]);
            if (t < 0) continue;
            int level = ++_pathCounts[t];
            if (level > talents[t].Max) continue;
            if (LevelOf(talents[t].Id) < level)
                into.Add(new TalentDraw { Step = step, Id = talents[t].Id, Level = level, Cost = meta.TalentCost(step) });
        }
    }

    public static int TotalCost(List<TalentDraw> draws)
    {
        int sum = 0;
        for (int i = 0; i < draws.Count; i++) sum += draws[i].Cost;
        return sum;
    }

    public bool CanAffordNextDraw
    {
        get
        {
            var next = NextDraw();
            return next.IsValid && _coins.Coins >= next.Cost;
        }
    }

    // Pays for and applies the next step, and saves. False (nothing spent) when unaffordable or used up.
    public bool TryDraw(out TalentDraw drawn)
    {
        drawn = NextDraw();
        if (!drawn.IsValid || !_coins.TrySpend(drawn.Cost)) return false;
        _save.Meta.Talents[drawn.Id] = drawn.Level;
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // Pays for and applies the next count steps together (one save, one Changed). False (nothing spent, the
    // list emptied) when fewer than count are left or their total is unaffordable.
    public bool TryDrawMany(int count, List<TalentDraw> drawn)
    {
        NextDraws(count, drawn);
        if (drawn.Count < count || !_coins.TrySpend(TotalCost(drawn)))
        {
            drawn.Clear();
            return false;
        }
        // in path order: a talent drawn twice ends at the later, higher level
        for (int i = 0; i < drawn.Count; i++) _save.Meta.Talents[drawn[i].Id] = drawn[i].Level;
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // Tools > Mimic > Cheats: every talent to its max, or back to 0 (the path then restarts at step 1).
    public void CheatSetAll(bool max)
    {
        foreach (var d in Data.Talents) _save.Meta.Talents[d.Id] = max ? d.Max : 0;
        _save.Write();
        Changed?.Invoke();
    }

    // Snapshotted when a run starts, and again when a saved run is continued (RunManager.ResyncMeta).
    public TalentEffects Effects()
    {
        var fx = new TalentEffects();
        foreach (var d in Data.Talents) fx.Set(d.Id, d.Per * LevelOf(d.Id));
        return fx;
    }

    // The number "{v}" stands for: Per x level, as a percentage for Pct talents.
    public static float ValueAt(TalentDef d, int level) =>
        d.Pct ? (float)Math.Round(d.Per * level * 1000f) / 10f : (float)Math.Round(d.Per * level * 10f) / 10f;
}
