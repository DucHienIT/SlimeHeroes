using System;

// One skill of the skill tree (the old talents, 2026-12-15): what it raises, by how much a level, up to how many levels.
// Its nodes on the tree (SkillNodeDef) add levels to it. (SkillDef is a foe's skill, not this.)
[Serializable]
public class TreeSkillDef
{
    // The save and the art know it by this ("dmg": Art/Skills/skill_dmg.png).
    public string Id;
    // On a node's name with its numeral ("Damage II").
    public string Name;
    // The total on the skill's card ("Max Health: +16 > +32").
    public string Total;
    // "{v}" is replaced by the value of the levels a node gives, "{s}" by "s" unless that value is 1.
    public string Desc;
    public SkillStat Stat;
    public float Per;
    public int Max;
    // Per is a share, shown as a percentage.
    public bool Pct;
}
