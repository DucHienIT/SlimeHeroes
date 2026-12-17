using System;
using System.Collections.Generic;
using UnityEngine;

// The skill tree (2026-12-15, the user's mockup skill_tree_one_line, after the Horizon port's tree): the thirteen talents
// the game had until that day, now raised node by node. One line of nodes from the bottom up, each opened by the one
// under it, so there is always one node to unlock next. A node costs coins and raises its skill by its Levels for good.
// SkillTreeManager reads it. Rebuild Line (the context menu) lays the line out again from the skills.
[CreateAssetMenu(menuName = "Mimic/Skill Tree", fileName = "SkillTree")]
public class SkillTreeAsset : ScriptableObject
{
    private static readonly string[] Roman = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };

    // 1-based: the chapter whose first win (either mode, or a win of any chapter after it) opens the Skill Tree tab: 1
    // (the user's call, 2026-12-16; it opened after the second run until then).
    [SerializeField] private int _openChapter;
    [SerializeField] private List<TreeSkillDef> _skills = new List<TreeSkillDef>();
    // The line, bottom (the first to unlock) to top.
    [SerializeField] private List<SkillNodeDef> _nodes = new List<SkillNodeDef>();

    private Dictionary<string, TreeSkillDef> _map;

    public IReadOnlyList<TreeSkillDef> Skills => _skills;
    public IReadOnlyList<SkillNodeDef> Nodes => _nodes;
    public int Count => _nodes.Count;
    public int OpenChapter => _openChapter;

    // Null for an id the table does not hold.
    public TreeSkillDef Find(string id)
    {
        if (_map == null || _map.Count != _skills.Count)
        {
            _map = new Dictionary<string, TreeSkillDef>(_skills.Count);
            foreach (var s in _skills) _map[s.Id] = s;
        }
        return id != null && _map.TryGetValue(id, out var d) ? d : null;
    }

    public TreeSkillDef SkillOf(int node) => node >= 0 && node < _nodes.Count ? Find(_nodes[node].Skill) : null;

    // Which of its skill's nodes it is, from 1 at the bottom.
    public int Step(int node)
    {
        if (node < 0 || node >= _nodes.Count) return 0;
        string id = _nodes[node].Skill;
        int n = 0;
        for (int i = 0; i <= node; i++) if (_nodes[i].Skill == id) n++;
        return n;
    }

    // "Damage II".
    public string NodeName(int node)
    {
        var s = SkillOf(node);
        if (s == null) return "";
        int step = Step(node);
        return s.Name + " " + (step < Roman.Length ? Roman[step] : step.ToString());
    }

#if UNITY_EDITOR
    public void Fill(List<TreeSkillDef> skills)
    {
        _skills = skills;
        _map = null;
        BuildLine();
    }

    // The line (the Horizon port's SkillTreeTable): Belly Slot I at the bottom, then ten blocks of six: five common
    // skills at two levels each (the first five of Common on even blocks, the last five on odd ones), then a rare one
    // at one level (Rare, in turn). Each common skill comes five times, so its nodes add up to its Max (10); the rare
    // ones add up to theirs too. A node's price grows with its height: 20 for the first, 2,300 for the top one.
    private static readonly string[] Common = { "dmg", "hp", "spd", "defense", "purse", "critrate", "dodge", "magnet", "critdmg", "lifesteal" };
    // The Tray Column's two blocks are Belly Slot's since the loot tray went (2026-12-15).
    private static readonly string[] Rare = { "cells", "gift", "cells", "cells", "cells", "gift", "cells", "cells", "cells", "gift" };

    [ContextMenu("Rebuild Line")]
    private void BuildLine()
    {
        UnityEditor.Undo.RecordObject(this, "Rebuild Skill Line");
        _nodes = new List<SkillNodeDef> { Node("cells", 1, 0) };
        for (int b = 0; b < Rare.Length; b++)
        {
            for (int k = 0; k < 5; k++) _nodes.Add(Node(Common[((b % 2) * 5 + k) % Common.Length], 2, _nodes.Count));
            _nodes.Add(Node(Rare[b], 1, _nodes.Count));
        }
        UnityEditor.EditorUtility.SetDirty(this);
    }

    private static SkillNodeDef Node(string skill, int levels, int row) =>
        new SkillNodeDef { Skill = skill, Levels = levels, Cost = JsMath.Round((20f + 8f * row + row * row / 2f) / 5f) * 5 };

    private void OnValidate()
    {
        _map = null;
        foreach (var s in _skills)
        {
            int sum = 0;
            foreach (var n in _nodes) if (n.Skill == s.Id) sum += n.Levels;
            if (sum != s.Max) Debug.LogWarning("[SkillTree] the line gives " + s.Id + " " + sum + " levels, its Max is " + s.Max, this);
        }
        foreach (var n in _nodes)
            if (Find(n.Skill) == null) Debug.LogWarning("[SkillTree] a node names an unknown skill '" + n.Skill + "'", this);
    }
#endif
}
