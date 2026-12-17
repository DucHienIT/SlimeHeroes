using System;
using UnityEngine;

// The skill tree (2026-12-15, the user's mockup; SkillTreeAsset): one line of nodes, each opened by the one under it, so
// the save keeps only how many are unlocked from the bottom (MetaSave.SkillNodes). Unlocking the next node pays its
// coins and raises its skill for good; the skills' levels give a run its bonus (Bonus). The tab opens with chapter 1's
// first win (SkillTreeAsset.OpenChapter, 2026-12-16), with its own reveal (MenuScreen.RevealSkills, MarkShown). A
// player action saves and raises Changed.
public class SkillTreeManager : MonoBehaviour
{
    public enum State { Locked, Open, Done }

    [SerializeField] private SkillTreeAsset _table;
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;
    [SerializeField] private ChapterManager _chapters;

    public event Action Changed;

    public SkillTreeAsset Table => _table;
    private MetaSave P => _save.Meta;

    public int Count => _table.Count;
    // Nodes unlocked, from the bottom (a save from a longer line keeps at most this line's).
    public int Unlocked => Mathf.Clamp(P.SkillNodes, 0, Count);
    // The node to unlock next, or -1 once the whole line is.
    public int Next => Unlocked < Count ? Unlocked : -1;

    public State StateOf(int node) => node < Unlocked ? State.Done : node == Unlocked ? State.Open : State.Locked;

    public int Cost(int node) => node >= 0 && node < Count ? _table.Nodes[node].Cost : 0;
    public bool CanAfford(int node) => _coins.Coins >= Cost(node);

    // Pays for the next node and unlocks it. False (nothing spent) for any other node, or when the wallet is short.
    public bool TryUnlock(int node)
    {
        if (StateOf(node) != State.Open || !_coins.TrySpend(Cost(node))) return false;
        P.SkillNodes = Unlocked + 1;
        _save.Write();
        Changed?.Invoke();
        return true;
    }

    // A skill's level once the first `nodes` nodes are unlocked, at most its Max.
    public int LevelOf(TreeSkillDef skill, int nodes)
    {
        if (skill == null) return 0;
        var line = _table.Nodes;
        int lv = 0;
        for (int i = 0; i < nodes && i < line.Count; i++) if (line[i].Skill == skill.Id) lv += line[i].Levels;
        return Math.Min(lv, skill.Max);
    }

    public int LevelOf(TreeSkillDef skill) => LevelOf(skill, Unlocked);

    // What the unlocked nodes give a run.
    public SkillBonus Bonus()
    {
        var b = new SkillBonus();
        foreach (var s in _table.Skills)
        {
            int lv = LevelOf(s);
            if (lv > 0) b.Add(s.Stat, s.Per * lv);
        }
        return b;
    }

    // ---- the tab's unlock and reveal
    // Chapter OpenChapter won, or the tab already revealed (a save from when it opened after the second run keeps it).
    public bool Open => P.SkillTreeShown || _chapters.BeatenFrom(_table.OpenChapter);

    // Open, and the reveal has not played yet: the tab keeps its lock until it lands.
    public bool RevealDue => Open && !P.SkillTreeShown;

    public void MarkShown()
    {
        if (P.SkillTreeShown) return;
        P.SkillTreeShown = true;
        _save.Write();
        Changed?.Invoke();
    }

    // The tab's dot: the next node can be paid for.
    public bool HasNews => P.SkillTreeShown && Next >= 0 && CanAfford(Next);

    // Tools > Mimic > Cheats: the whole line unlocked, or none (nothing refunded).
    public void CheatSetAll(bool all)
    {
        P.SkillNodes = all ? Count : 0;
        _save.Write();
        Changed?.Invoke();
    }
}
